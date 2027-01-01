namespace GymManagement.Core.Assessments;

public static class TrainerAssessmentRules
{
    public const string RequiresAssessment = "RequiresAssessment";
    public const string Upcoming = "Upcoming";
    public const string Overdue = "Overdue";
    public const string Current = "Current";

    public static string Classify(
        DateTime localToday,
        DateTime? nextAssessmentDate,
        DateTime? latestCheckpointScheduledDate,
        string? latestCheckpointStatus,
        bool hasAssessment)
    {
        if (nextAssessmentDate is DateTime next)
        {
            if (next.Date < localToday.Date)
                return Overdue;
            if (next.Date <= localToday.Date.AddDays(7))
                return next.Date == localToday.Date ? RequiresAssessment : Upcoming;
        }

        if (string.Equals(latestCheckpointStatus, "Overdue", StringComparison.OrdinalIgnoreCase))
            return Overdue;

        if (!hasAssessment)
            return RequiresAssessment;

        if (latestCheckpointScheduledDate is DateTime scheduled
            && scheduled.Date >= localToday.Date
            && scheduled.Date <= localToday.Date.AddDays(7)
            && !string.Equals(latestCheckpointStatus, "Completed", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(latestCheckpointStatus, "Skipped", StringComparison.OrdinalIgnoreCase))
            return Upcoming;

        return Current;
    }

    public static bool LooksLikeDiagnosis(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var value = text.Trim().ToLowerInvariant();
        return value.Contains("diagnos")
            || value.Contains("prescribe")
            || value.Contains("disease")
            || value.Contains("medical condition");
    }

    public static string? ValidateNotes(params string?[] notes)
    {
        foreach (var note in notes)
        {
            if (note != null && note.Length > 2000)
                return "Each assessment note must be 2000 characters or fewer.";
            if (LooksLikeDiagnosis(note))
                return "Trainer findings must stay as coaching observations, not a medical diagnosis.";
        }
        return null;
    }
}
