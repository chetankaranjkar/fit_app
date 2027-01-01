using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Metrics;
using Xunit;

namespace GymManagement.Core.Tests;

public class BodyMetricsEntryRulesTests
{
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Circumference_only_session_does_not_require_weight()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date,
            WaistCm = 82,
            LeftBicepsCm = 34,
            RightBicepsCm = 35,
        };

        BodyMetricsEntryRules.ValidateCreate(dto, Now);
        Assert.Null(dto.WeightKg);
        Assert.Null(dto.BicepsCm);
    }

    [Fact]
    public void Combined_historical_biceps_are_not_copied_into_left_or_right()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date,
            BicepsCm = 34,
        };

        BodyMetricsEntryRules.ValidateCreate(dto, Now);
        Assert.Equal(34, dto.BicepsCm);
        Assert.Null(dto.LeftBicepsCm);
        Assert.Null(dto.RightBicepsCm);
    }

    [Fact]
    public void Zero_or_negative_measurements_are_rejected()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date,
            WeightKg = 0,
        };

        var error = Assert.Throws<BadRequestException>(() => BodyMetricsEntryRules.ValidateCreate(dto, Now));
        Assert.Contains("greater than zero", error.Message);
    }

    [Fact]
    public void Body_fat_must_be_a_valid_percentage()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date,
            BodyFatPct = 140,
        };

        Assert.Throws<BadRequestException>(() => BodyMetricsEntryRules.ValidateCreate(dto, Now));
    }

    [Fact]
    public void Future_measurement_dates_are_rejected()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date.AddDays(3),
            WeightKg = 70,
        };

        Assert.Throws<BadRequestException>(() => BodyMetricsEntryRules.ValidateCreate(dto, Now));
    }

    [Fact]
    public void Omitted_update_fields_stay_unchanged_and_clear_fields_remove_them()
    {
        var current = new BodyMetricsLogDto
        {
            Id = 9,
            UserId = 4,
            MeasurementDate = Now.Date,
            WeightKg = 70,
            WaistCm = 80,
            LeftCalfCm = 36,
        };

        BodyMetricsEntryRules.ValidateUpdate(current, new UpdateBodyMetricsLogDto { WaistCm = 79 }, Now);

        var cleared = new UpdateBodyMetricsLogDto { ClearFields = ["LeftCalfCm"] };
        BodyMetricsEntryRules.ValidateUpdate(current, cleared, Now);

        var empty = new UpdateBodyMetricsLogDto { ClearFields = ["WeightKg", "WaistCm", "LeftCalfCm"] };
        Assert.Throws<BadRequestException>(() => BodyMetricsEntryRules.ValidateUpdate(current, empty, Now));
    }

    [Fact]
    public void Duplicate_fingerprint_is_stable_for_the_same_recorded_values()
    {
        var values = new BodyMetricsEntryRules.MeasurementValues { WeightKg = 72.5m, WaistCm = 81 };
        var first = BodyMetricsEntryRules.Fingerprint(4, Now, "Manual", values);
        var second = BodyMetricsEntryRules.Fingerprint(4, Now.Date.AddHours(8), "Manual", values);
        Assert.Equal(first, second);
    }

    [Fact]
    public void Weight_change_stays_neutral_without_a_matching_goal()
    {
        var text = BodyMetricsEntryRules.DescribeWeightChange(null, 80, 78);
        Assert.Contains("changed by -2 kg", text);
        Assert.Contains("No goal interpretation", text);
        Assert.DoesNotContain("Great", text);
        Assert.DoesNotContain("positive", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Weight_loss_goal_is_described_without_calling_the_change_automatically_good()
    {
        var toward = BodyMetricsEntryRules.DescribeWeightChange("Weight loss", 80, 78);
        var away = BodyMetricsEntryRules.DescribeWeightChange("Weight loss", 80, 82);
        Assert.Contains("toward the assigned weight-loss goal", toward);
        Assert.Contains("away from the assigned weight-loss goal", away);
        Assert.DoesNotContain("Great momentum", toward);
    }

    [Fact]
    public void Skeletal_muscle_mass_is_distinct_from_muscle_mass()
    {
        var dto = new CreateBodyMetricsLogDto
        {
            UserId = 4,
            MeasurementDate = Now.Date,
            MuscleMassKg = 30,
            SkeletalMuscleMassKg = 28,
        };
        BodyMetricsEntryRules.ValidateCreate(dto, Now);
        Assert.Equal(30, dto.MuscleMassKg);
        Assert.Equal(28, dto.SkeletalMuscleMassKg);
    }
}
