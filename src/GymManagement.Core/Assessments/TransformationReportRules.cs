namespace GymManagement.Core.Assessments;

public static class TransformationReportRules
{
    public static bool IncludePhotos(bool requested) => requested;

    public static string Missing(string label) => $"{label}: not recorded";

    public static string Recorded(string label, decimal? value, string unit, DateTime? date)
    {
        if (value is null)
            return Missing(label);
        var when = date?.ToString("dd MMM yyyy") ?? "date not recorded";
        return $"{label}: {value:0.##} {unit} on {when}";
    }
}
