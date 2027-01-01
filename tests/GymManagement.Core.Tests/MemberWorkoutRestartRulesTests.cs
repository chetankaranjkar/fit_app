using GymManagement.Core.Validation;
using GymManagement.Core.Workouts;
using GymManagement.Domain.Entities;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class MemberWorkoutRestartRulesTests
{
    private static readonly DateTime AsOf = new(2026, 11, 30, 6, 30, 0, DateTimeKind.Utc);

    private static MemberWorkoutCycleAnchor Cycle(int id, int userId, DateTime anchor, string reason, int number = 1) =>
        new()
        {
            Id = id,
            UserId = userId,
            WorkoutPlanId = 9,
            CycleNumber = number,
            AnchorDate = anchor,
            Reason = reason,
        };

    [Fact]
    public void Future_date_is_scheduled_and_does_not_replace_the_current_clock()
    {
        var existing = Cycle(4, 7, new DateTime(2026, 11, 1), "Start", 1);
        var evaluation = MemberWorkoutRestartRules.Evaluate(
            new DateTime(2026, 12, 15),
            "Back from travel",
            AsOf,
            330,
            hasInProgressSession: true,
            cycles: [existing],
            userId: 7,
            workoutPlanId: 9);

        Assert.Equal(MemberWorkoutRestartOutcome.CreateScheduled, evaluation.Outcome);
        Assert.Equal(4, evaluation.PreviousCycleId);
        Assert.False(evaluation.TakesEffectImmediately);

        var start = MemberWorkoutCycleClock.ResolveProgramStartDate(
            [existing, new MemberWorkoutCycleAnchor
            {
                Id = 5,
                UserId = 7,
                WorkoutPlanId = 9,
                CycleNumber = 2,
                AnchorDate = new DateTime(2026, 12, 15),
            }],
            7,
            9,
            new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AsOf,
            330);

        Assert.Equal(MemberWorkoutCycleClock.ToProgramStartUtc(existing.AnchorDate, 330), start);
    }

    [Fact]
    public void Immediate_restart_is_blocked_while_a_session_is_in_progress()
    {
        var evaluation = MemberWorkoutRestartRules.Evaluate(
            new DateTime(2026, 11, 30),
            "Return",
            AsOf,
            0,
            hasInProgressSession: true,
            cycles: [],
            userId: 7,
            workoutPlanId: 9);

        Assert.Equal(MemberWorkoutRestartOutcome.BlockedByInProgressSession, evaluation.Outcome);
        Assert.Equal(MemberWorkoutRestartRules.InProgressMessage, evaluation.Error);
    }

    [Fact]
    public void Same_date_and_reason_is_idempotent_and_a_different_reason_conflicts()
    {
        var existing = Cycle(8, 7, new DateTime(2026, 11, 30), "Return", 2);
        var retry = MemberWorkoutRestartRules.Evaluate(
            existing.AnchorDate, " Return ", AsOf, 0, false, [existing], 7, 9);
        var other = MemberWorkoutRestartRules.Evaluate(
            existing.AnchorDate, "Different reason", AsOf, 0, false, [existing], 7, 9);

        Assert.Equal(MemberWorkoutRestartOutcome.Idempotent, retry.Outcome);
        Assert.Equal(8, retry.MatchingCycleId);
        Assert.Equal(MemberWorkoutRestartOutcome.ConflictDifferentReason, other.Outcome);
    }

    [Fact]
    public void Another_members_cycle_does_not_move_this_members_start()
    {
        var otherMember = Cycle(3, 99, new DateTime(2026, 11, 1), "Theirs");
        var start = MemberWorkoutCycleClock.ResolveProgramStartDate(
            [otherMember],
            userId: 7,
            workoutPlanId: 9,
            earliestActiveScheduleCreatedUtc: new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc),
            planCreatedUtc: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            AsOf,
            0);

        Assert.Equal(new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc), start);
    }

    [Fact]
    public void Reason_is_required()
    {
        Assert.Equal(MemberWorkoutRestartRules.ReasonRequiredMessage, MemberWorkoutRestartRules.ValidateReason("  "));
        Assert.Null(MemberWorkoutRestartRules.ValidateReason("Back from a break"));
    }

    [Fact]
    public void Cycle_anchor_wins_over_an_earlier_schedule_date()
    {
        var scheduleCreated = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc);
        var cycle = Cycle(5, 7, new DateTime(2026, 11, 30), "Restart", 2);
        var start = MemberWorkoutCycleClock.ResolveProgramStartDate(
            [cycle], 7, 9, scheduleCreated, new DateTime(2026, 1, 1), AsOf, 0);

        Assert.Equal(new DateTime(2026, 11, 30), MemberWorkoutCycleClock.LocalDate(start, 0));
    }

    [Fact]
    public void Future_cycle_with_no_earlier_cycle_keeps_the_schedule_clock()
    {
        var scheduleCreated = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        var future = Cycle(4, 7, new DateTime(2026, 12, 20), "Later", 1);
        var start = MemberWorkoutCycleClock.ResolveProgramStartDate(
            [future], 7, 9, scheduleCreated, new DateTime(2026, 1, 1), AsOf, 0);

        Assert.Null(MemberWorkoutCycleClock.SelectEffectiveAnchor([future], 7, 9, AsOf, 0));
        Assert.Equal(scheduleCreated, start);
    }

    [Fact]
    public void New_cycle_links_the_latest_cycle_even_when_it_has_not_started()
    {
        var started = Cycle(1, 7, new DateTime(2026, 10, 1), "Start", 1);
        var scheduled = Cycle(2, 7, new DateTime(2026, 12, 20), "Holiday", 2);
        var evaluation = MemberWorkoutRestartRules.Evaluate(
            new DateTime(2026, 12, 10), "Earlier return", AsOf, 0, false, [started, scheduled], 7, 9);

        Assert.Equal(MemberWorkoutRestartOutcome.CreateScheduled, evaluation.Outcome);
        Assert.Equal(2, evaluation.PreviousCycleId);
        Assert.Equal(3, evaluation.NextCycleNumber);
    }

    [Fact]
    public void Scheduled_message_names_the_restart_date()
    {
        var message = MemberWorkoutRestartRules.BuildRestartMessage(
            true, new DateTime(2026, 12, 15), 61, 9, false);

        Assert.Contains("Restart scheduled for 2026-12-15", message, StringComparison.Ordinal);
        Assert.Contains("keeps the current program", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Restart_requires_an_assignment_and_an_active_unexpired_membership()
    {
        Assert.False(MemberWorkoutRestartRules.HasRestartableAssignment(false, false));
        Assert.True(MemberWorkoutRestartRules.HasRestartableAssignment(true, false));
        Assert.True(MemberWorkoutRestartRules.HasRestartableAssignment(false, true));

        var today = new DateTime(2026, 11, 30);
        Assert.True(UserMembershipRules.AllowsWorkoutAndDietAssignment(
            MembershipStatus.Active, today.AddDays(10), today));
        Assert.False(UserMembershipRules.AllowsWorkoutAndDietAssignment(
            MembershipStatus.Active, today.AddDays(-1), today));
        Assert.False(UserMembershipRules.AllowsWorkoutAndDietAssignment(
            MembershipStatus.Frozen, today.AddDays(10), today));
    }
}
