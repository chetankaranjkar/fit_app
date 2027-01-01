namespace GymManagement.Core.DTOs
{
    public class BodyMetricsLogDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime MeasurementDate { get; set; }
        public DateTime CreatedDate { get; set; }

        public decimal? WeightKg { get; set; }
        public decimal? BodyFatPct { get; set; }
        public decimal? MuscleMassKg { get; set; }
        public decimal? SkeletalMuscleMassKg { get; set; }
        public decimal? FatFreeMassKg { get; set; }
        public decimal? VisceralFatValue { get; set; }
        public string? VisceralFatUnit { get; set; }

        public decimal? ChestCm { get; set; }
        public decimal? WaistCm { get; set; }
        public decimal? HipsCm { get; set; }
        public decimal? BicepsCm { get; set; }
        public decimal? LeftBicepsCm { get; set; }
        public decimal? RightBicepsCm { get; set; }
        public decimal? ThighsCm { get; set; }
        public decimal? LeftThighCm { get; set; }
        public decimal? RightThighCm { get; set; }
        public decimal? NeckCm { get; set; }
        public decimal? ShouldersCm { get; set; }
        public decimal? ForearmsCm { get; set; }
        public decimal? LeftForearmCm { get; set; }
        public decimal? RightForearmCm { get; set; }
        public decimal? CalvesCm { get; set; }
        public decimal? LeftCalfCm { get; set; }
        public decimal? RightCalfCm { get; set; }

        public decimal? HeightCm { get; set; }
        public string? Notes { get; set; }
        public string? MeasurementNotes { get; set; }
        public string? ProgressPictureUrl { get; set; }
        public string? MeasurementSource { get; set; }
        public string? DeviceName { get; set; }
        public int? RecordedByUserId { get; set; }
        public string? SourceRecordId { get; set; }
        public string? OriginalUnit { get; set; }
        public string? MeasurementType { get; set; }
        public DateTime? ImportedAt { get; set; }
    }

    public class CreateBodyMetricsLogDto
    {
        public int UserId { get; set; }
        public DateTime MeasurementDate { get; set; } = DateTime.UtcNow;
        public decimal? WeightKg { get; set; }
        public decimal? BodyFatPct { get; set; }
        public decimal? MuscleMassKg { get; set; }
        public decimal? SkeletalMuscleMassKg { get; set; }
        public decimal? FatFreeMassKg { get; set; }
        public decimal? VisceralFatValue { get; set; }
        public string? VisceralFatUnit { get; set; }
        public decimal? ChestCm { get; set; }
        public decimal? WaistCm { get; set; }
        public decimal? HipsCm { get; set; }
        public decimal? BicepsCm { get; set; }
        public decimal? LeftBicepsCm { get; set; }
        public decimal? RightBicepsCm { get; set; }
        public decimal? ThighsCm { get; set; }
        public decimal? LeftThighCm { get; set; }
        public decimal? RightThighCm { get; set; }
        public decimal? NeckCm { get; set; }
        public decimal? ShouldersCm { get; set; }
        public decimal? ForearmsCm { get; set; }
        public decimal? LeftForearmCm { get; set; }
        public decimal? RightForearmCm { get; set; }
        public decimal? CalvesCm { get; set; }
        public decimal? LeftCalfCm { get; set; }
        public decimal? RightCalfCm { get; set; }
        public decimal? HeightCm { get; set; }
        public string? Notes { get; set; }
        public string? MeasurementNotes { get; set; }
        public string? ProgressPictureUrl { get; set; }
        public string? MeasurementSource { get; set; }
        public string? DeviceName { get; set; }
        public string? ClientRequestId { get; set; }
        public string? SourceRecordId { get; set; }
        public string? OriginalUnit { get; set; }
        public string? MeasurementType { get; set; }
    }

    public class UpdateBodyMetricsLogDto
    {
        public DateTime? MeasurementDate { get; set; }
        public decimal? WeightKg { get; set; }
        public decimal? BodyFatPct { get; set; }
        public decimal? MuscleMassKg { get; set; }
        public decimal? SkeletalMuscleMassKg { get; set; }
        public decimal? FatFreeMassKg { get; set; }
        public decimal? VisceralFatValue { get; set; }
        public string? VisceralFatUnit { get; set; }
        public decimal? ChestCm { get; set; }
        public decimal? WaistCm { get; set; }
        public decimal? HipsCm { get; set; }
        public decimal? BicepsCm { get; set; }
        public decimal? LeftBicepsCm { get; set; }
        public decimal? RightBicepsCm { get; set; }
        public decimal? ThighsCm { get; set; }
        public decimal? LeftThighCm { get; set; }
        public decimal? RightThighCm { get; set; }
        public decimal? NeckCm { get; set; }
        public decimal? ShouldersCm { get; set; }
        public decimal? ForearmsCm { get; set; }
        public decimal? LeftForearmCm { get; set; }
        public decimal? RightForearmCm { get; set; }
        public decimal? CalvesCm { get; set; }
        public decimal? LeftCalfCm { get; set; }
        public decimal? RightCalfCm { get; set; }
        public decimal? HeightCm { get; set; }
        public string? Notes { get; set; }
        public string? MeasurementNotes { get; set; }
        public string? ProgressPictureUrl { get; set; }
        public string? MeasurementSource { get; set; }
        public string? DeviceName { get; set; }
        /// <summary>Field names to set back to null. Omitted fields stay unchanged.</summary>
        public List<string>? ClearFields { get; set; }
    }

    public class BodyMetricsLogPageDto
    {
        public IReadOnlyList<BodyMetricsLogDto> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }
}
