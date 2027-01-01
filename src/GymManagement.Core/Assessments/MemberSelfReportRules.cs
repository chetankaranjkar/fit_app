namespace GymManagement.Core.Assessments;

public static class MemberSelfReportRules
{
    public const string SourceLabel = "Self-reported";

    public static bool IsValidScale(int? value) => value is null or >= 1 and <= 5;

    public static string? Validate(int? energy, int? sleep, int? soreness, int? difficulty, int? recovery, string? notes)
    {
        if (!IsValidScale(energy) || !IsValidScale(sleep) || !IsValidScale(soreness) || !IsValidScale(difficulty) || !IsValidScale(recovery))
            return "Self-reported scores must be between 1 and 5 when recorded.";
        if (energy is null && sleep is null && soreness is null && difficulty is null && recovery is null && string.IsNullOrWhiteSpace(notes))
            return "Record at least one self-reported value or a personal note.";
        if (notes != null && notes.Length > 1000)
            return "Personal notes must be 1000 characters or fewer.";
        return null;
    }
}
