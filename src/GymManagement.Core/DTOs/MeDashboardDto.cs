using System;
using System.Collections.Generic;

namespace GymManagement.Core.DTOs
{
    /// <summary>Aggregate dashboard payload for the logged-in member's mobile app.</summary>
    public class MeDashboardDto
    {
        public MeProfileDto Profile { get; set; } = new();
        public MeMembershipDto? Membership { get; set; }
        public MeAttendanceSummaryDto Attendance { get; set; } = new();
        public MeBodyMetricSummaryDto? LatestBodyMetric { get; set; }
        public IReadOnlyList<MeUpcomingScheduleDto> UpcomingSchedule { get; set; } = Array.Empty<MeUpcomingScheduleDto>();
        public IReadOnlyList<MeNotificationDto> RecentNotifications { get; set; } = Array.Empty<MeNotificationDto>();
    }

    public class MeProfileDto
    {
        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string? PreferredGymTime { get; set; }
        public int? HomeBranchId { get; set; }
        public string? HomeBranchName { get; set; }
        /// <summary>Assigned goal weight from UserDetails (not a recorded weigh-in).</summary>
        public decimal? TargetWeightKg { get; set; }
        /// <summary>Assigned goal type from UserDetails (e.g. Weight Loss).</summary>
        public string? AssignedGoalType { get; set; }
        /// <summary>Assigned height from UserDetails, used only for BMI estimates.</summary>
        public decimal? HeightCm { get; set; }
    }

    /// <summary>Member opt-in for outbound email and SMS/WhatsApp.</summary>
    public sealed class MeNotificationPreferencesDto
    {
        public bool ReceiveEmailNotifications { get; set; }
        public bool ReceiveSmsNotifications { get; set; }
    }

    public sealed class MeUpdateNotificationPreferencesDto
    {
        public bool ReceiveEmailNotifications { get; set; }
        public bool ReceiveSmsNotifications { get; set; }
    }

    /// <summary>
    /// Member-facing gym contact and legal links. Null fields were not stored in config.
    /// </summary>
    public sealed class MeSupportDto
    {
        public string? GymName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? WhatsApp { get; set; }
        public string? HelpCenterUrl { get; set; }
        public string? PrivacyPolicyUrl { get; set; }
    }

    public class MeMembershipDto
    {
        public int Id { get; set; }
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DaysRemaining { get; set; }
        public bool IsExpiringSoon { get; set; }
        public decimal? Price { get; set; }
        public int? DurationDays { get; set; }
    }

    public class MeAttendanceSummaryDto
    {
        public int TotalThisMonth { get; set; }
        public int TotalThisWeek { get; set; }
        public int CurrentStreakDays { get; set; }
        public DateTime? LastVisitUtc { get; set; }
        public IReadOnlyList<MeAttendanceDayDto> Last30Days { get; set; } = Array.Empty<MeAttendanceDayDto>();
    }

    public class MeAttendanceDayDto
    {
        public DateTime Date { get; set; }
        public bool Visited { get; set; }
    }

    public class MeBodyMetricSummaryDto
    {
        public DateTime LoggedAt { get; set; }
        public decimal? Weight { get; set; }
        public decimal? Height { get; set; }
        public decimal? BodyFatPercent { get; set; }
        public decimal? MuscleMass { get; set; }
        public decimal? Bmi { get; set; }
    }

    public class MeUpcomingScheduleDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? DayOfWeek { get; set; }
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public string? TrainerName { get; set; }
    }

    public class MeNotificationDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        public string? Type { get; set; }
    }

    public class MeWorkoutPlanSummaryDto
    {
        public int Id { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public string WorkoutType { get; set; } = string.Empty;
        public string? DifficultyLevel { get; set; }
        public int? DurationMinutes { get; set; }
        public string? Description { get; set; }
        public int ExerciseCount { get; set; }
        public int WarmupCount { get; set; }
        public int StretchCount { get; set; }
        public int? EstimatedDurationSeconds { get; set; }
        public string? WorkoutCategoryName { get; set; }
        public string? Goal { get; set; }
        public int? DurationDays { get; set; }
        public int? WorkoutsPerWeek { get; set; }
    }

    public class MeBodyMetricLogDto
    {
        public int Id { get; set; }
        public DateTime LoggedAt { get; set; }
        public decimal? Weight { get; set; }
        public decimal? Height { get; set; }
        public decimal? BodyFatPercent { get; set; }
        public decimal? MuscleMass { get; set; }
        public decimal? Bmi { get; set; }
        public string? Notes { get; set; }
        public decimal? SkeletalMuscleMassKg { get; set; }
        public decimal? FatFreeMassKg { get; set; }
        public decimal? VisceralFatValue { get; set; }
        public string? VisceralFatUnit { get; set; }
        public decimal? NeckCm { get; set; }
        public decimal? ShouldersCm { get; set; }
        public decimal? ChestCm { get; set; }
        public decimal? WaistCm { get; set; }
        public decimal? HipsCm { get; set; }
        public decimal? BicepsCm { get; set; }
        public decimal? LeftBicepsCm { get; set; }
        public decimal? RightBicepsCm { get; set; }
        public decimal? ForearmsCm { get; set; }
        public decimal? LeftForearmCm { get; set; }
        public decimal? RightForearmCm { get; set; }
        public decimal? ThighsCm { get; set; }
        public decimal? LeftThighCm { get; set; }
        public decimal? RightThighCm { get; set; }
        public decimal? CalvesCm { get; set; }
        public decimal? LeftCalfCm { get; set; }
        public decimal? RightCalfCm { get; set; }
        public string? MeasurementSource { get; set; }
        public string? DeviceName { get; set; }
        public string? MeasurementNotes { get; set; }
        public string? SourceRecordId { get; set; }
        public string? OriginalUnit { get; set; }
        public string? MeasurementType { get; set; }
        public DateTime? ImportedAt { get; set; }
    }

    /// <summary>Member self-service body metric entry from mobile / member portal.</summary>
    public class CreateMeBodyMetricDto
    {
        public DateTime? MeasurementDate { get; set; }
        public decimal? WeightKg { get; set; }
        public decimal? BodyFatPct { get; set; }
        public decimal? MuscleMassKg { get; set; }
        public decimal? SkeletalMuscleMassKg { get; set; }
        public decimal? FatFreeMassKg { get; set; }
        public decimal? VisceralFatValue { get; set; }
        public string? VisceralFatUnit { get; set; }
        public decimal? HeightCm { get; set; }
        public decimal? NeckCm { get; set; }
        public decimal? ShouldersCm { get; set; }
        public decimal? ChestCm { get; set; }
        public decimal? WaistCm { get; set; }
        public decimal? HipsCm { get; set; }
        public decimal? BicepsCm { get; set; }
        public decimal? LeftBicepsCm { get; set; }
        public decimal? RightBicepsCm { get; set; }
        public decimal? ForearmsCm { get; set; }
        public decimal? LeftForearmCm { get; set; }
        public decimal? RightForearmCm { get; set; }
        public decimal? ThighsCm { get; set; }
        public decimal? LeftThighCm { get; set; }
        public decimal? RightThighCm { get; set; }
        public decimal? CalvesCm { get; set; }
        public decimal? LeftCalfCm { get; set; }
        public decimal? RightCalfCm { get; set; }
        public string? Notes { get; set; }
        public string? MeasurementNotes { get; set; }
        public string? MeasurementSource { get; set; }
        public string? DeviceName { get; set; }
        public string? ClientRequestId { get; set; }
        public string? SourceRecordId { get; set; }
        public string? OriginalUnit { get; set; }
        public string? MeasurementType { get; set; }
    }

    public class UpdateMeBodyMetricDto : UpdateBodyMetricsLogDto
    {
    }

    public class MeBodyMetricLogPageDto
    {
        public IReadOnlyList<MeBodyMetricLogDto> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class RegisterMePushTokenDto
    {
        public string Token { get; set; } = string.Empty;
        public string DeviceUniqueId { get; set; } = string.Empty;
    }

    public class MeInvoiceSummaryDto
    {
        public int MembershipPaymentId { get; set; }
        public string PaymentNumber { get; set; } = string.Empty;
        public string? InvoiceNumber { get; set; }
        public int? InvoiceId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime? PaymentDate { get; set; }
        public DateTime? NextDueDate { get; set; }
        public bool HasPdf { get; set; }
        public IReadOnlyList<MeInvoiceReceiptDto> Receipts { get; set; } = Array.Empty<MeInvoiceReceiptDto>();
    }

    public class MeInvoiceReceiptDto
    {
        public int TransactionId { get; set; }
        public string ReceiptNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime PaidAt { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Template for logging a workout: plan summary + each exercise with prescription and last performance.</summary>
    public sealed class MeWorkoutSessionTemplateDto
    {
        public MeWorkoutPlanSummaryDto Plan { get; set; } = new();
        public IReadOnlyList<MeWorkoutWarmupLineDto> Warmups { get; set; } = Array.Empty<MeWorkoutWarmupLineDto>();
        public IReadOnlyList<MeWorkoutExerciseLineDto> Exercises { get; set; } = Array.Empty<MeWorkoutExerciseLineDto>();
        public IReadOnlyList<MeWorkoutStretchLineDto> Stretches { get; set; } = Array.Empty<MeWorkoutStretchLineDto>();
        public int? WorkoutCategoryId { get; set; }
        public string? WorkoutCategoryName { get; set; }
        public int EstimatedDurationSeconds { get; set; }
        public int WarmupCount { get; set; }
        public int StretchCount { get; set; }

        /// <summary>
        /// True when exercises were limited to today's <see cref="GymManagement.Domain.Entities.WorkoutPlanDay"/>
        /// (ISO weekday Mon=1…Sun=7 aligned with <c>DayNumber</c>).
        /// </summary>
        public bool FilteredToToday { get; set; }

        /// <summary>True when today's plan day is a programmed rest day (no lifts).</summary>
        public bool IsRestDay { get; set; }

        /// <summary>Display name of the matched plan day (e.g. Push), when <see cref="FilteredToToday"/> applies.</summary>
        public string? TodayDayName { get; set; }

        /// <summary>No weekly <c>UserSchedule</c> for this plan, or one exists for the user's local weekday.</summary>
        public bool IsScheduledToday { get; set; } = true;

        public string TemplateMode { get; set; } = "LEGACY";
        public int? CurrentProgramWeek { get; set; }
        public int? CurrentProgramDay { get; set; }
        public int? TemplateWeekCount { get; set; }
        public int PlanVersion { get; set; } = 1;
    }

    public sealed class MeWorkoutWarmupLineDto
    {
        public int PlanWarmupId { get; set; }
        public int WarmupId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? VideoUrl { get; set; }
        public int DurationSeconds { get; set; }
        public string? BodyPart { get; set; }
        public int DisplayOrder { get; set; }
    }

    public sealed class MeWorkoutStretchLineDto
    {
        public int PlanStretchId { get; set; }
        public int StretchId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? VideoUrl { get; set; }
        public int DurationSeconds { get; set; }
        public string? BodyPart { get; set; }
        public int DisplayOrder { get; set; }
    }

    public sealed class MeWorkoutExerciseLineDto
    {
        public int PlanExerciseId { get; set; }
        public int ExerciseId { get; set; }
        public string ExerciseName { get; set; } = string.Empty;
        public string? BodyPartName { get; set; }
        public int Order { get; set; }
        public int TargetSets { get; set; }
        public int TargetReps { get; set; }
        public int RestSeconds { get; set; }
        public decimal? SuggestedWeight { get; set; }
        public DateTime? LastSessionDateUtc { get; set; }
        public decimal? LastWeightUsed { get; set; }
        public int? LastRepsDone { get; set; }
    }

    /// <summary>Member workouts hub: every assigned program with slots and full weekly template.</summary>
    public sealed class MeWorkoutProgramDto
    {
        public IReadOnlyList<MeAssignedProgramDto> Programs { get; set; } = Array.Empty<MeAssignedProgramDto>();
    }

    public sealed class MeAssignedProgramDto
    {
        public MeWorkoutPlanSummaryDto Plan { get; set; } = new();
        public IReadOnlyList<MeMemberScheduleSlotDto> ScheduleSlots { get; set; } = Array.Empty<MeMemberScheduleSlotDto>();
        public IReadOnlyList<MePlanDayOutlineDto> Days { get; set; } = Array.Empty<MePlanDayOutlineDto>();
    }

    public sealed class MeMemberScheduleSlotDto
    {
        public int ScheduleId { get; set; }
        public string ScheduleType { get; set; } = string.Empty;
        /// <summary><see cref="System.DayOfWeek"/> as int (Sunday = 0).</summary>
        public int DayOfWeek { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public string? TrainerName { get; set; }
    }

    public sealed class MePlanDayOutlineDto
    {
        public int PlanDayId { get; set; }
        public int DayNumber { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsRestDay { get; set; }
        public string? FocusArea { get; set; }
        public IReadOnlyList<MeWorkoutExerciseLineDto> Exercises { get; set; } = Array.Empty<MeWorkoutExerciseLineDto>();
    }

    public sealed class MeCompleteWorkoutSessionDto
    {
        public int WorkoutPlanId { get; set; }
        public int? DurationMinutes { get; set; }
        public IReadOnlyList<MeWorkoutSetEntryDto> Sets { get; set; } = Array.Empty<MeWorkoutSetEntryDto>();
    }

    public sealed class MeWorkoutSetEntryDto
    {
        public int ExerciseId { get; set; }
        public int SetNumber { get; set; }
        public int RepsDone { get; set; }
        public decimal? WeightUsed { get; set; }
    }

    public sealed class MeWorkoutSessionCompletedDto
    {
        public int SessionId { get; set; }
        public int SetsLogged { get; set; }
    }

    /// <summary>Past completed strength sessions for the member hub / Progress tab.</summary>
    public sealed class MeWorkoutSessionSummaryDto
    {
        public int SessionId { get; set; }
        public int? WorkoutPlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public DateTime SessionDateUtc { get; set; }
        public int? DurationMinutes { get; set; }
        public int SetsLogged { get; set; }
        public int TotalSets { get; set; }
        public decimal? RecordedVolume { get; set; }
        public bool VolumeComplete { get; set; } = true;
        public DateTime? WorkoutDate { get; set; }
        public decimal? CompletionPercent { get; set; }
    }

    public sealed class MeWorkoutHistoryPageDto
    {
        public IReadOnlyList<MeWorkoutSessionSummaryDto> Sessions { get; set; } = Array.Empty<MeWorkoutSessionSummaryDto>();
        public int TotalMatching { get; set; }
        public int Returned { get; set; }
        public bool Truncated { get; set; }
        public int Take { get; set; }
    }

    /// <summary>Partial profile update from the mobile app (name, phone, optional photo URL).</summary>
    public sealed class MeUpdateProfileDto
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Phone { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }

    /// <summary>Member's currently active assigned diet plan.</summary>
    public sealed class MeDietPlanDto
    {
        public int AssignmentId { get; set; }
        public int DietPlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public string GoalType { get; set; } = string.Empty;
        public int Calories { get; set; }
        public int? ProteinGrams { get; set; }
        public int? CarbsGrams { get; set; }
        public int? FatsGrams { get; set; }
        public string? Description { get; set; }
        /// <summary>Coach note on this assignment (<c>UserDietPlans.Notes</c>), not an AI summary.</summary>
        public string? AssignmentNotes { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public IReadOnlyList<MeDietMealDto> Meals { get; set; } = Array.Empty<MeDietMealDto>();
    }

    public sealed class MeDietMealDto
    {
        public int Id { get; set; }
        public string MealName { get; set; } = string.Empty;
        public int MealOrder { get; set; }
        public IReadOnlyList<MeDietMealItemDto> Items { get; set; } = Array.Empty<MeDietMealItemDto>();
    }

    public sealed class MeDietMealItemDto
    {
        public int Id { get; set; }
        public string FoodName { get; set; } = string.Empty;
        public string Quantity { get; set; } = string.Empty;
        public int? Calories { get; set; }
        public decimal? ProteinGrams { get; set; }
        public decimal? CarbsGrams { get; set; }
        public decimal? FatsGrams { get; set; }
    }
}
