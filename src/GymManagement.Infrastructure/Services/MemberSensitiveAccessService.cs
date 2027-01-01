using GymManagement.Core.Authorization;
using GymManagement.Core.Privacy;
using GymManagement.Core.Services;
using GymManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberSensitiveAccessService : IMemberSensitiveAccessService
{
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IBranchScopeService _branchScope;

    public MemberSensitiveAccessService(
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor,
        IBranchScopeService branchScope)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
        _branchScope = branchScope;
    }

    public async Task<bool> CanAccessMemberAsync(int targetUserId, CancellationToken cancellationToken = default)
    {
        var http = _httpContextAccessor.HttpContext;
        if (http?.User?.Identity?.IsAuthenticated != true)
            return false;

        var callerId = ResolveProfileUserId(http);
        if (callerId is not int caller)
            return false;

        var isSelf = caller == targetUserId;
        var hasUsersAccess = HasPermission(http, PermissionCodes.UsersAccess);
        var isAdmin = http.User.IsInRole("ADMIN");
        var assigned = await IsAssignedTrainerAsync(caller, targetUserId, cancellationToken).ConfigureAwait(false);
        var inScope = await IsMemberInCallerScopeAsync(targetUserId, cancellationToken).ConfigureAwait(false);

        return MemberSensitiveAccessRules.CanAccess(isSelf, hasUsersAccess, isAdmin, assigned, inScope);
    }

    public async Task EnsureCanAccessMemberAsync(int targetUserId, CancellationToken cancellationToken = default)
    {
        if (!await CanAccessMemberAsync(targetUserId, cancellationToken).ConfigureAwait(false))
            throw new UnauthorizedAccessException("Not allowed to access this member's private progress data.");
    }

    public async Task<bool> CanAccessBodyMetricsLogAsync(int logId, CancellationToken cancellationToken = default)
    {
        var userId = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(l => l.Id == logId)
            .Select(l => (int?)l.UserId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        return userId is int id && await CanAccessMemberAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> CanAccessProgressPhotoAsync(int photoId, CancellationToken cancellationToken = default)
    {
        var userId = await _db.UserBodyImages.AsNoTracking()
            .Where(p => p.Id == photoId)
            .Select(p => (int?)p.UserId)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        return userId is int id && await CanAccessMemberAsync(id, cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> IsAssignedTrainerAsync(int callerUserId, int targetUserId, CancellationToken cancellationToken)
    {
        var trainerId = await _db.Trainers.AsNoTracking()
            .Where(t => t.UserId == callerUserId && !t.IsDeleted)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (trainerId is not int id)
            return false;

        return await _db.UserInstructors.AsNoTracking()
            .AnyAsync(
                ui => ui.TrainerId == id
                      && ui.UserId == targetUserId
                      && ui.IsActive
                      && ui.EndDate == null
                      && !ui.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<bool> IsMemberInCallerScopeAsync(int targetUserId, CancellationToken cancellationToken)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == targetUserId && !u.IsDeleted)
            .Select(u => new { u.Id, u.HomeBranchId, u.OrganizationId })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (user == null)
            return false;

        var scope = await _branchScope.CurrentAsync(cancellationToken).ConfigureAwait(false);
        var extra = await _db.UserBranchAssignments.AsNoTracking()
            .Where(a => a.UserId == targetUserId && !a.IsDeleted)
            .Select(a => a.BranchId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (!scope.IncludesUser(user.Id, user.HomeBranchId, extra))
            return false;

        if (scope.IsUnrestricted)
            return true;

        var callerOrgIds = await _db.Branches.AsNoTracking()
            .Where(b => scope.BranchIds.Contains(b.Id) && b.OrganizationId != null)
            .Select(b => b.OrganizationId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return user.OrganizationId == null || callerOrgIds.Contains(user.OrganizationId.Value);
    }

    private static int? ResolveProfileUserId(HttpContext http)
    {
        if (http.Items.TryGetValue("JwtProfileUserId", out var item) && item is int profileId && profileId > 0)
            return profileId;

        var profile = http.User.FindFirst("userId")?.Value
                      ?? http.User.FindFirst("uid")?.Value
                      ?? http.User.FindFirst("user_id")?.Value;
        return int.TryParse(profile, out var id) && id > 0 ? id : null;
    }

    private static bool HasPermission(HttpContext http, string code)
    {
        if (http.Items.TryGetValue("EffectivePermissionCodes", out var value) && value is HashSet<string> codes)
            return codes.Contains(code);
        return http.User.Claims.Any(c =>
            string.Equals(c.Type, "permission", StringComparison.OrdinalIgnoreCase)
            && string.Equals(c.Value, code, StringComparison.OrdinalIgnoreCase));
    }
}
