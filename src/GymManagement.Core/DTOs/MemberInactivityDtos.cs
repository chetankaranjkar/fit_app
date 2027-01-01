using GymManagement.Core.Attendance;

namespace GymManagement.Core.DTOs;

public sealed class MemberInactivityQueryDto
{
    public int ThresholdDays { get; set; } = MemberInactivityRules.DefaultThresholdDays;
    public int UtcOffsetMinutes { get; set; }
    public bool IncludeFollowedUp { get; set; }
}

public sealed class MemberInactivityAccess
{
    public bool OrganizationWide { get; init; }
    public IReadOnlyList<int> BranchIds { get; init; } = Array.Empty<int>();
    public IReadOnlyList<int> OrganizationIds { get; init; } = Array.Empty<int>();
    public int? CoachTrainerProfileId { get; init; }
}

public sealed class MemberInactivityItemDto
{
    public int UserId { get; set; }
    public string MemberName { get; set; } = "";
    public string Kind { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public string MembershipStanding { get; set; } = "";
    public string? CoachName { get; set; }
    public DateTime? LastAttendanceUtc { get; set; }
    public int? DaysSinceLastAttendance { get; set; }
    public int DaysSinceRegistration { get; set; }
    public string EpisodeKey { get; set; } = "";
    public bool FollowedUp { get; set; }
    public string? LatestOutcome { get; set; }
    public string? LatestNotes { get; set; }
    public DateTime? LatestFollowUpAtUtc { get; set; }
}

public sealed class MemberInactivityBoardDto
{
    public int ThresholdDays { get; set; }
    public int ConfirmedInactive { get; set; }
    public int NoRecordedAttendance { get; set; }
    public int NewMembers { get; set; }
    public int FrozenMemberships { get; set; }
    public IReadOnlyList<MemberInactivityItemDto> Items { get; set; } = Array.Empty<MemberInactivityItemDto>();
}

public sealed class RecordMemberInactivityFollowUpDto
{
    public int ThresholdDays { get; set; }
    public int UtcOffsetMinutes { get; set; }
    public string? Outcome { get; set; }
    public string? Notes { get; set; }
}

public sealed class MemberInactivityFollowUpDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string EpisodeKey { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool AlreadyRecorded { get; set; }
    public DateTime RecordedAtUtc { get; set; }
}
