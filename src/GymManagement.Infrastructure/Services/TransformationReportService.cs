using GymManagement.Core.Assessments;
using GymManagement.Core.Services;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GymManagement.Infrastructure.Services;

public sealed class TransformationReportService : ITransformationReportService
{
    private readonly ApplicationDbContext _db;
    private readonly IMemberSensitiveAccessService _access;
    private readonly IMemberCycleProgressService _cycleProgress;
    private readonly ITrainerMemberAssessmentService _assessments;
    private readonly IProgressPhotoStorage _photos;
    private readonly IWebRootPathResolver _webRoot;

    public TransformationReportService(
        ApplicationDbContext db,
        IMemberSensitiveAccessService access,
        IMemberCycleProgressService cycleProgress,
        ITrainerMemberAssessmentService assessments,
        IProgressPhotoStorage photos,
        IWebRootPathResolver webRoot)
    {
        _db = db;
        _access = access;
        _cycleProgress = cycleProgress;
        _assessments = assessments;
        _photos = photos;
        _webRoot = webRoot;
    }

    public async Task<byte[]> GeneratePdfAsync(int userId, bool includePhotos, int utcOffsetMinutes, CancellationToken ct = default)
    {
        await _access.EnsureCanAccessMemberAsync(userId, ct);
        QuestPDF.Settings.License = LicenseType.Community;

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && !u.IsDeleted)
            .Select(u => new { u.FirstName, u.LastName, u.Phone })
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Member not found.");

        var settings = await _db.GymSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1, ct);
        var gymName = string.IsNullOrWhiteSpace(settings?.GymName) ? "Gym Management" : settings!.GymName!.Trim();
        var logoPath = _webRoot.MapToAbsolutePath(settings?.InvoiceLogoUrl ?? settings?.GymLogoUrl);

        var report = await _cycleProgress.GetForUserAsync(userId, utcOffsetMinutes, userId, true, ct);
        var logs = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.MeasurementDate)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);
        var assessments = await _assessments.ListForMemberAsync(userId, ct);
        var photos = includePhotos
            ? await _db.UserBodyImages.AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderBy(p => p.ImageDate)
                .Take(8)
                .ToListAsync(ct)
            : [];

        var photoBytes = new List<(string Caption, byte[] Bytes)>();
        if (includePhotos)
        {
            foreach (var photo in photos)
            {
                var opened = await _photos.OpenReadAsync(photo.ImageUrl, ct);
                if (opened == null)
                    continue;
                await using var stream = opened.Value.Stream;
                using var memory = new MemoryStream();
                await stream.CopyToAsync(memory, ct);
                photoBytes.Add(($"{photo.ImageType} · {photo.ImageDate:dd MMM yyyy}", memory.ToArray()));
            }
        }

        var first = logs.FirstOrDefault();
        var last = logs.LastOrDefault();
        var memberName = $"{user.FirstName} {user.LastName}".Trim();
        var period = first == null || last == null
            ? "No recorded assessment period"
            : $"{first.MeasurementDate:dd MMM yyyy} to {last.MeasurementDate:dd MMM yyyy}";

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));
                page.Header().Column(header =>
                {
                    header.Item().Text(gymName).FontSize(16).Bold();
                    header.Item().Text("Transformation report").FontSize(12);
                    header.Item().Text("Private progress record. Not for external sharing without authorization.").FontSize(8).FontColor(Colors.Grey.Darken1);
                });
                page.Content().Column(col =>
                {
                    col.Spacing(10);
                    Section(col, "1. Member details", new[]
                    {
                        $"Member: {memberName}",
                        $"Member id: {userId}",
                        string.IsNullOrWhiteSpace(user.Phone) ? "Phone: not recorded" : $"Phone: {user.Phone}",
                    });
                    Section(col, "2. Assigned workout program", new[]
                    {
                        report.AssignedProgramName ?? "No program assigned",
                        report.ProgramDurationDays == null ? "Duration: not recorded" : $"Duration: {report.ProgramDurationDays} days",
                        report.CurrentWorkoutCycle == null ? "Current cycle: not recorded" : $"Current cycle: {report.CurrentWorkoutCycle}",
                    });
                    Section(col, "3. Assessment period", new[] { period });
                    Section(col, "4. Baseline and final body composition", CompositionLines(first, last));
                    Section(col, "5. Before-and-after measurements", MeasurementLines(first, last));
                    Section(col, "6. Measurement trends", TrendLines(logs));
                    Section(col, "7. Workout performance", PerformanceLines(report));
                    Section(col, "8. Attendance and completion", AttendanceLines(report));
                    col.Item().Text("9. Authorized progress photos").Bold();
                    if (!includePhotos)
                        col.Item().Text("Progress photographs were excluded from this report.");
                    else if (photoBytes.Count == 0)
                        col.Item().Text("No authorized progress photographs are recorded.");
                    else
                    {
                        foreach (var photo in photoBytes)
                        {
                            col.Item().Text(photo.Caption).FontSize(9);
                            try
                            {
                                col.Item().Height(140).Image(photo.Bytes).FitArea();
                            }
                            catch
                            {
                                col.Item().Text("A recorded photograph could not be rendered.");
                            }
                        }
                    }
                    Section(col, "10. Trainer observations", assessments.Count == 0
                        ? new[] { "No trainer assessment notes recorded." }
                        : assessments.Take(5).Select(FormatAssessment).ToArray());
                    Section(col, "11. Next review recommendations", assessments.FirstOrDefault()?.NextProgramRecommendations is string next
                        ? new[] { next, assessments[0].NextAssessmentDate == null ? "Next assessment date: not recorded" : $"Next assessment date: {assessments[0].NextAssessmentDate}" }
                        : new[] { "No next-review recommendation recorded." });
                });
                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Generated from recorded data only · ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void Section(ColumnDescriptor col, string title, IEnumerable<string> lines)
    {
        col.Item().Text(title).Bold();
        foreach (var line in lines)
            col.Item().Text(line);
    }

    private static string[] CompositionLines(Domain.Entities.BodyMetricsLog? first, Domain.Entities.BodyMetricsLog? last) =>
    [
        TransformationReportRules.Recorded("Baseline weight", first?.WeightKg, "kg", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final weight", last?.WeightKg, "kg", last?.MeasurementDate),
        TransformationReportRules.Recorded("Baseline body fat", first?.BodyFatPct, "%", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final body fat", last?.BodyFatPct, "%", last?.MeasurementDate),
        TransformationReportRules.Recorded("Baseline muscle mass", first?.MuscleMassKg, "kg", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final muscle mass", last?.MuscleMassKg, "kg", last?.MeasurementDate),
    ];

    private static string[] MeasurementLines(Domain.Entities.BodyMetricsLog? first, Domain.Entities.BodyMetricsLog? last) =>
    [
        TransformationReportRules.Recorded("Baseline waist", first?.WaistCm, "cm", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final waist", last?.WaistCm, "cm", last?.MeasurementDate),
        TransformationReportRules.Recorded("Baseline chest", first?.ChestCm, "cm", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final chest", last?.ChestCm, "cm", last?.MeasurementDate),
        TransformationReportRules.Recorded("Baseline hips", first?.HipsCm, "cm", first?.MeasurementDate),
        TransformationReportRules.Recorded("Final hips", last?.HipsCm, "cm", last?.MeasurementDate),
    ];

    private static string[] TrendLines(List<Domain.Entities.BodyMetricsLog> logs)
    {
        if (logs.Count < 2)
            return ["Not enough recorded measurements for a trend."];
        return logs.TakeLast(8).Select(log =>
            $"{log.MeasurementDate:dd MMM yyyy}: weight {(log.WeightKg == null ? "not recorded" : $"{log.WeightKg:0.##} kg")}, waist {(log.WaistCm == null ? "not recorded" : $"{log.WaistCm:0.##} cm")}").ToArray();
    }

    private static string[] PerformanceLines(Core.DTOs.MemberCycleProgressReportDto report)
    {
        var period = report.Periods.LastOrDefault();
        if (period == null)
            return ["No recorded workout performance."];
        return
        [
            $"{period.CompletedWorkouts} recorded completed workouts in {period.Label}.",
            $"{period.CompletedSets} recorded completed sets.",
            period.RecordedVolume == null ? "Recorded volume: not available" : $"Recorded volume: {period.RecordedVolume:0.##}",
        ];
    }

    private static string[] AttendanceLines(Core.DTOs.MemberCycleProgressReportDto report)
    {
        var period = report.Periods.LastOrDefault();
        if (period == null)
            return ["No recorded attendance window."];
        return
        [
            period.RecordedVisitDays == null ? "Recorded check-in days: not available" : $"Recorded check-in days: {period.RecordedVisitDays}",
            $"Recorded completed workouts: {report.RecordedCompletedWorkouts}",
        ];
    }

    private static string FormatAssessment(Core.DTOs.TrainerMemberAssessmentDto row)
    {
        var notes = new[]
        {
            row.ProgressObservations,
            row.TechniqueObservations,
            row.NextProgramRecommendations,
        }.Where(v => !string.IsNullOrWhiteSpace(v));
        var body = string.Join(" · ", notes);
        return $"{row.AssessmentDate} · {row.TrainerName ?? "Trainer"}: {(string.IsNullOrWhiteSpace(body) ? "No written observations" : body)}";
    }
}
