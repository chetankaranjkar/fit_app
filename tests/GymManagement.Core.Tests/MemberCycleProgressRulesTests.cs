using GymManagement.Core.Workouts;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class MemberCycleProgressRulesTests
{
    private static readonly DateTime AsOf = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Empty_history_is_empty_rather_than_zero_progress()
    {
        var report = MemberCycleProgressRules.Build(new MemberCycleProgressFacts { AsOfUtc = AsOf });

        Assert.Equal(MemberCycleProgressRules.EmptyMessage, report.EmptyMessage);
        Assert.Empty(report.Periods);
        Assert.Empty(report.Comparisons);
    }

    [Fact]
    public void Restart_keeps_earlier_sessions_on_the_original_clock()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            cycles:
            [
                Cycle(4, planId: 9, number: 2, anchor: new DateTime(2026, 11, 1), reason: "Back from travel"),
            ],
            sessions:
            [
                Session(1, planId: 9, cycleId: null, day: new DateTime(2026, 10, 10), completed: true),
                Session(2, planId: 9, cycleId: 4, day: new DateTime(2026, 11, 12), completed: true),
            ],
            sets:
            [
                Set(1, exerciseId: 3, name: "Back squat", target: 60, actual: 62.5m, reps: 5),
                Set(2, exerciseId: 3, name: "Back squat", target: 70, actual: 80, reps: 5),
            ]));

        var original = Assert.Single(report.Periods, p => p.Source == MemberCycleProgressRules.SourceOriginal);
        var restart = Assert.Single(report.Periods, p => p.CycleId == 4);
        Assert.Equal(1, original.CompletedWorkouts);
        Assert.Equal(1, restart.CompletedWorkouts);
        Assert.Equal("Back from travel", restart.Reason);
        var pair = Assert.Single(report.Comparisons);
        var squat = Assert.Single(pair.Exercises);
        Assert.True(squat.Comparable);
        Assert.Equal(62.5m, squat.EarlierRecorded);
        Assert.Equal(80m, squat.LaterRecorded);
        Assert.Equal(17.5m, squat.RecordedChange);
        Assert.Equal(60m, squat.EarlierAssignedTarget);
        Assert.Equal(70m, squat.LaterAssignedTarget);
        Assert.DoesNotContain("%", squat.Reason ?? "");
    }

    [Fact]
    public void Missing_weight_is_not_zero_and_blocks_a_volume_total()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            sessions: [Session(1, 3, null, new DateTime(2026, 11, 2), true)],
            sets:
            [
                Set(1, 8, "Row", target: 20, actual: 20, reps: 10),
                new MemberCycleProgressSet
                {
                    SessionId = 1,
                    ExerciseId = 8,
                    ExerciseName = "Row",
                    TargetWeight = 20,
                    ActualReps = 8,
                    IsCompleted = true,
                },
            ]));

        var period = Assert.Single(report.Periods);
        Assert.Null(period.RecordedVolume);
        Assert.False(period.VolumeComparable);
        Assert.Contains("missing weight or reps", period.VolumeNote);
    }

    [Fact]
    public void Reps_are_not_compared_with_weighted_sets()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            cycles: [Cycle(2, 3, 1, new DateTime(2026, 11, 1), "Restart")],
            sessions:
            [
                Session(1, 3, null, new DateTime(2026, 10, 1), true),
                Session(2, 3, 2, new DateTime(2026, 11, 3), true),
            ],
            sets:
            [
                new MemberCycleProgressSet
                {
                    SessionId = 1,
                    ExerciseId = 5,
                    ExerciseName = "Pull-up",
                    TargetReps = 8,
                    ActualReps = 6,
                    IsCompleted = true,
                },
                Set(2, 5, "Pull-up", target: 10, actual: 10, reps: 5),
            ]));

        var pair = Assert.Single(report.Comparisons);
        Assert.Equal(2, pair.Exercises.Count);
        Assert.All(pair.Exercises, exercise =>
        {
            Assert.False(exercise.Comparable);
            Assert.Null(exercise.RecordedChange);
        });
    }

    [Fact]
    public void A_missing_measurement_is_not_zero_and_has_no_percentage()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            cycles: [Cycle(2, 3, 1, new DateTime(2026, 11, 1), "Restart")],
            sessions:
            [
                Session(1, 3, null, new DateTime(2026, 10, 2), true),
            ],
            measurements:
            [
                new MemberCycleProgressMeasurement
                {
                    MeasurementDate = new DateTime(2026, 10, 5),
                    WeightKg = 80,
                },
            ],
            attendance:
            [
                new MemberCycleProgressAttendance { CheckInUtc = new DateTime(2026, 10, 2, 6, 0, 0, DateTimeKind.Utc) },
                new MemberCycleProgressAttendance { CheckInUtc = new DateTime(2026, 10, 2, 18, 0, 0, DateTimeKind.Utc) },
            ]));

        var original = Assert.Single(report.Periods, p => p.Source == MemberCycleProgressRules.SourceOriginal);
        Assert.Equal(1, original.RecordedVisitDays);
        var weight = Assert.Single(original.Measurements);
        Assert.Equal(80m, weight.LatestRecorded);
        Assert.Null(weight.RecordedChange);
        Assert.Equal("Not enough logged data", weight.Note);

        var restart = Assert.Single(report.Periods, p => p.CycleId == 2);
        Assert.Empty(restart.Measurements);
        Assert.Equal(0, restart.RecordedVisitDays);
        var compared = Assert.Single(report.Comparisons.SelectMany(c => c.Measurements));
        Assert.False(compared.Comparable);
        Assert.Null(compared.RecordedChange);
        Assert.Null(compared.LaterRecorded);
    }

    [Fact]
    public void A_scheduled_restart_does_not_claim_visits_or_absorb_the_current_clock()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            cycles: [Cycle(7, 3, 2, new DateTime(2026, 12, 15), "After the holiday")],
            sessions: [Session(1, 3, null, new DateTime(2026, 11, 20), true)],
            attendance: [new MemberCycleProgressAttendance { CheckInUtc = new DateTime(2026, 11, 20, 7, 0, 0, DateTimeKind.Utc) }]));

        var scheduled = Assert.Single(report.Periods, p => p.Source == MemberCycleProgressRules.SourceScheduled);
        Assert.Null(scheduled.RecordedVisitDays);
        Assert.Empty(scheduled.Measurements);
        var original = Assert.Single(report.Periods, p => p.Source == MemberCycleProgressRules.SourceOriginal);
        Assert.Equal(1, original.RecordedVisitDays);
        Assert.Empty(report.Comparisons);
    }

    [Fact]
    public void Tracked_sets_are_not_added_to_mirrored_logs()
    {
        var report = MemberCycleProgressRules.Build(Facts(
            sessions: [new MemberCycleProgressSession
            {
                Id = 1,
                WorkoutPlanId = 3,
                OccurredUtc = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc),
                WorkoutDate = new DateTime(2026, 11, 2),
                IsCompleted = true,
                HasTrackedRows = true,
            }],
            sets:
            [
                Set(1, 4, "Press", target: 40, actual: 40, reps: 8),
                new MemberCycleProgressSet
                {
                    SessionId = 1,
                    Legacy = true,
                    ExerciseId = 4,
                    ExerciseName = "Press",
                    ActualWeight = 40,
                    ActualReps = 8,
                    IsCompleted = true,
                },
            ]));

        var period = Assert.Single(report.Periods);
        Assert.Equal(320m, period.RecordedVolume);
        Assert.Equal(1, period.CompletedSets);
    }

    private static MemberCycleProgressFacts Facts(
        IReadOnlyList<MemberCycleProgressCycle>? cycles = null,
        IReadOnlyList<MemberCycleProgressSession>? sessions = null,
        IReadOnlyList<MemberCycleProgressSet>? sets = null,
        IReadOnlyList<MemberCycleProgressAttendance>? attendance = null,
        IReadOnlyList<MemberCycleProgressMeasurement>? measurements = null) => new()
    {
        AsOfUtc = AsOf,
        UtcOffsetMinutes = 0,
        Cycles = cycles ?? Array.Empty<MemberCycleProgressCycle>(),
        Sessions = sessions ?? Array.Empty<MemberCycleProgressSession>(),
        Sets = sets ?? Array.Empty<MemberCycleProgressSet>(),
        Attendance = attendance ?? Array.Empty<MemberCycleProgressAttendance>(),
        Measurements = measurements ?? Array.Empty<MemberCycleProgressMeasurement>(),
        PlanNames = new Dictionary<int, string> { [3] = "Strength", [9] = "Strength" },
    };

    private static MemberCycleProgressCycle Cycle(int id, int planId, int number, DateTime anchor, string reason) => new()
    {
        Id = id,
        WorkoutPlanId = planId,
        CycleNumber = number,
        AnchorDate = anchor,
        Reason = reason,
    };

    private static MemberCycleProgressSession Session(int id, int planId, int? cycleId, DateTime day, bool completed) => new()
    {
        Id = id,
        WorkoutPlanId = planId,
        MemberWorkoutCycleId = cycleId,
        OccurredUtc = day,
        WorkoutDate = day,
        IsCompleted = completed,
        HasTrackedRows = true,
    };

    private static MemberCycleProgressSet Set(int sessionId, int exerciseId, string name, decimal target, decimal actual, int reps) => new()
    {
        SessionId = sessionId,
        ExerciseId = exerciseId,
        ExerciseName = name,
        NameIsSnapshot = true,
        TargetWeight = target,
        ActualWeight = actual,
        TargetReps = reps,
        ActualReps = reps,
        IsCompleted = true,
    };
}
