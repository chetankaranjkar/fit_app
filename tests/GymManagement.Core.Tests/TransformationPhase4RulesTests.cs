using GymManagement.Core.Assessments;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class TransformationPhase4RulesTests
{
    [Fact]
    public void Overdue_next_assessment_is_separate_from_upcoming()
    {
        var today = new DateTime(2027, 1, 10);
        Assert.Equal("Overdue", TrainerAssessmentRules.Classify(today, new DateTime(2027, 1, 9), null, null, true));
        Assert.Equal("Upcoming", TrainerAssessmentRules.Classify(today, new DateTime(2027, 1, 15), null, null, true));
        Assert.Equal("RequiresAssessment", TrainerAssessmentRules.Classify(today, null, null, null, false));
    }

    [Fact]
    public void Diagnosis_language_is_rejected()
    {
        Assert.NotNull(TrainerAssessmentRules.ValidateNotes("This is a medical diagnosis."));
        Assert.Null(TrainerAssessmentRules.ValidateNotes("Form stayed consistent on the squat."));
    }

    [Fact]
    public void Self_report_requires_a_value_and_stays_on_a_five_point_scale()
    {
        Assert.NotNull(MemberSelfReportRules.Validate(null, null, null, null, null, " "));
        Assert.NotNull(MemberSelfReportRules.Validate(6, null, null, null, null, null));
        Assert.Null(MemberSelfReportRules.Validate(3, null, null, null, null, null));
        Assert.Equal("Self-reported", MemberSelfReportRules.SourceLabel);
    }

    [Fact]
    public void Reminder_dedup_and_messages_exclude_measurements_and_photos()
    {
        var key = TransformationReminderRules.DedupKey("UpcomingCheckpoint", 6, "checkpoint:2", new DateTime(2027, 1, 10));
        Assert.Equal(key, TransformationReminderRules.DedupKey("UpcomingCheckpoint", 6, "checkpoint:2", new DateTime(2027, 1, 10)));
        var message = TransformationReminderRules.SafeMessage("UpcomingCheckpoint", "Local Verify", "Restart", new DateTime(2027, 1, 29));
        Assert.False(TransformationReminderRules.ContainsSensitiveContent(message));
        Assert.True(TransformationReminderRules.ContainsSensitiveContent("Weight is 75 kg"));
        Assert.True(TransformationReminderRules.ContainsSensitiveContent("/api/media/progress-photos/1"));
    }

    [Fact]
    public void Photo_inclusion_is_explicit_and_missing_values_stay_missing()
    {
        Assert.False(TransformationReportRules.IncludePhotos(false));
        Assert.True(TransformationReportRules.IncludePhotos(true));
        Assert.Contains("not recorded", TransformationReportRules.Recorded("Weight", null, "kg", null));
        Assert.Contains("75", TransformationReportRules.Recorded("Weight", 75, "kg", new DateTime(2026, 12, 20)));
    }

    [Fact]
    public void Analytics_rate_stays_blank_when_nothing_is_scheduled()
    {
        Assert.Null(TransformationAnalyticsRules.Rate(0, 0));
        Assert.Equal(50m, TransformationAnalyticsRules.Rate(1, 2));
    }

    [Fact]
    public void Member_timezone_uses_the_saved_offset()
    {
        Assert.Equal(330, TransformationReminderRules.ResolveOffset(null));
        Assert.Equal(-300, TransformationReminderRules.ResolveOffset(-300));
        Assert.Equal(new DateTime(2027, 1, 2), TransformationReminderRules.LocalDate(new DateTime(2027, 1, 1, 20, 0, 0, DateTimeKind.Utc), 330));
    }
}
