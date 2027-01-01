using GymManagement.API.Extensions;
using GymManagement.API.Services;
using GymManagement.Core.Authorization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using GymManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.API.Controllers;

[ApiController]
[Route("api/member-inactivity")]
[Authorize]
public sealed class MemberInactivityController : ControllerBase
{
    private readonly IMemberInactivityService _inactivity;
    private readonly IBranchScopeService _scope;
    private readonly ApplicationDbContext _db;

    public MemberInactivityController(
        IMemberInactivityService inactivity,
        IBranchScopeService scope,
        ApplicationDbContext db)
    {
        _inactivity = inactivity;
        _scope = scope;
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<MemberInactivityBoardDto>> GetBoard(
        [FromQuery] int thresholdDays = 14,
        [FromQuery] int utcOffsetMinutes = 0,
        [FromQuery] bool includeFollowedUp = false,
        CancellationToken cancellationToken = default)
    {
        if (!CanView())
            return Forbid();
        var access = await BuildAccessAsync(cancellationToken);
        var board = await _inactivity.GetBoardAsync(new MemberInactivityQueryDto
        {
            ThresholdDays = thresholdDays,
            UtcOffsetMinutes = utcOffsetMinutes,
            IncludeFollowedUp = includeFollowedUp,
        }, access, cancellationToken);
        return Ok(board);
    }

    [HttpPost("{userId:int}/follow-ups")]
    public async Task<ActionResult<MemberInactivityFollowUpDto>> RecordFollowUp(
        int userId,
        [FromBody] RecordMemberInactivityFollowUpDto? request,
        CancellationToken cancellationToken = default)
    {
        if (!CanRecord())
            return Forbid();
        var callerId = HttpContext.GetJwtProfileUserId();
        if (!callerId.HasValue)
            return Unauthorized();
        var access = await BuildAccessAsync(cancellationToken);
        var saved = await _inactivity.RecordFollowUpAsync(
            userId,
            request ?? new RecordMemberInactivityFollowUpDto(),
            access,
            callerId.Value,
            cancellationToken);
        return Ok(saved);
    }

    private bool CanView() =>
        User.IsInRole(ApplicationRoleCodes.Admin)
        || HttpContext.HasPermission(PermissionCodes.VIEW_ATTENDANCE)
        || HttpContext.HasPermission(PermissionCodes.MANAGE_ATTENDANCE)
        || HttpContext.HasPermission(PermissionCodes.UsersAccess)
        || HttpContext.HasPermission(PermissionCodes.TrainerAccess);

    private bool CanRecord() =>
        User.IsInRole(ApplicationRoleCodes.Admin)
        || HttpContext.HasPermission(PermissionCodes.MANAGE_ATTENDANCE)
        || HttpContext.HasPermission(PermissionCodes.UsersAccess)
        || HttpContext.HasPermission(PermissionCodes.TrainerAccess);

    private async Task<MemberInactivityAccess> BuildAccessAsync(CancellationToken cancellationToken)
    {
        var branchScope = await _scope.CurrentAsync(cancellationToken);
        int? coachId = null;
        if (UserDirectoryScope.ShouldApplyCoachFilter(HttpContext))
            coachId = await UserDirectoryScope.ResolveTrainerProfileIdAsync(HttpContext, _db, cancellationToken) ?? 0;

        IReadOnlyList<int> organizationIds = Array.Empty<int>();
        if (!branchScope.IsUnrestricted && branchScope.BranchIds.Count > 0)
        {
            organizationIds = await _db.Branches.AsNoTracking()
                .Where(branch => branchScope.BranchIds.Contains(branch.Id) && branch.OrganizationId != null)
                .Select(branch => branch.OrganizationId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        return new MemberInactivityAccess
        {
            OrganizationWide = branchScope.IsUnrestricted,
            BranchIds = branchScope.BranchIds,
            OrganizationIds = organizationIds,
            CoachTrainerProfileId = coachId,
        };
    }
}
