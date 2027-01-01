namespace GymManagement.Core.Assessments;

public static class TransformationAnalyticsRules
{
    public static decimal? Rate(int completed, int total)
    {
        if (total <= 0)
            return null;
        return Math.Round(completed * 100m / total, 1);
    }
}
