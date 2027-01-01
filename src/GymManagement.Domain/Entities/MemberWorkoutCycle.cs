namespace GymManagement.Domain.Entities
{
    /// <summary>
    /// Per-member program clock. The shared <see cref="WorkoutPlan"/> template is not edited.
    /// A cycle is effective once its <see cref="AnchorDate"/> local calendar date has arrived.
    /// </summary>
    public class MemberWorkoutCycle : BaseEntity
    {
        public int UserId { get; set; }
        public int WorkoutPlanId { get; set; }
        /// <summary>1-based sequence for this member and plan.</summary>
        public int CycleNumber { get; set; }
        /// <summary>UTC instant of local midnight on <see cref="AnchorDate"/> at the offset used when the cycle was recorded.</summary>
        public DateTime AnchorUtc { get; set; }
        /// <summary>Admin-selected local calendar date. Program day 1 is this date.</summary>
        public DateTime AnchorDate { get; set; }
        public int StartedByUserId { get; set; }
        public string Reason { get; set; } = string.Empty;
        /// <summary>True when this cycle took effect at creation. The resolver still chooses by anchor date.</summary>
        public bool IsCurrent { get; set; }
        public int? PreviousCycleId { get; set; }

        public User? User { get; set; }
        public WorkoutPlan? WorkoutPlan { get; set; }
        public User? StartedByUser { get; set; }
        public MemberWorkoutCycle? PreviousCycle { get; set; }
    }
}
