namespace GymManagement.Domain.Entities
{
    using Health;

    /// <summary>
    /// <b>Profile</b> (person record). RBAC: <see cref="AuthUser"/> → <c>Users</c> → <see cref="UserRole"/> (role mapping)
    /// → <see cref="AppRole"/> → <see cref="RolePermission"/> → <see cref="Permission"/>.
    /// </summary>
    public class User : BaseEntity
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        /// <summary>12-digit Aadhaar (digits only, no spaces).</summary>
        public string? AadhaarNumber { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty; // Male, Female, Other
        public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;
        public string? Address { get; set; }
        public string? EmergencyContact { get; set; }
        public string? EmergencyPhone { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? PreferredGymTime { get; set; } // Morning, Afternoon, Evening, Night (batch mode)
        /// <summary>Batch or Custom — custom uses <see cref="TrainingStartTime"/> / <see cref="TrainingEndTime"/>.</summary>
        public string? TrainingScheduleType { get; set; }
        public TimeSpan? TrainingStartTime { get; set; }
        public TimeSpan? TrainingEndTime { get; set; }
        /// <summary>CSV of .NET <see cref="DayOfWeek"/> ints (0=Sun … 6=Sat).</summary>
        public string? TrainingDaysOfWeek { get; set; }
        public bool IsActive { get; set; } = true;
        /// <summary>Opt-in. When true, member receives payment receipts and renewal emails (if gym SMTP is configured).</summary>
        public bool ReceiveEmailNotifications { get; set; }
        /// <summary>Opt-in. When true, member receives SMS/WhatsApp webhook notifications.</summary>
        public bool ReceiveSmsNotifications { get; set; }
        /// <summary>Last client-reported UTC offset in minutes. Used for reminder local dates.</summary>
        public int? PreferredUtcOffsetMinutes { get; set; }
        public string? QrCode { get; set; }
        public string? MembershipStatus { get; set; }
        public int? OrganizationId { get; set; }
        /// <summary>Home branch. Null means an administrator still needs to assign one. Never inferred from scans.</summary>
        public int? HomeBranchId { get; set; }

        // Navigation properties
        public Organization? Organization { get; set; }
        public Branch? HomeBranch { get; set; }
        public ICollection<UserBranchAssignment> BranchAssignments { get; set; } = new List<UserBranchAssignment>();
        public ICollection<UserDetail> UserDetails { get; set; } = new List<UserDetail>();
        public ICollection<UserSchedule> Schedules { get; set; } = new List<UserSchedule>();
        public ICollection<UserInstructor> InstructorAssignments { get; set; } = new List<UserInstructor>();
        public ICollection<TrainerFeedback> Feedbacks { get; set; } = new List<TrainerFeedback>();
        public ICollection<AttendanceLog> AttendanceLogs { get; set; } = new List<AttendanceLog>();
        public ICollection<UserBodyImage> BodyImages { get; set; } = new List<UserBodyImage>();
        public ICollection<UserMembership> UserMemberships { get; set; } = new List<UserMembership>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<UserDietPlan> UserDietPlans { get; set; } = new List<UserDietPlan>();
        public ICollection<PersonalRecord> PersonalRecords { get; set; } = new List<PersonalRecord>();
        public ICollection<UserGoal> UserGoals { get; set; } = new List<UserGoal>();
        public ICollection<Message> MessagesSent { get; set; } = new List<Message>();
        public ICollection<Message> MessagesReceived { get; set; } = new List<Message>();
        public ICollection<UserSupplement> UserSupplements { get; set; } = new List<UserSupplement>();
        public ICollection<UserMedicalLog> UserMedicalLogs { get; set; } = new List<UserMedicalLog>();
        public ICollection<UserAchievement> UserAchievements { get; set; } = new List<UserAchievement>();
        /// <summary>User types (e.g. Admin, Instructor, Staff) - a user can have many.</summary>
        public ICollection<UserUserType> UserUserTypes { get; set; } = new List<UserUserType>();
        /// <summary>Application roles from Roles table (many-to-many).</summary>
        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        /// <summary>Optional trainer profile when this user is also a trainer.</summary>
        public Trainer? Trainer { get; set; }
        /// <summary>Optional gym member profile.</summary>
        public Member? Member { get; set; }
        /// <summary>Optional staff profile (reception, accounts, operations).</summary>
        public Staff? StaffProfile { get; set; }
        /// <summary>Health assessment &amp; medical screening profile.</summary>
        public UserHealthProfile? HealthProfile { get; set; }
        /// <summary>Login (AuthUsers) when this user has an account.</summary>
        public AuthUser? AuthUser { get; set; }
        public ICollection<LoginActivity> LoginActivities { get; set; } = new List<LoginActivity>();
    }
}