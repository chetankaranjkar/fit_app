namespace GymManagement.Core.Attendance;

public enum MemberInactivityKind
{
    ConfirmedInactive,
    NoRecordedAttendance,
    NewMember,
    FrozenMembership,
}

public static class MemberInactivityOutcomes
{
    public const string Contacted = "Contacted";
    public const string NoAnswer = "NoAnswer";
    public const string WillReturn = "WillReturn";
    public const string Other = "Other";

    public static readonly string[] All = [Contacted, NoAnswer, WillReturn, Other];
}

public sealed class MemberInactivityFacts
{
    public DateTime RegisteredAtUtc { get; init; }
    public DateTime? LastAttendanceUtc { get; init; }
    public bool MembershipFrozen { get; init; }
    public int ThresholdDays { get; init; }
    public DateTime AsOfUtc { get; init; }
    public int UtcOffsetMinutes { get; init; }
}

public sealed class MemberInactivityClassification
{
    public bool Include { get; init; }
    public MemberInactivityKind Kind { get; init; }
    public int? DaysSinceLastAttendance { get; init; }
    public int DaysSinceRegistration { get; init; }
    public string EpisodeKey { get; init; } = "";
    public string StatusLabel { get; init; } = "";
    public DateTime? LastAttendanceLocalDate { get; init; }
}

public static class MemberInactivityRules
{
    public static readonly int[] Thresholds = [7, 14, 30];
    public const int DefaultThresholdDays = 14;
    public const int NotesMaxLength = 1000;
    public const string InvalidThresholdMessage = "Inactivity threshold must be 7, 14, or 30 days.";
    public const string OutcomeRequiredMessage = "Choose a follow-up outcome.";
    public const string NotesTooLongMessage = "Follow-up notes must be 1000 characters or fewer.";
    public const string NotOnListMessage = "This member is not in the inactivity follow-up list for that threshold.";
    public const string OffsetOutOfRangeMessage = "utcOffsetMinutes must be between -840 and 840.";

    public static int NormalizeThreshold(int thresholdDays) =>
        Thresholds.Contains(thresholdDays) ? thresholdDays : 0;

    public static string? ValidateThreshold(int thresholdDays) =>
        NormalizeThreshold(thresholdDays) == 0 ? InvalidThresholdMessage : null;

    public static string? ValidateOffset(int utcOffsetMinutes) =>
        utcOffsetMinutes is < -840 or > 840 ? OffsetOutOfRangeMessage : null;

    public static string? ValidateOutcome(string? outcome)
    {
        var trimmed = outcome?.Trim() ?? "";
        return MemberInactivityOutcomes.All.Contains(trimmed, StringComparer.Ordinal) ? null : OutcomeRequiredMessage;
    }

    public static string? ValidateNotes(string? notes) =>
        (notes?.Trim().Length ?? 0) > NotesMaxLength ? NotesTooLongMessage : null;

    public static DateTime LocalDate(DateTime utc, int utcOffsetMinutes) =>
        utc.AddMinutes(utcOffsetMinutes).Date;

    public static MemberInactivityClassification Classify(MemberInactivityFacts facts)
    {
        var threshold = NormalizeThreshold(facts.ThresholdDays);
        var today = LocalDate(facts.AsOfUtc, facts.UtcOffsetMinutes);
        var registered = LocalDate(facts.RegisteredAtUtc, facts.UtcOffsetMinutes);
        var age = Math.Max(0, (today - registered).Days);
        DateTime? lastLocal = facts.LastAttendanceUtc.HasValue
            ? LocalDate(facts.LastAttendanceUtc.Value, facts.UtcOffsetMinutes)
            : null;
        int? sinceVisit = lastLocal.HasValue ? Math.Max(0, (today - lastLocal.Value).Days) : null;

        MemberInactivityKind kind;
        var include = true;
        if (facts.MembershipFrozen && (sinceVisit == null || sinceVisit >= threshold))
            kind = MemberInactivityKind.FrozenMembership;
        else if (sinceVisit == null && age < threshold)
            kind = MemberInactivityKind.NewMember;
        else if (sinceVisit == null)
            kind = MemberInactivityKind.NoRecordedAttendance;
        else if (threshold > 0 && sinceVisit >= threshold)
            kind = MemberInactivityKind.ConfirmedInactive;
        else
        {
            kind = MemberInactivityKind.ConfirmedInactive;
            include = false;
        }

        if (threshold == 0)
            include = false;

        var anchor = lastLocal?.ToString("yyyy-MM-dd") ?? "none";
        return new MemberInactivityClassification
        {
            Include = include,
            Kind = kind,
            DaysSinceLastAttendance = sinceVisit,
            DaysSinceRegistration = age,
            EpisodeKey = include ? $"{kind}:{anchor}:{threshold}" : "",
            StatusLabel = Label(kind, sinceVisit, age),
            LastAttendanceLocalDate = lastLocal,
        };
    }

    public static bool SameFollowUp(string? leftOutcome, string? leftNotes, string? rightOutcome, string? rightNotes) =>
        string.Equals(leftOutcome?.Trim(), rightOutcome?.Trim(), StringComparison.Ordinal)
        && string.Equals(leftNotes?.Trim() ?? "", rightNotes?.Trim() ?? "", StringComparison.Ordinal);

    private static string Label(MemberInactivityKind kind, int? sinceVisit, int age) => kind switch
    {
        MemberInactivityKind.ConfirmedInactive => $"{sinceVisit} days since last attendance",
        MemberInactivityKind.NoRecordedAttendance => "No recorded attendance",
        MemberInactivityKind.NewMember => age == 0 ? "New member · joined today" : $"New member · joined {age} days ago",
        MemberInactivityKind.FrozenMembership => "Frozen membership",
        _ => "",
    };
}
