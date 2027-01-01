namespace GymManagement.Core.Workouts;

public static class MemberWorkoutCheckpointRules
{
    public const string Pending = "Pending";
    public const string Completed = "Completed";
    public const string Overdue = "Overdue";
    public const string Skipped = "Skipped";

    public static IReadOnlyList<int> DefaultDays(int durationDays)
    {
        var duration = durationDays > 0 ? durationDays : 30;
        var days = new List<int> { 1 };
        for (var day = 30; day < duration; day += 30)
            days.Add(day);
        if (!days.Contains(duration))
            days.Add(duration);
        return days;
    }

    public static IReadOnlyList<int> ParseConfiguredDays(string? configured, int durationDays)
    {
        if (string.IsNullOrWhiteSpace(configured))
            return DefaultDays(durationDays);

        var parsed = configured
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => int.TryParse(part, out var day) ? day : 0)
            .Where(day => day > 0)
            .Distinct()
            .OrderBy(day => day)
            .ToList();
        return parsed.Count == 0 ? DefaultDays(durationDays) : parsed;
    }

    public static DateTime ScheduledDate(DateTime anchorDate, int dayNumber) =>
        anchorDate.Date.AddDays(Math.Max(dayNumber, 1) - 1);

    public static string ResolveStatus(
        string? storedStatus,
        DateTime scheduledDate,
        DateTime asOfLocalDate,
        DateTime? recordedDate)
    {
        if (string.Equals(storedStatus, Skipped, StringComparison.OrdinalIgnoreCase))
            return Skipped;
        if (recordedDate.HasValue || string.Equals(storedStatus, Completed, StringComparison.OrdinalIgnoreCase))
            return Completed;
        return asOfLocalDate.Date > scheduledDate.Date ? Overdue : Pending;
    }

    public static string Label(int dayNumber) => dayNumber == 1 ? "Day 1" : $"Day {dayNumber}";
}
