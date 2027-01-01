using GymManagement.Core.Workouts;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class MemberWorkoutCheckpointRulesTests
{
    [Theory]
    [InlineData(60, new[] { 1, 30, 60 })]
    [InlineData(90, new[] { 1, 30, 60, 90 })]
    [InlineData(120, new[] { 1, 30, 60, 90, 120 })]
    [InlineData(180, new[] { 1, 30, 60, 90, 120, 150, 180 })]
    public void Default_days_follow_program_duration(int duration, int[] expected)
    {
        Assert.Equal(expected, MemberWorkoutCheckpointRules.DefaultDays(duration));
    }

    [Fact]
    public void Configured_days_override_the_duration_default()
    {
        Assert.Equal(new[] { 1, 45, 90 }, MemberWorkoutCheckpointRules.ParseConfiguredDays("1,45,90", 90));
        Assert.Equal(MemberWorkoutCheckpointRules.DefaultDays(90), MemberWorkoutCheckpointRules.ParseConfiguredDays(" ", 90));
    }

    [Fact]
    public void Status_uses_the_scheduled_date_until_a_recording_exists()
    {
        var scheduled = new DateTime(2027, 1, 30);
        Assert.Equal("Pending", MemberWorkoutCheckpointRules.ResolveStatus("Pending", scheduled, new DateTime(2027, 1, 30), null));
        Assert.Equal("Overdue", MemberWorkoutCheckpointRules.ResolveStatus("Pending", scheduled, new DateTime(2027, 1, 31), null));
        Assert.Equal("Completed", MemberWorkoutCheckpointRules.ResolveStatus("Pending", scheduled, new DateTime(2027, 2, 4), new DateTime(2027, 2, 4)));
        Assert.Equal("Skipped", MemberWorkoutCheckpointRules.ResolveStatus("Skipped", scheduled, new DateTime(2027, 2, 4), null));
    }

    [Fact]
    public void Day_one_is_the_cycle_anchor_date()
    {
        Assert.Equal(new DateTime(2027, 1, 1), MemberWorkoutCheckpointRules.ScheduledDate(new DateTime(2027, 1, 1), 1));
        Assert.Equal(new DateTime(2027, 1, 30), MemberWorkoutCheckpointRules.ScheduledDate(new DateTime(2027, 1, 1), 30));
        Assert.Equal("Day 1", MemberWorkoutCheckpointRules.Label(1));
        Assert.Equal("Day 30", MemberWorkoutCheckpointRules.Label(30));
    }
}
