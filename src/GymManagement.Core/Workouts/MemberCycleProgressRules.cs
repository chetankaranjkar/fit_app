using GymManagement.Core.DTOs;

namespace GymManagement.Core.Workouts;

public sealed class MemberCycleProgressFacts
{
    public DateTime AsOfUtc { get; init; }
    public int UtcOffsetMinutes { get; init; }
    public IReadOnlyList<MemberCycleProgressCycle> Cycles { get; init; } = Array.Empty<MemberCycleProgressCycle>();
    public IReadOnlyList<MemberCycleProgressSession> Sessions { get; init; } = Array.Empty<MemberCycleProgressSession>();
    public IReadOnlyList<MemberCycleProgressSet> Sets { get; init; } = Array.Empty<MemberCycleProgressSet>();
    public IReadOnlyList<MemberCycleProgressAttendance> Attendance { get; init; } = Array.Empty<MemberCycleProgressAttendance>();
    public IReadOnlyList<MemberCycleProgressMeasurement> Measurements { get; init; } = Array.Empty<MemberCycleProgressMeasurement>();
    public IReadOnlyDictionary<int, string> PlanNames { get; init; } = new Dictionary<int, string>();
}

public sealed class MemberCycleProgressCycle
{
    public int Id { get; init; }
    public int WorkoutPlanId { get; init; }
    public int CycleNumber { get; init; }
    public DateTime AnchorDate { get; init; }
    public string Reason { get; init; } = "";
    public bool IsDeleted { get; init; }
}

public sealed class MemberCycleProgressSession
{
    public int Id { get; init; }
    public int? WorkoutPlanId { get; init; }
    public int? MemberWorkoutCycleId { get; init; }
    public DateTime OccurredUtc { get; init; }
    public DateTime? WorkoutDate { get; init; }
    public string? Status { get; init; }
    public bool IsCompleted { get; init; }
    public bool HasTrackedRows { get; init; }
}

public sealed class MemberCycleProgressSet
{
    public int SessionId { get; init; }
    public bool Legacy { get; init; }
    public int ExerciseId { get; init; }
    public string ExerciseName { get; init; } = "";
    public bool NameIsSnapshot { get; init; }
    public int? TargetReps { get; init; }
    public decimal? TargetWeight { get; init; }
    public int? ActualReps { get; init; }
    public decimal? ActualWeight { get; init; }
    public bool IsCompleted { get; init; }
}

public sealed class MemberCycleProgressAttendance
{
    public DateTime CheckInUtc { get; init; }
}

public sealed class MemberCycleProgressMeasurement
{
    public DateTime MeasurementDate { get; init; }
    public decimal? WeightKg { get; init; }
    public decimal? BodyFatPct { get; init; }
    public decimal? MuscleMassKg { get; init; }
    public decimal? ChestCm { get; init; }
    public decimal? WaistCm { get; init; }
    public decimal? HipsCm { get; init; }
    public decimal? BicepsCm { get; init; }
    public decimal? ThighsCm { get; init; }
}

public static class MemberCycleProgressRules
{
    public const string EmptyMessage = "No workout cycles or recorded workouts to compare.";
    public const string Kg = "kg";
    public const string Reps = "reps";
    public const string SourceOriginal = "OriginalClock";
    public const string SourceRestart = "Restart";
    public const string SourceUnlinked = "Unlinked";
    public const string SourceScheduled = "Scheduled";

    public static MemberCycleProgressReportDto Build(MemberCycleProgressFacts facts)
    {
        var offset = MemberWorkoutHistoryRules.ClampOffset(facts.UtcOffsetMinutes);
        var asOfLocal = facts.AsOfUtc.AddMinutes(offset).Date;
        var cycles = facts.Cycles.Where(c => !c.IsDeleted).ToList();
        var setsBySession = facts.Sets.GroupBy(s => s.SessionId).ToDictionary(g => g.Key, g => (IReadOnlyList<MemberCycleProgressSet>)g.ToList());
        var periods = new List<PeriodWork>();

        var planIds = cycles.Select(c => c.WorkoutPlanId)
            .Concat(facts.Sessions.Where(s => s.WorkoutPlanId.HasValue).Select(s => s.WorkoutPlanId!.Value))
            .Distinct()
            .OrderBy(id => id);
        foreach (var planId in planIds)
            periods.AddRange(PeriodsForPlan(facts, planId, cycles, offset, asOfLocal, setsBySession));

        var noPlan = facts.Sessions.Where(s => !s.WorkoutPlanId.HasValue).ToList();
        if (noPlan.Count > 0)
            periods.Add(BuildLoose(facts, "No plan recorded", "unlinked:none", null, noPlan, offset, setsBySession, SourceUnlinked));

        if (periods.Count == 0)
            return new MemberCycleProgressReportDto { EmptyMessage = EmptyMessage };

        var ordered = periods
            .OrderBy(p => p.Dto.PlanName)
            .ThenBy(p => p.SortDate)
            .ThenBy(p => p.Dto.CycleNumber ?? 0)
            .ToList();
        return new MemberCycleProgressReportDto
        {
            Periods = ordered.Select(p => p.Dto).ToList(),
            Comparisons = Pair(ordered),
        };
    }

    private static IEnumerable<PeriodWork> PeriodsForPlan(
        MemberCycleProgressFacts facts,
        int planId,
        IReadOnlyList<MemberCycleProgressCycle> cycles,
        int offset,
        DateTime asOfLocal,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession)
    {
        var planCycles = cycles
            .Where(c => c.WorkoutPlanId == planId)
            .OrderBy(c => c.AnchorDate.Date)
            .ThenBy(c => c.CycleNumber)
            .ThenBy(c => c.Id)
            .ToList();
        var planSessions = facts.Sessions.Where(s => s.WorkoutPlanId == planId).ToList();
        var known = planCycles.Select(c => c.Id).ToHashSet();
        DateTime? firstAnchor = planCycles.Count == 0 ? null : planCycles[0].AnchorDate.Date;
        var planName = facts.PlanNames.TryGetValue(planId, out var name) && !string.IsNullOrWhiteSpace(name)
            ? name
            : $"Plan #{planId}";

        var original = planSessions
            .Where(s => s.MemberWorkoutCycleId == null && (firstAnchor == null || SessionDate(s, offset) < firstAnchor))
            .ToList();
        if (original.Count > 0)
        {
            var start = original.Min(s => SessionDate(s, offset));
            var end = firstAnchor ?? asOfLocal.AddDays(1);
            yield return BuildBound(
                facts, planName, $"original:{planId}", null, null, planId,
                firstAnchor == null ? "Original clock" : "Before the first restart",
                null, SourceOriginal, start, end, false, original, offset, setsBySession, start);
        }

        var loose = planSessions.Where(s =>
            (s.MemberWorkoutCycleId == null && firstAnchor != null && SessionDate(s, offset) >= firstAnchor)
            || (s.MemberWorkoutCycleId is int cycleId && !known.Contains(cycleId))).ToList();
        if (loose.Count > 0)
            yield return BuildLoose(facts, planName, $"unlinked:{planId}", planId, loose, offset, setsBySession, SourceUnlinked);

        for (var i = 0; i < planCycles.Count; i++)
        {
            var cycle = planCycles[i];
            var next = i + 1 < planCycles.Count ? planCycles[i + 1] : null;
            var scheduled = cycle.AnchorDate.Date > asOfLocal;
            var stamped = planSessions.Where(s => s.MemberWorkoutCycleId == cycle.Id).ToList();
            DateTime? end = scheduled ? null : next?.AnchorDate.Date ?? asOfLocal.AddDays(1);
            var source = scheduled ? SourceScheduled : SourceRestart;
            var label = scheduled
                ? $"Cycle {cycle.CycleNumber} · scheduled"
                : cycle.CycleNumber <= 1 && string.IsNullOrWhiteSpace(cycle.Reason)
                    ? $"Cycle {cycle.CycleNumber}"
                    : $"Cycle {cycle.CycleNumber} · restart";
            yield return BuildBound(
                facts, planName, $"cycle:{cycle.Id}", cycle.Id, cycle.CycleNumber, planId,
                label, cycle.Reason, source,
                scheduled ? null : cycle.AnchorDate.Date,
                end,
                scheduled,
                stamped,
                offset,
                setsBySession,
                cycle.AnchorDate.Date);
        }
    }

    private static PeriodWork BuildLoose(
        MemberCycleProgressFacts facts,
        string planName,
        string key,
        int? planId,
        IReadOnlyList<MemberCycleProgressSession> sessions,
        int offset,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession,
        string source)
    {
        var work = ScoreSessions(sessions, setsBySession);
        return new PeriodWork(new MemberCyclePeriodDto
        {
            Key = key,
            WorkoutPlanId = planId,
            PlanName = planName,
            Label = "Recorded without a cycle",
            Source = source,
            WindowKnown = false,
            CompletedWorkouts = work.CompletedWorkouts,
            CompletedSets = work.CompletedSets,
            TotalSets = work.TotalSets,
            RecordedVolume = work.Volume,
            VolumeComparable = work.Comparable,
            VolumeNote = work.Note,
            Measurements = Array.Empty<MemberCycleMeasurementDto>(),
            Exercises = ExercisesFor(sessions, setsBySession),
        }, DateTime.MaxValue);
    }

    private static PeriodWork BuildBound(
        MemberCycleProgressFacts facts,
        string planName,
        string key,
        int? cycleId,
        int? cycleNumber,
        int planId,
        string label,
        string? reason,
        string source,
        DateTime? start,
        DateTime? endExclusive,
        bool scheduled,
        IReadOnlyList<MemberCycleProgressSession> sessions,
        int offset,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession,
        DateTime sortDate)
    {
        var windowKnown = start.HasValue && endExclusive.HasValue && !scheduled;
        var work = ScoreSessions(sessions, setsBySession);
        return new PeriodWork(new MemberCyclePeriodDto
        {
            Key = key,
            CycleId = cycleId,
            CycleNumber = cycleNumber,
            WorkoutPlanId = planId,
            PlanName = planName,
            Label = label,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            Source = source,
            AnchorDate = start?.ToString("yyyy-MM-dd"),
            WindowEndDate = endExclusive?.AddDays(-1).ToString("yyyy-MM-dd"),
            WindowKnown = windowKnown,
            RecordedVisitDays = windowKnown ? CountVisits(facts, offset, start!.Value, endExclusive!.Value) : null,
            CompletedWorkouts = work.CompletedWorkouts,
            CompletedSets = work.CompletedSets,
            TotalSets = work.TotalSets,
            RecordedVolume = work.Volume,
            VolumeComparable = work.Comparable,
            VolumeNote = work.Note,
            Measurements = windowKnown ? MeasurementsIn(facts, start!.Value, endExclusive!.Value) : Array.Empty<MemberCycleMeasurementDto>(),
            Exercises = ExercisesFor(sessions, setsBySession),
        }, sortDate);
    }

    private static int CountVisits(MemberCycleProgressFacts facts, int offset, DateTime start, DateTime endExclusive) =>
        facts.Attendance
            .Select(a => a.CheckInUtc.AddMinutes(offset).Date)
            .Where(d => d >= start && d < endExclusive)
            .Distinct()
            .Count();

    private static IReadOnlyList<MemberCycleMeasurementDto> MeasurementsIn(
        MemberCycleProgressFacts facts, DateTime start, DateTime endExclusive)
    {
        var rows = facts.Measurements
            .Where(m => m.MeasurementDate.Date >= start && m.MeasurementDate.Date < endExclusive)
            .OrderBy(m => m.MeasurementDate)
            .ToList();
        if (rows.Count == 0)
            return Array.Empty<MemberCycleMeasurementDto>();

        return MetricDefs
            .Select(def => Snapshot(def, rows))
            .Where(row => row != null)
            .Cast<MemberCycleMeasurementDto>()
            .ToList();
    }

    private static MemberCycleMeasurementDto? Snapshot(MetricDef def, IReadOnlyList<MemberCycleProgressMeasurement> rows)
    {
        var values = rows.Select(def.Read).Where(v => v.HasValue).Select(v => v!.Value).ToList();
        if (values.Count == 0)
            return null;
        var change = values.Count >= 2 ? values[^1] - values[0] : (decimal?)null;
        return new MemberCycleMeasurementDto
        {
            Metric = def.Name,
            Unit = def.Unit,
            FirstRecorded = values[0],
            LatestRecorded = values[^1],
            RecordedChange = change,
            RecordedCount = values.Count,
            Note = values.Count < 2 ? "Not enough logged data" : null,
        };
    }

    private static WorkScore ScoreSessions(
        IReadOnlyList<MemberCycleProgressSession> sessions,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession)
    {
        var completedSessions = sessions.Where(IsCompleted).ToList();
        if (completedSessions.Count == 0)
            return new WorkScore(0, 0, 0, null, false, "No completed workouts");

        decimal sum = 0;
        var any = false;
        var incomplete = false;
        var completedSets = 0;
        var totalSets = 0;
        foreach (var session in completedSessions)
        {
            var work = WorkFor(session, setsBySession);
            completedSets += work.CompletedSets;
            totalSets += work.TotalSets;
            if (!work.VolumeComplete || (work.Volume == null && work.CompletedSets > 0))
                incomplete = true;
            else if (work.Volume.HasValue)
            {
                any = true;
                sum += work.Volume.Value;
            }
        }

        if (incomplete || !any)
            return new WorkScore(completedSessions.Count, completedSets, totalSets, null, false,
                "Volume is incomplete because some completed sets are missing weight or reps.");
        return new WorkScore(completedSessions.Count, completedSets, totalSets, sum, true, "Recorded volume");
    }

    private static RecordedWork WorkFor(
        MemberCycleProgressSession session,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession)
    {
        setsBySession.TryGetValue(session.Id, out var rows);
        rows ??= Array.Empty<MemberCycleProgressSet>();
        if (session.HasTrackedRows)
        {
            var tracked = rows.Where(r => !r.Legacy).ToList();
            return RecordedWork.FromSources(
                true,
                tracked.Count,
                tracked.Where(r => r.IsCompleted).Select(r => new PerformedSet(r.ActualWeight, r.ActualReps)).ToList(),
                Array.Empty<PerformedSet>());
        }

        var legacy = rows.Where(r => r.Legacy).Select(r => new PerformedSet(r.ActualWeight, r.ActualReps)).ToList();
        return RecordedWork.FromSources(false, 0, Array.Empty<PerformedSet>(), legacy);
    }

    private static IReadOnlyList<MemberCycleExerciseDto> ExercisesFor(
        IReadOnlyList<MemberCycleProgressSession> sessions,
        IReadOnlyDictionary<int, IReadOnlyList<MemberCycleProgressSet>> setsBySession)
    {
        var completedIds = sessions.Where(IsCompleted).Select(s => s.Id).ToHashSet();
        var rows = completedIds
            .SelectMany(id => setsBySession.TryGetValue(id, out var list) ? list : Array.Empty<MemberCycleProgressSet>())
            .Where(r => r.ExerciseId > 0)
            .ToList();
        return rows
            .GroupBy(r => (r.ExerciseId, Unit: UnitOf(r)))
            .Where(g => g.Key.Unit != null)
            .Select(g => ExerciseRow(g.Key.ExerciseId, g.Key.Unit!, g.ToList()))
            .OrderBy(r => r.ExerciseName)
            .ToList();
    }

    private static MemberCycleExerciseDto ExerciseRow(int exerciseId, string unit, IReadOnlyList<MemberCycleProgressSet> rows)
    {
        var name = rows.LastOrDefault(r => !string.IsNullOrWhiteSpace(r.ExerciseName))?.ExerciseName ?? $"Exercise #{exerciseId}";
        var targets = unit == Kg
            ? rows.Where(r => r.TargetWeight.HasValue).Select(r => r.TargetWeight!.Value).Distinct().ToList()
            : rows.Where(r => r.TargetReps.HasValue).Select(r => (decimal)r.TargetReps!.Value).Distinct().ToList();
        decimal? recorded = unit == Kg
            ? MaxOrNull(rows.Where(r => r.IsCompleted && r.ActualWeight.HasValue && r.ActualReps.HasValue).Select(r => r.ActualWeight!.Value))
            : MaxOrNull(rows.Where(r => r.IsCompleted && !r.ActualWeight.HasValue && r.ActualReps.HasValue).Select(r => (decimal)r.ActualReps!.Value));
        return new MemberCycleExerciseDto
        {
            ExerciseId = exerciseId,
            ExerciseName = name,
            Unit = unit,
            AssignedTarget = targets.Count == 1 ? targets[0] : null,
            AssignedTargetsVary = targets.Count > 1,
            RecordedBest = recorded,
            Note = recorded == null ? "No recorded result" : targets.Count == 0 ? "No assigned target" : null,
        };
    }

    private static List<MemberCycleComparisonDto> Pair(IReadOnlyList<PeriodWork> ordered)
    {
        var pairs = new List<MemberCycleComparisonDto>();
        foreach (var group in ordered.Where(p => p.Dto.Source is SourceOriginal or SourceRestart).GroupBy(p => p.Dto.WorkoutPlanId))
        {
            var chain = group.OrderBy(p => p.SortDate).ThenBy(p => p.Dto.CycleNumber ?? 0).ToList();
            for (var i = 1; i < chain.Count; i++)
                pairs.Add(Compare(chain[i - 1].Dto, chain[i].Dto));
        }
        return pairs;
    }

    private static MemberCycleComparisonDto Compare(MemberCyclePeriodDto earlier, MemberCyclePeriodDto later)
    {
        var keys = earlier.Exercises.Select(e => (e.ExerciseId, e.Unit))
            .Concat(later.Exercises.Select(e => (e.ExerciseId, e.Unit)))
            .Distinct();
        var exercises = keys.Select(key =>
        {
            var left = earlier.Exercises.FirstOrDefault(e => e.ExerciseId == key.ExerciseId && e.Unit == key.Unit);
            var right = later.Exercises.FirstOrDefault(e => e.ExerciseId == key.ExerciseId && e.Unit == key.Unit);
            var both = left?.RecordedBest != null && right?.RecordedBest != null;
            return new MemberCycleExerciseComparisonDto
            {
                ExerciseId = key.ExerciseId,
                ExerciseName = right?.ExerciseName ?? left?.ExerciseName ?? $"Exercise #{key.ExerciseId}",
                EarlierExerciseName = left != null && right != null && left.ExerciseName != right.ExerciseName ? left.ExerciseName : null,
                Unit = key.Unit,
                Comparable = both,
                Reason = both ? null : "Not recorded in both cycles",
                EarlierRecorded = left?.RecordedBest,
                LaterRecorded = right?.RecordedBest,
                RecordedChange = both ? right!.RecordedBest - left!.RecordedBest : null,
                EarlierAssignedTarget = left?.AssignedTarget,
                LaterAssignedTarget = right?.AssignedTarget,
            };
        }).OrderBy(e => e.ExerciseName).ToList();

        var metricKeys = earlier.Measurements.Select(m => m.Metric)
            .Concat(later.Measurements.Select(m => m.Metric))
            .Distinct();
        var measurements = metricKeys.Select(metric =>
        {
            var left = earlier.Measurements.FirstOrDefault(m => m.Metric == metric);
            var right = later.Measurements.FirstOrDefault(m => m.Metric == metric);
            var both = left?.LatestRecorded != null && right?.LatestRecorded != null && left.Unit == right.Unit;
            return new MemberCycleMeasurementComparisonDto
            {
                Metric = metric,
                Unit = left?.Unit ?? right?.Unit ?? "",
                Comparable = both,
                Reason = both ? null : "Not recorded in both cycles",
                EarlierRecorded = left?.LatestRecorded,
                LaterRecorded = right?.LatestRecorded,
                RecordedChange = both ? right!.LatestRecorded - left!.LatestRecorded : null,
            };
        }).ToList();

        return new MemberCycleComparisonDto
        {
            EarlierKey = earlier.Key,
            LaterKey = later.Key,
            EarlierLabel = earlier.Label,
            LaterLabel = later.Label,
            PlanName = later.PlanName,
            Exercises = exercises,
            Measurements = measurements,
        };
    }

    private static bool IsCompleted(MemberCycleProgressSession session) =>
        MemberWorkoutHistoryRules.NormalizeStatus(session.Status, session.IsCompleted) == "Completed";

    private static DateTime SessionDate(MemberCycleProgressSession session, int offset) =>
        session.WorkoutDate?.Date ?? session.OccurredUtc.AddMinutes(offset).Date;

    private static decimal? MaxOrNull(IEnumerable<decimal> values)
    {
        decimal? best = null;
        foreach (var value in values)
        {
            if (best == null || value > best)
                best = value;
        }
        return best;
    }

    private static string? UnitOf(MemberCycleProgressSet row)
    {
        if (row.ActualWeight.HasValue || row.TargetWeight.HasValue)
            return Kg;
        if (row.ActualReps.HasValue || row.TargetReps.HasValue)
            return Reps;
        return null;
    }

    private static readonly MetricDef[] MetricDefs =
    [
        new("Weight", Kg, m => m.WeightKg),
        new("Body fat", "%", m => m.BodyFatPct),
        new("Muscle mass", Kg, m => m.MuscleMassKg),
        new("Chest", "cm", m => m.ChestCm),
        new("Waist", "cm", m => m.WaistCm),
        new("Hips", "cm", m => m.HipsCm),
        new("Biceps", "cm", m => m.BicepsCm),
        new("Thighs", "cm", m => m.ThighsCm),
    ];

    private sealed record MetricDef(string Name, string Unit, Func<MemberCycleProgressMeasurement, decimal?> Read);
    private sealed record WorkScore(int CompletedWorkouts, int CompletedSets, int TotalSets, decimal? Volume, bool Comparable, string Note);
    private sealed record PeriodWork(MemberCyclePeriodDto Dto, DateTime SortDate);
}
