using GymManagement.Core.DTOs;
using GymManagement.Core.Workouts;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class WorkoutProgramStructureRulesTests
{
    [Fact]
    public void Empty_weeks_are_rejected_before_any_delete()
    {
        var dto = new SaveProgramStructureDto { Weeks = new List<ProgramWeekWriteDto>() };
        var ex = Assert.Throws<InvalidOperationException>(() => WorkoutProgramStructureRules.ValidateShape(dto));
        Assert.Contains("at least one week", ex.Message);
    }

    [Fact]
    public void Omitted_day_collections_are_distinct_from_intentional_empty_lists()
    {
        var existing = new List<PlanStretchWriteDto> { new() { StretchId = 9, DisplayOrder = 1 } };
        Assert.Same(existing, WorkoutProgramStructureRules.ResolveCollection<PlanStretchWriteDto>(null, existing));
        Assert.Empty(WorkoutProgramStructureRules.ResolveCollection(new List<PlanStretchWriteDto>(), existing));
    }

    [Fact]
    public void Duplicate_week_or_day_numbers_are_rejected()
    {
        var dto = ValidWeek();
        dto.Weeks.Add(new ProgramWeekWriteDto
        {
            WeekNumber = 1,
            Days = new List<ProgramDayWriteDto> { Day(1) }
        });
        Assert.Throws<InvalidOperationException>(() => WorkoutProgramStructureRules.ValidateShape(dto));
    }

    [Fact]
    public void Daily_stretches_and_exercises_pass_shape_validation()
    {
        var dto = ValidWeek();
        dto.Weeks[0].Days[0].Exercises = new List<ProgramExerciseWriteDto>
        {
            new() { ExerciseId = 4, Sets = 3, Reps = 10, RestBetweenSets = 60, Order = 1 }
        };
        dto.Weeks[0].Days[0].Stretches = new List<PlanStretchWriteDto>
        {
            new() { StretchId = 2, DisplayOrder = 1 }
        };
        WorkoutProgramStructureRules.ValidateShape(dto);
    }

    private static SaveProgramStructureDto ValidWeek() => new()
    {
        Weeks = new List<ProgramWeekWriteDto>
        {
            new()
            {
                WeekNumber = 1,
                Days = new List<ProgramDayWriteDto> { Day(1) }
            }
        }
    };

    private static ProgramDayWriteDto Day(int dayNumber) => new()
    {
        DayNumber = dayNumber,
        Name = "Monday",
        OrderIndex = dayNumber,
        Exercises = new List<ProgramExerciseWriteDto>(),
        Warmups = new List<PlanWarmupWriteDto>(),
        Stretches = new List<PlanStretchWriteDto>()
    };
}
