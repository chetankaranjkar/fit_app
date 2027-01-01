using GymManagement.Core.DTOs;

namespace GymManagement.Core.Workouts;

/// <summary>
/// Validates a program-structure payload before any existing rows are removed.
/// Null collections mean "leave the saved day values"; empty collections mean "clear them".
/// </summary>
public static class WorkoutProgramStructureRules
{
    public static void ValidateShape(SaveProgramStructureDto dto)
    {
        if (dto.Weeks == null || dto.Weeks.Count == 0)
            throw new InvalidOperationException("Program structure must include at least one week.");

        var weekNumbers = new HashSet<int>();
        foreach (var week in dto.Weeks)
        {
            if (week.WeekNumber <= 0)
                throw new InvalidOperationException("Each week needs a week number greater than zero.");
            if (!weekNumbers.Add(week.WeekNumber))
                throw new InvalidOperationException($"Week {week.WeekNumber} is listed more than once.");
            if (week.Days == null || week.Days.Count == 0)
                throw new InvalidOperationException($"Week {week.WeekNumber} must include days.");

            var dayNumbers = new HashSet<int>();
            foreach (var day in week.Days)
            {
                if (day.DayNumber is < 1 or > 7)
                    throw new InvalidOperationException($"Week {week.WeekNumber} has an invalid day number.");
                if (!dayNumbers.Add(day.DayNumber))
                    throw new InvalidOperationException($"Week {week.WeekNumber} lists day {day.DayNumber} more than once.");
                if (string.IsNullOrWhiteSpace(day.Name))
                    throw new InvalidOperationException($"Week {week.WeekNumber} day {day.DayNumber} needs a name.");

                if (day.Exercises != null)
                {
                    foreach (var exercise in day.Exercises)
                    {
                        if (exercise.ExerciseId <= 0)
                            throw new InvalidOperationException("Each exercise needs a valid exercise id.");
                        if (exercise.Sets < 0 || exercise.Reps < 0 || exercise.RestBetweenSets < 0)
                            throw new InvalidOperationException("Sets, reps, and rest cannot be negative.");
                    }
                }

                if (day.Warmups != null && day.Warmups.Any(w => w.WarmupId <= 0))
                    throw new InvalidOperationException("Each warmup needs a valid warmup id.");
                if (day.Stretches != null && day.Stretches.Any(s => s.StretchId <= 0))
                    throw new InvalidOperationException("Each stretch needs a valid stretch id.");
            }
        }
    }

    public static IReadOnlyList<T> ResolveCollection<T>(IReadOnlyList<T>? incoming, IReadOnlyList<T> existing) =>
        incoming ?? existing;
}
