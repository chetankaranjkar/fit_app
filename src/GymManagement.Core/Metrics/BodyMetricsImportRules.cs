using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;

namespace GymManagement.Core.Metrics;

public static class BodyMetricsImportRules
{
    public static readonly string[] MeasurementTypes =
    [
        "Weight",
        "BodyFat",
        "FatFreeMass",
        "MuscleMass",
        "SkeletalMuscleMass",
        "VisceralFat",
        "Composition",
    ];

    public static readonly string[] CompositionKinds =
    [
        "bodyFat",
        "muscleMass",
        "fatFreeMass",
        "visceralFat",
    ];

    public static string? NormalizeSourceRecordId(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length <= 80 ? trimmed : trimmed[..80];
    }

    public static string? NormalizeOriginalUnit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length <= 20 ? trimmed : trimmed[..20];
    }

    public static string? NormalizeMeasurementType(string? value, CreateBodyMetricsLogDto dto)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var match = MeasurementTypes.FirstOrDefault(t =>
                string.Equals(t, value.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null)
                throw new BadRequestException("Measurement type is not recognized.");
            return match;
        }

        var kinds = 0;
        if (dto.WeightKg is > 0) kinds++;
        if (dto.BodyFatPct is > 0) kinds++;
        if (dto.FatFreeMassKg is > 0) kinds++;
        if (dto.MuscleMassKg is > 0 || dto.SkeletalMuscleMassKg is > 0) kinds++;
        if (dto.VisceralFatValue is > 0) kinds++;
        if (kinds > 1) return "Composition";
        if (dto.WeightKg is > 0) return "Weight";
        if (dto.BodyFatPct is > 0) return "BodyFat";
        if (dto.FatFreeMassKg is > 0) return "FatFreeMass";
        if (dto.SkeletalMuscleMassKg is > 0) return "SkeletalMuscleMass";
        if (dto.MuscleMassKg is > 0) return "MuscleMass";
        if (dto.VisceralFatValue is > 0) return "VisceralFat";
        return null;
    }

    public static bool IsImportedSource(string? source)
    {
        var normalized = string.IsNullOrWhiteSpace(source) ? "Manual" : source.Trim();
        return normalized is "HealthConnect" or "SmartScale" or "BodyCompositionAnalyzer";
    }

    public static bool WouldOverwriteManual(string? existingSource, string? incomingSource)
    {
        var existing = string.IsNullOrWhiteSpace(existingSource) ? "Manual" : existingSource.Trim();
        return existing is "Manual" or "TrainerAssessment" && IsImportedSource(incomingSource);
    }

    public static string SourceKind(string? source)
    {
        var normalized = string.IsNullOrWhiteSpace(source) ? "Manual" : source.Trim();
        return normalized switch
        {
            "BodyCompositionAnalyzer" => "professional-estimate",
            "SmartScale" or "HealthConnect" => "consumer-estimate",
            "TrainerAssessment" => "trainer-assessment",
            _ => "manual-tape",
        };
    }

    public static bool CompositionComparable(string? earlierSource, string? laterSource, string metricKind)
    {
        if (!CompositionKinds.Contains(metricKind, StringComparer.OrdinalIgnoreCase))
            return true;
        return SourceKind(earlierSource) == SourceKind(laterSource);
    }

    public static string ClientRequestIdFor(string source, string sourceRecordId)
    {
        var raw = $"{source}:{sourceRecordId}";
        return raw.Length <= 64 ? raw : raw[..64];
    }
}
