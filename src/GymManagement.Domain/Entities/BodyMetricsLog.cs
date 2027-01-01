namespace GymManagement.Domain.Entities
{
    /// <summary>
    /// History of body measurements per user. Latest snapshot is in UserDetails.
    /// Combined limb fields stay for historical rows. Left/right values are stored only when recorded.
    /// </summary>
    public class BodyMetricsLog : BaseEntity
    {
        public int UserId { get; set; }
        public DateTime MeasurementDate { get; set; }

        public decimal? WeightKg { get; set; }
        public decimal? BodyFatPct { get; set; }
        /// <summary>General muscle-mass reading when the source does not label skeletal muscle.</summary>
        public decimal? MuscleMassKg { get; set; }
        /// <summary>Skeletal muscle mass when the source distinguishes it from other muscle mass.</summary>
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
        public string? ClientRequestId { get; set; }
        /// <summary>Original provider record id. Used to keep imports idempotent.</summary>
        public string? SourceRecordId { get; set; }
        /// <summary>Unit as recorded by the source before normalization.</summary>
        public string? OriginalUnit { get; set; }
        /// <summary>Weight, body fat, lean mass, or another recorded measurement kind.</summary>
        public string? MeasurementType { get; set; }
        public DateTime? ImportedAt { get; set; }

        public User User { get; set; } = null!;
    }
}
