using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberWorkoutCheckpointService : IMemberWorkoutCheckpointService
{
    private readonly ApplicationDbContext _db;

    public MemberWorkoutCheckpointService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AttachAsync(MemberCycleProgressReportDto report, int userId, int utcOffsetMinutes, CancellationToken ct = default)
    {
        await EnsureCheckpointsAsync(userId, utcOffsetMinutes, ct);
        var asOfLocal = DateTime.UtcNow.AddMinutes(utcOffsetMinutes).Date;
        var rows = await _db.MemberWorkoutCheckpoints.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.ScheduledDate)
            .ThenBy(c => c.DayNumber)
            .ToListAsync(ct);
        var cycleNumbers = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.UserId == userId)
            .ToDictionaryAsync(c => c.Id, c => c.CycleNumber, ct);

        report.Checkpoints = rows.Select(row => ToDto(row, cycleNumbers.GetValueOrDefault(row.MemberWorkoutCycleId), asOfLocal)).ToList();
        report.CheckpointComparisons = await BuildComparisonsAsync(userId, report.Checkpoints, ct);
        report.Review = await BuildReviewAsync(userId, report, ct);
    }

    public async Task<MemberWorkoutCheckpointDto> CompleteAsync(int userId, int checkpointId, CompleteMemberCheckpointDto dto, CancellationToken ct = default)
    {
        var checkpoint = await _db.MemberWorkoutCheckpoints.FirstOrDefaultAsync(c => c.Id == checkpointId && c.UserId == userId, ct)
            ?? throw new NotFoundException("Checkpoint not found.");
        if (string.Equals(checkpoint.Status, MemberWorkoutCheckpointRules.Skipped, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("A skipped checkpoint cannot be completed.");

        DateTime? recorded = null;
        if (dto.BodyMetricsLogId is int logId)
        {
            var log = await _db.BodyMetricsLogs.AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == logId && m.UserId == userId && !m.IsDeleted, ct)
                ?? throw new InvalidOperationException("The selected measurement session was not found for this member.");
            checkpoint.BodyMetricsLogId = log.Id;
            recorded = log.MeasurementDate.Date;
        }

        if (!string.IsNullOrWhiteSpace(dto.PhotoSetKey))
        {
            var setKey = dto.PhotoSetKey.Trim();
            var photo = await _db.UserBodyImages.AsNoTracking()
                .Where(row => row.UserId == userId && row.PhotoSetKey == setKey)
                .OrderBy(row => row.ImageDate)
                .FirstOrDefaultAsync(ct)
                ?? throw new InvalidOperationException("The selected photo set was not found for this member.");
            checkpoint.PhotoSetKey = setKey;
            recorded ??= photo.ImageDate.Date;
        }

        if (recorded == null && checkpoint.BodyMetricsLogId == null && string.IsNullOrWhiteSpace(checkpoint.PhotoSetKey))
            throw new InvalidOperationException("Record a measurement or photo set before completing this checkpoint.");

        checkpoint.RecordedDate = recorded ?? checkpoint.RecordedDate;
        checkpoint.Status = MemberWorkoutCheckpointRules.Completed;
        if (!string.IsNullOrWhiteSpace(dto.Notes))
            checkpoint.Notes = dto.Notes.Trim();
        checkpoint.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var cycleNumber = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.Id == checkpoint.MemberWorkoutCycleId)
            .Select(c => (int?)c.CycleNumber)
            .FirstOrDefaultAsync(ct);
        return ToDto(checkpoint, cycleNumber, DateTime.UtcNow.Date);
    }

    public async Task<MemberWorkoutCheckpointDto> SkipAsync(int userId, int checkpointId, SkipMemberCheckpointDto dto, CancellationToken ct = default)
    {
        var checkpoint = await _db.MemberWorkoutCheckpoints.FirstOrDefaultAsync(c => c.Id == checkpointId && c.UserId == userId, ct)
            ?? throw new NotFoundException("Checkpoint not found.");
        if (string.Equals(checkpoint.Status, MemberWorkoutCheckpointRules.Completed, StringComparison.OrdinalIgnoreCase)
            || checkpoint.RecordedDate.HasValue)
            throw new InvalidOperationException("A completed checkpoint cannot be skipped.");

        checkpoint.Status = MemberWorkoutCheckpointRules.Skipped;
        checkpoint.SkipReason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim();
        checkpoint.UpdatedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var cycleNumber = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.Id == checkpoint.MemberWorkoutCycleId)
            .Select(c => (int?)c.CycleNumber)
            .FirstOrDefaultAsync(ct);
        return ToDto(checkpoint, cycleNumber, DateTime.UtcNow.Date);
    }

    private async Task EnsureCheckpointsAsync(int userId, int utcOffsetMinutes, CancellationToken ct)
    {
        var cycles = await _db.MemberWorkoutCycles
            .Where(c => c.UserId == userId)
            .Select(c => new { c.Id, c.WorkoutPlanId, c.AnchorDate })
            .ToListAsync(ct);
        if (cycles.Count == 0)
            return;

        var planIds = cycles.Select(c => c.WorkoutPlanId).Distinct().ToList();
        var plans = await _db.WorkoutPlans.AsNoTracking()
            .Where(p => planIds.Contains(p.Id))
            .Select(p => new { p.Id, p.DurationDays, p.CheckpointDays })
            .ToDictionaryAsync(p => p.Id, ct);

        var existing = await _db.MemberWorkoutCheckpoints
            .Where(c => c.UserId == userId)
            .Select(c => new { c.MemberWorkoutCycleId, c.DayNumber })
            .ToListAsync(ct);
        var existingKeys = existing.Select(c => (c.MemberWorkoutCycleId, c.DayNumber)).ToHashSet();

        foreach (var cycle in cycles)
        {
            if (!plans.TryGetValue(cycle.WorkoutPlanId, out var plan))
                continue;
            foreach (var day in MemberWorkoutCheckpointRules.ParseConfiguredDays(plan.CheckpointDays, plan.DurationDays))
            {
                if (existingKeys.Contains((cycle.Id, day)))
                    continue;
                _db.MemberWorkoutCheckpoints.Add(new Domain.Entities.MemberWorkoutCheckpoint
                {
                    UserId = userId,
                    MemberWorkoutCycleId = cycle.Id,
                    DayNumber = day,
                    ScheduledDate = MemberWorkoutCheckpointRules.ScheduledDate(cycle.AnchorDate, day),
                    Status = MemberWorkoutCheckpointRules.Pending,
                    CreatedDate = DateTime.UtcNow,
                });
            }
        }

        if (_db.ChangeTracker.HasChanges())
            await _db.SaveChangesAsync(ct);
    }

    private async Task<IReadOnlyList<MemberCheckpointComparisonDto>> BuildComparisonsAsync(
        int userId,
        IReadOnlyList<MemberWorkoutCheckpointDto> checkpoints,
        CancellationToken ct)
    {
        var logs = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(m => m.UserId == userId && !m.IsDeleted)
            .OrderBy(m => m.MeasurementDate)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);
        if (logs.Count == 0)
            return Array.Empty<MemberCheckpointComparisonDto>();

        var comparisons = new List<MemberCheckpointComparisonDto>();
        var first = logs.First();
        var last = logs.Last();
        comparisons.Add(Compare("baseline-current", "Baseline versus current", first, last));

        var completed = checkpoints.Where(c => c.Status == MemberWorkoutCheckpointRules.Completed && c.RecordedDate != null).ToList();
        AddCheckpointPair(comparisons, completed, 30, 60, logs);
        if (completed.Count >= 2)
        {
            var earlier = LogOnOrBefore(logs, DateTime.Parse(completed[0].RecordedDate!));
            var later = LogOnOrBefore(logs, DateTime.Parse(completed[^1].RecordedDate!));
            if (earlier != null && later != null && earlier.Id != later.Id)
                comparisons.Add(Compare("first-final", "First versus final checkpoint", earlier, later));
        }

        var cycles = checkpoints.Select(c => c.MemberWorkoutCycleId).Distinct().ToList();
        if (cycles.Count >= 2)
        {
            var previous = checkpoints.Where(c => c.MemberWorkoutCycleId == cycles[^2] && c.RecordedDate != null).LastOrDefault();
            var current = checkpoints.Where(c => c.MemberWorkoutCycleId == cycles[^1] && c.RecordedDate != null).LastOrDefault();
            if (previous?.RecordedDate != null && current?.RecordedDate != null)
            {
                var earlier = LogOnOrBefore(logs, DateTime.Parse(previous.RecordedDate));
                var later = LogOnOrBefore(logs, DateTime.Parse(current.RecordedDate));
                if (earlier != null && later != null && earlier.Id != later.Id)
                    comparisons.Add(Compare("cycle-previous", "Current cycle versus previous cycle", earlier, later));
            }
        }

        return comparisons;
    }

    private async Task<MemberTransformationReviewDto> BuildReviewAsync(int userId, MemberCycleProgressReportDto report, CancellationToken ct)
    {
        var logs = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(m => m.UserId == userId && !m.IsDeleted)
            .OrderBy(m => m.MeasurementDate)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);
        var photos = await _db.UserBodyImages.AsNoTracking().CountAsync(p => p.UserId == userId, ct);
        var assessmentNotes = await _db.TrainerMemberAssessments.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AssessmentDate)
            .Select(a => a.ProgressObservations ?? a.NextProgramRecommendations)
            .Where(note => note != null && note != "")
            .Take(5)
            .ToListAsync(ct);
        var notes = assessmentNotes.Count > 0
            ? assessmentNotes.Where(note => !string.IsNullOrWhiteSpace(note)).Select(note => note!).ToList()
            : logs
                .Where(m => !string.IsNullOrWhiteSpace(m.MeasurementNotes))
                .Select(m => $"{m.MeasurementDate:yyyy-MM-dd}: {m.MeasurementNotes}")
                .Take(8)
                .ToList();

        string? Change(decimal? earlier, decimal? later, string unit, bool percentagePoints = false)
        {
            if (earlier is null or <= 0 || later is null or <= 0)
                return null;
            var delta = later.Value - earlier.Value;
            var sign = delta > 0 ? "+" : "";
            return percentagePoints
                ? $"{sign}{delta:0.0} percentage points"
                : $"{sign}{delta:0.0} {unit}";
        }

        var first = logs.FirstOrDefault();
        var last = logs.LastOrDefault();
        var circumferences = new List<string>();
        if (first != null && last != null && first.Id != last.Id)
        {
            AddCircumference(circumferences, "Waist", first.WaistCm, last.WaistCm);
            AddCircumference(circumferences, "Chest", first.ChestCm, last.ChestCm);
            AddCircumference(circumferences, "Hips", first.HipsCm, last.HipsCm);
            AddCircumference(circumferences, "Shoulders", first.ShouldersCm, last.ShouldersCm);
        }

        var latestPeriod = report.Periods.LastOrDefault();
        return new MemberTransformationReviewDto
        {
            WeightChange = first != null && last != null && first.Id != last.Id ? Change(first.WeightKg, last.WeightKg, "kg") : null,
            MuscleMassChange = first != null && last != null && first.Id != last.Id ? Change(first.MuscleMassKg, last.MuscleMassKg, "kg") : null,
            BodyFatChange = first != null && last != null && first.Id != last.Id ? Change(first.BodyFatPct, last.BodyFatPct, "%", true) : null,
            CircumferenceChanges = circumferences,
            ExercisePerformance = latestPeriod == null
                ? null
                : $"{latestPeriod.CompletedSets} recorded completed sets in {latestPeriod.Label}.",
            WorkoutConsistency = latestPeriod == null
                ? null
                : $"{latestPeriod.CompletedWorkouts} recorded completed workouts in {latestPeriod.Label}.",
            Attendance = latestPeriod?.RecordedVisitDays == null
                ? null
                : $"{latestPeriod.RecordedVisitDays} recorded check-in days in {latestPeriod.Label}.",
            ProgressPhotoCount = photos,
            TrainerAssessmentNotes = notes,
        };
    }

    private static void AddCheckpointPair(
        List<MemberCheckpointComparisonDto> comparisons,
        List<MemberWorkoutCheckpointDto> completed,
        int earlierDay,
        int laterDay,
        List<Domain.Entities.BodyMetricsLog> logs)
    {
        var earlier = completed.FirstOrDefault(c => c.DayNumber == earlierDay);
        var later = completed.FirstOrDefault(c => c.DayNumber == laterDay);
        if (earlier?.RecordedDate == null || later?.RecordedDate == null)
            return;
        var earlierLog = LogOnOrBefore(logs, DateTime.Parse(earlier.RecordedDate));
        var laterLog = LogOnOrBefore(logs, DateTime.Parse(later.RecordedDate));
        if (earlierLog == null || laterLog == null || earlierLog.Id == laterLog.Id)
            return;
        comparisons.Add(Compare($"day-{earlierDay}-{laterDay}", $"Day {earlierDay} versus Day {laterDay}", earlierLog, laterLog));
    }

    private static MemberCheckpointComparisonDto Compare(string key, string label, Domain.Entities.BodyMetricsLog earlier, Domain.Entities.BodyMetricsLog later)
    {
        return new MemberCheckpointComparisonDto
        {
            Key = key,
            Label = label,
            EarlierDate = earlier.MeasurementDate.ToString("yyyy-MM-dd"),
            LaterDate = later.MeasurementDate.ToString("yyyy-MM-dd"),
            Measurements =
            [
                Measure("Weight", "kg", earlier.WeightKg, later.WeightKg),
                Measure("Body fat", "%", earlier.BodyFatPct, later.BodyFatPct),
                Measure("Muscle mass", "kg", earlier.MuscleMassKg, later.MuscleMassKg),
                Measure("Waist", "cm", earlier.WaistCm, later.WaistCm),
                Measure("Chest", "cm", earlier.ChestCm, later.ChestCm),
            ],
        };
    }

    private static MemberCycleMeasurementComparisonDto Measure(string metric, string unit, decimal? earlier, decimal? later)
    {
        var comparable = earlier is > 0 && later is > 0;
        return new MemberCycleMeasurementComparisonDto
        {
            Metric = metric,
            Unit = unit,
            Comparable = comparable,
            EarlierRecorded = earlier is > 0 ? earlier : null,
            LaterRecorded = later is > 0 ? later : null,
            RecordedChange = comparable ? later - earlier : null,
            Reason = comparable ? null : "Both recorded values are required before a change is calculated.",
        };
    }

    private static void AddCircumference(List<string> rows, string label, decimal? earlier, decimal? later)
    {
        if (earlier is null or <= 0 || later is null or <= 0)
            return;
        var delta = later.Value - earlier.Value;
        rows.Add($"{label} {(delta > 0 ? "+" : "")}{delta:0.0} cm");
    }

    private static Domain.Entities.BodyMetricsLog? LogOnOrBefore(List<Domain.Entities.BodyMetricsLog> logs, DateTime date) =>
        logs.LastOrDefault(log => log.MeasurementDate.Date <= date.Date);

    private static MemberWorkoutCheckpointDto ToDto(Domain.Entities.MemberWorkoutCheckpoint row, int? cycleNumber, DateTime asOfLocal)
    {
        var status = MemberWorkoutCheckpointRules.ResolveStatus(row.Status, row.ScheduledDate, asOfLocal, row.RecordedDate);
        return new MemberWorkoutCheckpointDto
        {
            Id = row.Id,
            MemberWorkoutCycleId = row.MemberWorkoutCycleId,
            CycleNumber = cycleNumber,
            DayNumber = row.DayNumber,
            Label = MemberWorkoutCheckpointRules.Label(row.DayNumber),
            ScheduledDate = row.ScheduledDate.ToString("yyyy-MM-dd"),
            Status = status,
            RecordedDate = row.RecordedDate?.ToString("yyyy-MM-dd"),
            BodyMetricsLogId = row.BodyMetricsLogId,
            PhotoSetKey = row.PhotoSetKey,
            Notes = row.Notes,
            SkipReason = row.SkipReason,
        };
    }
}
