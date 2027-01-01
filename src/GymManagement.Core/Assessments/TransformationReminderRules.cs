namespace GymManagement.Core.Assessments;

public static class TransformationReminderRules
{
    public const string InitialAssessment = "InitialAssessment";
    public const string UpcomingCheckpoint = "UpcomingCheckpoint";
    public const string OverdueCheckpoint = "OverdueCheckpoint";
    public const string TrainerReview = "TrainerReview";
    public const string ProgramCompletion = "ProgramCompletion";

    public const int DefaultUtcOffsetMinutes = 330;
    public const int UpcomingWindowDays = 3;

    public static int ResolveOffset(int? preferredOffsetMinutes) =>
        preferredOffsetMinutes is >= -840 and <= 840 ? preferredOffsetMinutes.Value : DefaultUtcOffsetMinutes;

    public static DateTime LocalDate(DateTime utcNow, int utcOffsetMinutes) =>
        utcNow.AddMinutes(utcOffsetMinutes).Date;

    public static string DedupKey(string reminderType, int userId, string subjectKey, DateTime localDate) =>
        $"{reminderType}:{userId}:{subjectKey}:{localDate:yyyyMMdd}";

    public static string SafeMessage(string reminderType, string memberName, string? programName, DateTime? dueDate)
    {
        var name = string.IsNullOrWhiteSpace(memberName) ? "Member" : memberName.Trim();
        var program = string.IsNullOrWhiteSpace(programName) ? "your program" : programName.Trim();
        var due = dueDate?.ToString("dd MMM yyyy");
        return reminderType switch
        {
            InitialAssessment => $"{name}, an initial assessment is ready for {program}. Open Progress to review recorded items.",
            UpcomingCheckpoint => $"{name}, a checkpoint for {program} is coming up{(due == null ? "" : $" on {due}")}.",
            OverdueCheckpoint => $"{name}, a checkpoint for {program} is overdue{(due == null ? "" : $" since {due}")}.",
            TrainerReview => $"{name}, a trainer review is due for {program}{(due == null ? "" : $" on {due}")}.",
            ProgramCompletion => $"{name}, {program} is ready for a completion review.",
            _ => $"{name}, a transformation reminder is available.",
        };
    }

    public static bool ContainsSensitiveContent(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return false;
        var value = message.ToLowerInvariant();
        return value.Contains("kg")
            || value.Contains("body fat")
            || value.Contains("photo")
            || value.Contains("waist")
            || value.Contains("/uploads/")
            || value.Contains("progress-photos");
    }
}
