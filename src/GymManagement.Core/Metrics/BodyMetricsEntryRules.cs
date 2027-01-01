using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;

namespace GymManagement.Core.Metrics;

public static class BodyMetricsEntryRules
{
    public static readonly string[] Sources =
    [
        "Manual",
        "TrainerAssessment",
        "BodyCompositionAnalyzer",
        "SmartScale",
        "HealthConnect",
    ];

    public static readonly string[] VisceralUnits = ["Level", "Percent"];

    public static void ValidateCreate(CreateBodyMetricsLogDto dto, DateTime utcNow)
    {
        if (dto.UserId <= 0)
            throw new BadRequestException("A member is required.");
        ValidateDate(dto.MeasurementDate, utcNow);
        ValidateValues(ToValues(dto));
        if (!HasAnyMeasurement(ToValues(dto)))
            throw new BadRequestException("Enter at least one measurement. Weight is optional when another value is recorded.");
    }

    public static void ValidateUpdate(BodyMetricsLogDto current, UpdateBodyMetricsLogDto dto, DateTime utcNow)
    {
        if (dto.MeasurementDate.HasValue)
            ValidateDate(dto.MeasurementDate.Value, utcNow);

        var next = Merge(current, dto);
        ValidateValues(next);
        if (!HasAnyMeasurement(next))
            throw new BadRequestException("A measurement session must keep at least one recorded value.");
    }

    public static void ValidateDate(DateTime measurementDate, DateTime utcNow)
    {
        var date = measurementDate.Date;
        if (date > utcNow.Date.AddDays(1))
            throw new BadRequestException("Measurement date cannot be in the future.");
        if (date < new DateTime(1950, 1, 1))
            throw new BadRequestException("Measurement date is too far in the past.");
    }

    public static string NormalizeSource(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
            return "Manual";
        var match = Sources.FirstOrDefault(s => string.Equals(s, source.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match == null)
            throw new BadRequestException("Measurement source is not recognized.");
        return match;
    }

    public static string? NormalizeVisceralUnit(decimal? value, string? unit)
    {
        if (value == null && string.IsNullOrWhiteSpace(unit))
            return null;
        if (value == null)
            throw new BadRequestException("Visceral fat unit needs a visceral fat value.");
        var normalized = string.IsNullOrWhiteSpace(unit) ? "Level" : unit.Trim();
        var match = VisceralUnits.FirstOrDefault(u => string.Equals(u, normalized, StringComparison.OrdinalIgnoreCase));
        if (match == null)
            throw new BadRequestException("Visceral fat unit must be Level or Percent.");
        return match;
    }

    public static string Fingerprint(int userId, DateTime measurementDate, string source, MeasurementValues values)
    {
        var raw = string.Join("|",
            userId,
            measurementDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            source,
            Fmt(values.WeightKg), Fmt(values.BodyFatPct), Fmt(values.MuscleMassKg), Fmt(values.SkeletalMuscleMassKg),
            Fmt(values.FatFreeMassKg), Fmt(values.VisceralFatValue), values.VisceralFatUnit ?? "",
            Fmt(values.HeightCm), Fmt(values.NeckCm), Fmt(values.ShouldersCm), Fmt(values.ChestCm),
            Fmt(values.WaistCm), Fmt(values.HipsCm),
            Fmt(values.BicepsCm), Fmt(values.LeftBicepsCm), Fmt(values.RightBicepsCm),
            Fmt(values.ForearmsCm), Fmt(values.LeftForearmCm), Fmt(values.RightForearmCm),
            Fmt(values.ThighsCm), Fmt(values.LeftThighCm), Fmt(values.RightThighCm),
            Fmt(values.CalvesCm), Fmt(values.LeftCalfCm), Fmt(values.RightCalfCm),
            values.Notes ?? "", values.MeasurementNotes ?? "", values.DeviceName ?? "");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }

    public static string DescribeWeightChange(string? goalType, decimal? earlierKg, decimal? laterKg)
    {
        if (earlierKg is not > 0 || laterKg is not > 0)
            return "Not enough logged weight to compare.";
        var delta = laterKg.Value - earlierKg.Value;
        var change = delta == 0
            ? "Weight is unchanged between these recorded weigh-ins."
            : $"Weight changed by {delta.ToString("+0.##;-0.##", CultureInfo.InvariantCulture)} kg.";
        var goal = goalType?.Trim() ?? "";
        if (goal.Contains("loss", StringComparison.OrdinalIgnoreCase) || goal.Contains("fat", StringComparison.OrdinalIgnoreCase))
        {
            if (delta < 0) return change + " This moves toward the assigned weight-loss goal.";
            if (delta > 0) return change + " This moves away from the assigned weight-loss goal.";
            return change;
        }
        if (goal.Contains("gain", StringComparison.OrdinalIgnoreCase) || goal.Contains("muscle", StringComparison.OrdinalIgnoreCase))
        {
            if (delta > 0) return change + " This moves toward the assigned weight-gain goal.";
            if (delta < 0) return change + " This moves away from the assigned weight-gain goal.";
            return change;
        }
        return change + " No goal interpretation is applied.";
    }

    public static MeasurementValues ToValues(CreateBodyMetricsLogDto dto) => new()
    {
        WeightKg = dto.WeightKg,
        BodyFatPct = dto.BodyFatPct,
        MuscleMassKg = dto.MuscleMassKg,
        SkeletalMuscleMassKg = dto.SkeletalMuscleMassKg,
        FatFreeMassKg = dto.FatFreeMassKg,
        VisceralFatValue = dto.VisceralFatValue,
        VisceralFatUnit = dto.VisceralFatUnit,
        HeightCm = dto.HeightCm,
        NeckCm = dto.NeckCm,
        ShouldersCm = dto.ShouldersCm,
        ChestCm = dto.ChestCm,
        WaistCm = dto.WaistCm,
        HipsCm = dto.HipsCm,
        BicepsCm = dto.BicepsCm,
        LeftBicepsCm = dto.LeftBicepsCm,
        RightBicepsCm = dto.RightBicepsCm,
        ForearmsCm = dto.ForearmsCm,
        LeftForearmCm = dto.LeftForearmCm,
        RightForearmCm = dto.RightForearmCm,
        ThighsCm = dto.ThighsCm,
        LeftThighCm = dto.LeftThighCm,
        RightThighCm = dto.RightThighCm,
        CalvesCm = dto.CalvesCm,
        LeftCalfCm = dto.LeftCalfCm,
        RightCalfCm = dto.RightCalfCm,
        Notes = dto.Notes,
        MeasurementNotes = dto.MeasurementNotes,
        DeviceName = dto.DeviceName,
    };

    private static MeasurementValues Merge(BodyMetricsLogDto current, UpdateBodyMetricsLogDto dto)
    {
        var clear = new HashSet<string>(dto.ClearFields ?? [], StringComparer.OrdinalIgnoreCase);
        decimal? Pick(string name, decimal? incoming, decimal? existing) =>
            clear.Contains(name) ? null : incoming ?? existing;
        string? PickText(string name, string? incoming, string? existing) =>
            clear.Contains(name) ? null : incoming ?? existing;

        return new MeasurementValues
        {
            WeightKg = Pick("WeightKg", dto.WeightKg, current.WeightKg),
            BodyFatPct = Pick("BodyFatPct", dto.BodyFatPct, current.BodyFatPct),
            MuscleMassKg = Pick("MuscleMassKg", dto.MuscleMassKg, current.MuscleMassKg),
            SkeletalMuscleMassKg = Pick("SkeletalMuscleMassKg", dto.SkeletalMuscleMassKg, current.SkeletalMuscleMassKg),
            FatFreeMassKg = Pick("FatFreeMassKg", dto.FatFreeMassKg, current.FatFreeMassKg),
            VisceralFatValue = Pick("VisceralFatValue", dto.VisceralFatValue, current.VisceralFatValue),
            VisceralFatUnit = PickText("VisceralFatUnit", dto.VisceralFatUnit, current.VisceralFatUnit),
            HeightCm = Pick("HeightCm", dto.HeightCm, current.HeightCm),
            NeckCm = Pick("NeckCm", dto.NeckCm, current.NeckCm),
            ShouldersCm = Pick("ShouldersCm", dto.ShouldersCm, current.ShouldersCm),
            ChestCm = Pick("ChestCm", dto.ChestCm, current.ChestCm),
            WaistCm = Pick("WaistCm", dto.WaistCm, current.WaistCm),
            HipsCm = Pick("HipsCm", dto.HipsCm, current.HipsCm),
            BicepsCm = Pick("BicepsCm", dto.BicepsCm, current.BicepsCm),
            LeftBicepsCm = Pick("LeftBicepsCm", dto.LeftBicepsCm, current.LeftBicepsCm),
            RightBicepsCm = Pick("RightBicepsCm", dto.RightBicepsCm, current.RightBicepsCm),
            ForearmsCm = Pick("ForearmsCm", dto.ForearmsCm, current.ForearmsCm),
            LeftForearmCm = Pick("LeftForearmCm", dto.LeftForearmCm, current.LeftForearmCm),
            RightForearmCm = Pick("RightForearmCm", dto.RightForearmCm, current.RightForearmCm),
            ThighsCm = Pick("ThighsCm", dto.ThighsCm, current.ThighsCm),
            LeftThighCm = Pick("LeftThighCm", dto.LeftThighCm, current.LeftThighCm),
            RightThighCm = Pick("RightThighCm", dto.RightThighCm, current.RightThighCm),
            CalvesCm = Pick("CalvesCm", dto.CalvesCm, current.CalvesCm),
            LeftCalfCm = Pick("LeftCalfCm", dto.LeftCalfCm, current.LeftCalfCm),
            RightCalfCm = Pick("RightCalfCm", dto.RightCalfCm, current.RightCalfCm),
            Notes = PickText("Notes", dto.Notes, current.Notes),
            MeasurementNotes = PickText("MeasurementNotes", dto.MeasurementNotes, current.MeasurementNotes),
            DeviceName = PickText("DeviceName", dto.DeviceName, current.DeviceName),
        };
    }

    private static void ValidateValues(MeasurementValues values)
    {
        RequirePositive("Weight", values.WeightKg);
        RequirePositive("Muscle mass", values.MuscleMassKg);
        RequirePositive("Skeletal muscle mass", values.SkeletalMuscleMassKg);
        RequirePositive("Fat-free mass", values.FatFreeMassKg);
        RequirePositive("Height", values.HeightCm);
        RequirePositive("Neck", values.NeckCm);
        RequirePositive("Shoulders", values.ShouldersCm);
        RequirePositive("Chest", values.ChestCm);
        RequirePositive("Waist", values.WaistCm);
        RequirePositive("Hips", values.HipsCm);
        RequirePositive("Biceps", values.BicepsCm);
        RequirePositive("Left biceps", values.LeftBicepsCm);
        RequirePositive("Right biceps", values.RightBicepsCm);
        RequirePositive("Forearms", values.ForearmsCm);
        RequirePositive("Left forearm", values.LeftForearmCm);
        RequirePositive("Right forearm", values.RightForearmCm);
        RequirePositive("Thighs", values.ThighsCm);
        RequirePositive("Left thigh", values.LeftThighCm);
        RequirePositive("Right thigh", values.RightThighCm);
        RequirePositive("Calves", values.CalvesCm);
        RequirePositive("Left calf", values.LeftCalfCm);
        RequirePositive("Right calf", values.RightCalfCm);

        if (values.BodyFatPct is decimal fat && (fat <= 0 || fat > 100))
            throw new BadRequestException("Body fat must be greater than 0 and at most 100%.");

        var unit = NormalizeVisceralUnit(values.VisceralFatValue, values.VisceralFatUnit);
        if (values.VisceralFatValue is decimal visceral)
        {
            if (visceral <= 0)
                throw new BadRequestException("Visceral fat must be greater than zero.");
            if (unit == "Percent" && visceral > 100)
                throw new BadRequestException("Visceral fat percent must be at most 100.");
        }
    }

    private static bool HasAnyMeasurement(MeasurementValues values) =>
        values.WeightKg is > 0
        || values.BodyFatPct is > 0
        || values.MuscleMassKg is > 0
        || values.SkeletalMuscleMassKg is > 0
        || values.FatFreeMassKg is > 0
        || values.VisceralFatValue is > 0
        || values.HeightCm is > 0
        || values.NeckCm is > 0
        || values.ShouldersCm is > 0
        || values.ChestCm is > 0
        || values.WaistCm is > 0
        || values.HipsCm is > 0
        || values.BicepsCm is > 0
        || values.LeftBicepsCm is > 0
        || values.RightBicepsCm is > 0
        || values.ForearmsCm is > 0
        || values.LeftForearmCm is > 0
        || values.RightForearmCm is > 0
        || values.ThighsCm is > 0
        || values.LeftThighCm is > 0
        || values.RightThighCm is > 0
        || values.CalvesCm is > 0
        || values.LeftCalfCm is > 0
        || values.RightCalfCm is > 0;

    private static void RequirePositive(string label, decimal? value)
    {
        if (value is decimal number && number <= 0)
            throw new BadRequestException($"{label} must be greater than zero.");
    }

    private static string Fmt(decimal? value) =>
        value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";

    public sealed class MeasurementValues
    {
        public decimal? WeightKg { get; init; }
        public decimal? BodyFatPct { get; init; }
        public decimal? MuscleMassKg { get; init; }
        public decimal? SkeletalMuscleMassKg { get; init; }
        public decimal? FatFreeMassKg { get; init; }
        public decimal? VisceralFatValue { get; init; }
        public string? VisceralFatUnit { get; init; }
        public decimal? HeightCm { get; init; }
        public decimal? NeckCm { get; init; }
        public decimal? ShouldersCm { get; init; }
        public decimal? ChestCm { get; init; }
        public decimal? WaistCm { get; init; }
        public decimal? HipsCm { get; init; }
        public decimal? BicepsCm { get; init; }
        public decimal? LeftBicepsCm { get; init; }
        public decimal? RightBicepsCm { get; init; }
        public decimal? ForearmsCm { get; init; }
        public decimal? LeftForearmCm { get; init; }
        public decimal? RightForearmCm { get; init; }
        public decimal? ThighsCm { get; init; }
        public decimal? LeftThighCm { get; init; }
        public decimal? RightThighCm { get; init; }
        public decimal? CalvesCm { get; init; }
        public decimal? LeftCalfCm { get; init; }
        public decimal? RightCalfCm { get; init; }
        public string? Notes { get; init; }
        public string? MeasurementNotes { get; init; }
        public string? DeviceName { get; init; }
    }
}
