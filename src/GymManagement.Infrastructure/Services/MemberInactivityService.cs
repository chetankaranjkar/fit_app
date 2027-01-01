using GymManagement.Core.Attendance;
using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Validation;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberInactivityService : IMemberInactivityService
{
    private readonly ApplicationDbContext _db;

    public MemberInactivityService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<MemberInactivityBoardDto> GetBoardAsync(
        MemberInactivityQueryDto query,
        MemberInactivityAccess access,
        CancellationToken ct = default)
    {
        var thresholdError = MemberInactivityRules.ValidateThreshold(query.ThresholdDays);
        if (thresholdError != null)
            throw new BadRequestException(thresholdError);
        var offsetError = MemberInactivityRules.ValidateOffset(query.UtcOffsetMinutes);
        if (offsetError != null)
            throw new BadRequestException(offsetError);

        var now = DateTime.UtcNow;
        var visible = await LoadVisibleMembersAsync(access, ct);
        var classified = await ClassifyAsync(visible, query.ThresholdDays, query.UtcOffsetMinutes, now, ct);
        var visibleRows = query.IncludeFollowedUp
            ? classified
            : classified.Where(row => !row.Item.FollowedUp).ToList();

        return new MemberInactivityBoardDto
        {
            ThresholdDays = query.ThresholdDays,
            ConfirmedInactive = classified.Count(row => row.Item.Kind == nameof(MemberInactivityKind.ConfirmedInactive)),
            NoRecordedAttendance = classified.Count(row => row.Item.Kind == nameof(MemberInactivityKind.NoRecordedAttendance)),
            NewMembers = classified.Count(row => row.Item.Kind == nameof(MemberInactivityKind.NewMember)),
            FrozenMemberships = classified.Count(row => row.Item.Kind == nameof(MemberInactivityKind.FrozenMembership)),
            Items = visibleRows
                .OrderBy(row => KindOrder(row.Item.Kind))
                .ThenByDescending(row => row.Item.DaysSinceLastAttendance ?? int.MaxValue)
                .ThenBy(row => row.Item.MemberName)
                .Take(200)
                .Select(row => row.Item)
                .ToList(),
        };
    }

    public async Task<MemberInactivityFollowUpDto> RecordFollowUpAsync(
        int userId,
        RecordMemberInactivityFollowUpDto request,
        MemberInactivityAccess access,
        int recordedByUserId,
        CancellationToken ct = default)
    {
        var thresholdError = MemberInactivityRules.ValidateThreshold(request.ThresholdDays);
        if (thresholdError != null)
            throw new BadRequestException(thresholdError);
        var offsetError = MemberInactivityRules.ValidateOffset(request.UtcOffsetMinutes);
        if (offsetError != null)
            throw new BadRequestException(offsetError);
        var outcomeError = MemberInactivityRules.ValidateOutcome(request.Outcome);
        if (outcomeError != null)
            throw new BadRequestException(outcomeError);
        var notesError = MemberInactivityRules.ValidateNotes(request.Notes);
        if (notesError != null)
            throw new BadRequestException(notesError);

        var visible = await LoadVisibleMembersAsync(access, ct);
        var member = visible.FirstOrDefault(row => row.UserId == userId)
            ?? throw new NotFoundException("Member not found.");
        var now = DateTime.UtcNow;
        var classified = await ClassifyAsync([member], request.ThresholdDays, request.UtcOffsetMinutes, now, ct);
        var current = classified.SingleOrDefault()
            ?? throw new BadRequestException(MemberInactivityRules.NotOnListMessage);
        if (current.Item.Kind is nameof(MemberInactivityKind.NewMember) or nameof(MemberInactivityKind.FrozenMembership))
            throw new BadRequestException(MemberInactivityRules.NotOnListMessage);

        var outcome = request.Outcome!.Trim();
        var notes = request.Notes?.Trim() ?? "";
        var existing = await _db.MemberInactivityFollowUps
            .Where(row => row.UserId == userId && row.EpisodeKey == current.Item.EpisodeKey)
            .OrderByDescending(row => row.Id)
            .FirstOrDefaultAsync(ct);
        if (existing != null && MemberInactivityRules.SameFollowUp(existing.Outcome, existing.Notes, outcome, notes))
        {
            return new MemberInactivityFollowUpDto
            {
                Id = existing.Id,
                UserId = existing.UserId,
                EpisodeKey = existing.EpisodeKey,
                Outcome = existing.Outcome,
                Notes = existing.Notes,
                AlreadyRecorded = true,
                RecordedAtUtc = existing.CreatedDate,
            };
        }

        var saved = new MemberInactivityFollowUp
        {
            UserId = userId,
            EpisodeKey = current.Item.EpisodeKey,
            ThresholdDays = request.ThresholdDays,
            Outcome = outcome,
            Notes = notes,
            RecordedByUserId = recordedByUserId,
            CreatedDate = now,
        };
        _db.MemberInactivityFollowUps.Add(saved);
        await _db.SaveChangesAsync(ct);
        return new MemberInactivityFollowUpDto
        {
            Id = saved.Id,
            UserId = saved.UserId,
            EpisodeKey = saved.EpisodeKey,
            Outcome = saved.Outcome,
            Notes = saved.Notes,
            AlreadyRecorded = false,
            RecordedAtUtc = saved.CreatedDate,
        };
    }

    private async Task<List<VisibleMember>> LoadVisibleMembersAsync(MemberInactivityAccess access, CancellationToken ct)
    {
        var rows = await (
            from member in _db.Members.AsNoTracking()
            join user in _db.Users.AsNoTracking() on member.UserId equals user.Id
            where !member.IsDeleted && !user.IsDeleted
            select new VisibleMember
            {
                UserId = user.Id,
                MemberName = (user.FirstName + " " + user.LastName).Trim(),
                HomeBranchId = user.HomeBranchId,
                OrganizationId = user.OrganizationId,
                RegisteredAtUtc = member.RegistrationDate,
            }).ToListAsync(ct);

        if (access.CoachTrainerProfileId is int trainerId)
        {
            var clientIds = await _db.UserInstructors.AsNoTracking()
                .Where(row => row.TrainerId == trainerId && row.IsActive && row.EndDate == null && !row.IsDeleted)
                .Select(row => row.UserId)
                .ToListAsync(ct);
            var allowed = clientIds.ToHashSet();
            rows = rows.Where(row => allowed.Contains(row.UserId)).ToList();
        }

        if (!access.OrganizationWide)
        {
            var branches = access.BranchIds.ToHashSet();
            var organizations = access.OrganizationIds.ToHashSet();
            rows = rows.Where(row =>
                row.HomeBranchId is int branchId
                && branches.Contains(branchId)
                && (row.OrganizationId == null || organizations.Contains(row.OrganizationId.Value)))
                .ToList();
        }

        return rows;
    }

    private async Task<List<ClassifiedMember>> ClassifyAsync(
        IReadOnlyList<VisibleMember> members,
        int thresholdDays,
        int utcOffsetMinutes,
        DateTime asOfUtc,
        CancellationToken ct)
    {
        if (members.Count == 0)
            return [];

        var userIds = members.Select(row => row.UserId).ToList();
        var lastVisits = await _db.AttendanceLogs.AsNoTracking()
            .Where(log => log.UserId != null && userIds.Contains(log.UserId.Value) && !log.IsDeleted)
            .GroupBy(log => log.UserId!.Value)
            .Select(group => new { UserId = group.Key, Last = group.Max(log => log.CheckInTime) })
            .ToListAsync(ct);
        var lastByUser = lastVisits.ToDictionary(row => row.UserId, row => row.Last);

        var memberships = await _db.UserMemberships.AsNoTracking()
            .Where(row => userIds.Contains(row.UserId) && !row.IsDeleted)
            .Select(row => new { row.UserId, row.Id, row.Status, row.StartDate, row.EndDate, PlanName = row.Plan.PlanName })
            .ToListAsync(ct);
        var membershipByUser = memberships
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => MemberOnboardingRules.ResolveDisplayMembership(
                    group.Select(row => new MembershipSnapshot(row.Id, row.Status, row.StartDate, row.EndDate, row.PlanName)),
                    asOfUtc));

        var coaches = await (
            from link in _db.UserInstructors.AsNoTracking()
            join trainer in _db.Trainers.AsNoTracking() on link.TrainerId equals trainer.Id
            join coach in _db.Users.AsNoTracking() on trainer.UserId equals coach.Id
            where userIds.Contains(link.UserId) && link.IsActive && link.EndDate == null && !link.IsDeleted
            orderby link.AssignmentDate descending
            select new { link.UserId, Name = (coach.FirstName + " " + coach.LastName).Trim() }).ToListAsync(ct);
        var coachByUser = new Dictionary<int, string>();
        foreach (var coach in coaches)
            coachByUser.TryAdd(coach.UserId, coach.Name);

        var classified = new List<ClassifiedMember>();
        foreach (var member in members)
        {
            lastByUser.TryGetValue(member.UserId, out var last);
            membershipByUser.TryGetValue(member.UserId, out var membership);
            var frozen = membership?.Status == MembershipStatus.Frozen;
            var result = MemberInactivityRules.Classify(new MemberInactivityFacts
            {
                RegisteredAtUtc = member.RegisteredAtUtc,
                LastAttendanceUtc = last == default ? null : last,
                MembershipFrozen = frozen,
                ThresholdDays = thresholdDays,
                AsOfUtc = asOfUtc,
                UtcOffsetMinutes = utcOffsetMinutes,
            });
            if (!result.Include)
                continue;
            var standing = membership == null
                ? "No current membership"
                : string.IsNullOrWhiteSpace(membership.PlanName)
                    ? membership.Status.ToString()
                    : $"{membership.PlanName} · {membership.Status}";
            classified.Add(new ClassifiedMember
            {
                Item = new MemberInactivityItemDto
                {
                    UserId = member.UserId,
                    MemberName = string.IsNullOrWhiteSpace(member.MemberName) ? $"Member #{member.UserId}" : member.MemberName,
                    Kind = result.Kind.ToString(),
                    StatusLabel = result.StatusLabel,
                    MembershipStanding = standing,
                    CoachName = coachByUser.TryGetValue(member.UserId, out var coachName) && !string.IsNullOrWhiteSpace(coachName)
                        ? coachName
                        : null,
                    LastAttendanceUtc = last == default ? null : last,
                    DaysSinceLastAttendance = result.DaysSinceLastAttendance,
                    DaysSinceRegistration = result.DaysSinceRegistration,
                    EpisodeKey = result.EpisodeKey,
                },
            });
        }

        var episodeKeys = classified.Select(row => row.Item.EpisodeKey).ToList();
        var followUps = await _db.MemberInactivityFollowUps.AsNoTracking()
            .Where(row => userIds.Contains(row.UserId) && episodeKeys.Contains(row.EpisodeKey))
            .OrderByDescending(row => row.Id)
            .ToListAsync(ct);
        foreach (var row in classified)
        {
            var note = followUps.FirstOrDefault(item => item.UserId == row.Item.UserId && item.EpisodeKey == row.Item.EpisodeKey);
            if (note == null)
                continue;
            row.Item.FollowedUp = true;
            row.Item.LatestOutcome = note.Outcome;
            row.Item.LatestNotes = note.Notes;
            row.Item.LatestFollowUpAtUtc = note.CreatedDate;
        }

        return classified;
    }

    private static int KindOrder(string kind) => kind switch
    {
        nameof(MemberInactivityKind.ConfirmedInactive) => 0,
        nameof(MemberInactivityKind.NoRecordedAttendance) => 1,
        nameof(MemberInactivityKind.FrozenMembership) => 2,
        nameof(MemberInactivityKind.NewMember) => 3,
        _ => 4,
    };

    private sealed class VisibleMember
    {
        public int UserId { get; init; }
        public string MemberName { get; init; } = "";
        public int? HomeBranchId { get; init; }
        public int? OrganizationId { get; init; }
        public DateTime RegisteredAtUtc { get; init; }
    }

    private sealed class ClassifiedMember
    {
        public MemberInactivityItemDto Item { get; init; } = null!;
    }
}
