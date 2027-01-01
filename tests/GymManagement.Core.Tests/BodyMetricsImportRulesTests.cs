using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Metrics;
using Xunit;

namespace GymManagement.Core.Tests;

public class BodyMetricsImportRulesTests
{
    [Fact]
    public void Source_record_id_is_trimmed_and_capped()
    {
        Assert.Null(BodyMetricsImportRules.NormalizeSourceRecordId("  "));
        Assert.Equal("hc-1", BodyMetricsImportRules.NormalizeSourceRecordId(" hc-1 "));
        Assert.Equal(80, BodyMetricsImportRules.NormalizeSourceRecordId(new string('a', 90))!.Length);
    }

    [Fact]
    public void Imported_source_does_not_overwrite_a_manual_row()
    {
        Assert.True(BodyMetricsImportRules.WouldOverwriteManual("Manual", "HealthConnect"));
        Assert.True(BodyMetricsImportRules.WouldOverwriteManual(null, "SmartScale"));
        Assert.False(BodyMetricsImportRules.WouldOverwriteManual("HealthConnect", "HealthConnect"));
        Assert.False(BodyMetricsImportRules.WouldOverwriteManual("Manual", "Manual"));
    }

    [Fact]
    public void Body_fat_from_different_source_kinds_is_not_comparable()
    {
        Assert.False(BodyMetricsImportRules.CompositionComparable("Manual", "SmartScale", "bodyFat"));
        Assert.False(BodyMetricsImportRules.CompositionComparable("HealthConnect", "BodyCompositionAnalyzer", "muscleMass"));
        Assert.True(BodyMetricsImportRules.CompositionComparable("SmartScale", "HealthConnect", "bodyFat"));
        Assert.True(BodyMetricsImportRules.CompositionComparable("Manual", "SmartScale", "weight"));
    }

    [Fact]
    public void Measurement_type_is_inferred_from_recorded_values()
    {
        var dto = new CreateBodyMetricsLogDto { UserId = 1, WeightKg = 70, BodyFatPct = 18 };
        Assert.Equal("Composition", BodyMetricsImportRules.NormalizeMeasurementType(null, dto));
        Assert.Equal("Weight", BodyMetricsImportRules.NormalizeMeasurementType(null, new CreateBodyMetricsLogDto { WeightKg = 70 }));
        Assert.Throws<BadRequestException>(() =>
            BodyMetricsImportRules.NormalizeMeasurementType("Diagnosis", dto));
    }

    [Fact]
    public void Client_request_id_stays_within_the_column_limit()
    {
        var id = BodyMetricsImportRules.ClientRequestIdFor("HealthConnect", new string('x', 80));
        Assert.Equal(64, id.Length);
    }
}
