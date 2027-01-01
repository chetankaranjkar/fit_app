using Microsoft.EntityFrameworkCore;
using GymManagement.Domain.Entities;
using GymManagement.Domain.Entities.GymOps;
using GymManagement.Domain.Entities.Health;
using GymManagement.Domain.Entities.Supplements;
using GymManagement.Domain.Entities.LockerMgmt;

namespace GymManagement.Infrastructure.Data
{
    /// <summary>EF Core database context for the gym application.</summary>
    /// <remarks>
    /// DbSet → SQL table: Users→Users; UserDetails→UserDetails; Trainers→Trainer; AuthUsers→AuthUsers;
    /// LoginActivities→LoginActivity; BodyParts→BodyParts; BodyPartMuscles→BodyPartMuscles; Exercises→Exercises;
    /// ExerciseSteps→ExerciseSteps; WorkoutPlans→WorkoutPlans; WorkoutPlanExercises→WorkoutPlanExercises;
    /// UserSchedules→UserSchedules; WorkoutSessions→WorkoutSessions; WorkoutLogs→WorkoutLogs;
    /// UserInstructors→UserInstructors; TrainerFeedbacks→TrainerFeedbacks; TrainerSpecializations→TrainerSpecializations;
    /// TrainerCertifications→TrainerCertifications; BodyMetricsLogs→BodyMetricsLogs; AttendanceLogs→AttendanceLogs;
    /// UserBodyImages→UserBodyImages; MembershipPlans→membership_plans; MembershipStatusLookups→membership_status;
    /// UserMemberships→user_memberships; Payments→payments; Invoices→Invoices; InvoiceItems→InvoiceItems;
    /// AppRoles→Roles; Permissions→Permissions; RolePermissions→RolePermissions; UserTypes→UserTypes;
    /// UserUserTypes→UserUserTypes; UserRoles→UserRoles; Notifications→Notifications; DietPlans→DietPlans;
    /// UserDietPlans→UserDietPlans; DietMeals→DietMeals; DietMealItems→DietMealItems; PersonalRecords→PersonalRecords;
    /// UserGoals→UserGoals; Branches→Branches; Messages→Messages; Announcements→Announcements;
    /// UserSupplements→UserSupplements; UserMedicalLogs→UserMedicalLogs; UserAchievements→UserAchievements;
    /// Organizations→Organizations; MemberActivitySummaries→MemberActivitySummary.
    /// </remarks>
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<UserDetail> UserDetails { get; set; }
        public DbSet<Trainer> Trainers { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<Staff> Staff { get; set; }
        public DbSet<UserHealthProfile> UserHealthProfiles { get; set; }
        public DbSet<UserMedicalCondition> UserMedicalConditions { get; set; }
        public DbSet<UserMedication> UserMedications { get; set; }
        public DbSet<UserInjury> UserInjuries { get; set; }
        public DbSet<UserEmergencyContact> UserEmergencyContacts { get; set; }
        public DbSet<SupplementMaster> SupplementMasters { get; set; }
        public DbSet<MemberSupplement> MemberSupplements { get; set; }
        public DbSet<AuthUser> AuthUsers { get; set; }
        public DbSet<LoginActivity> LoginActivities { get; set; }
        public DbSet<UserDevice> UserDevices { get; set; }
        public DbSet<UserSession> UserSessions { get; set; }
        public DbSet<LoginHistoryEntry> LoginHistoryEntries { get; set; }
        public DbSet<BodyPart> BodyParts { get; set; }
        public DbSet<BodyPartMuscle> BodyPartMuscles { get; set; }
        public DbSet<Exercise> Exercises { get; set; }
        public DbSet<ExerciseStep> ExerciseSteps { get; set; }
        public DbSet<WorkoutPlan> WorkoutPlans { get; set; }
        public DbSet<WorkoutPlanAuditLog> WorkoutPlanAuditLogs { get; set; }
        public DbSet<GymSetting> GymSettings { get; set; }
        public DbSet<WorkoutPlanWeek> WorkoutPlanWeeks { get; set; }
        public DbSet<WorkoutPlanDay> WorkoutPlanDays { get; set; }
        public DbSet<WorkoutPlanExercise> WorkoutPlanExercises { get; set; }
        public DbSet<Warmup> Warmups { get; set; }
        public DbSet<Stretch> Stretches { get; set; }
        public DbSet<WorkoutPlanWarmup> WorkoutPlanWarmups { get; set; }
        public DbSet<WorkoutPlanStretch> WorkoutPlanStretches { get; set; }
        public DbSet<WorkoutCategory> WorkoutCategories { get; set; }
        public DbSet<WorkoutCategoryWarmup> WorkoutCategoryWarmups { get; set; }
        public DbSet<WorkoutCategoryStretch> WorkoutCategoryStretches { get; set; }
        public DbSet<WorkoutPlanVersion> WorkoutPlanVersions { get; set; }
        public DbSet<UserSchedule> UserSchedules { get; set; }
        public DbSet<WorkoutSession> WorkoutSessions { get; set; }
        public DbSet<MemberWorkoutCycle> MemberWorkoutCycles { get; set; }
        public DbSet<MemberWorkoutCheckpoint> MemberWorkoutCheckpoints { get; set; }
        public DbSet<TrainerMemberAssessment> TrainerMemberAssessments { get; set; }
        public DbSet<MemberSelfReport> MemberSelfReports { get; set; }
        public DbSet<TransformationReminderLog> TransformationReminderLogs { get; set; }
        public DbSet<MemberInactivityFollowUp> MemberInactivityFollowUps { get; set; }
        public DbSet<WorkoutSessionExercise> WorkoutSessionExercises { get; set; }
        public DbSet<WorkoutLog> WorkoutLogs { get; set; }
        public DbSet<UserInstructor> UserInstructors { get; set; }
        public DbSet<TrainerFeedback> TrainerFeedbacks { get; set; }
        public DbSet<TrainerSpecialization> TrainerSpecializations { get; set; }
        public DbSet<TrainerCertification> TrainerCertifications { get; set; }
        public DbSet<BodyMetricsLog> BodyMetricsLogs { get; set; }
        public DbSet<AttendanceLog> AttendanceLogs { get; set; }
        public DbSet<UserBodyImage> UserBodyImages { get; set; }
        public DbSet<MembershipPlan> MembershipPlans { get; set; }
        public DbSet<MembershipStatusLookup> MembershipStatusLookups { get; set; }
        public DbSet<UserMembership> UserMemberships { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<MembershipPayment> MembershipPayments { get; set; }
        public DbSet<MembershipPaymentTransaction> MembershipPaymentTransactions { get; set; }
        public DbSet<OnlinePaymentOrder> OnlinePaymentOrders { get; set; }
        public DbSet<WaiveOffRequest> WaiveOffRequests { get; set; }
        public DbSet<MembershipApprovalRequest> MembershipApprovalRequests { get; set; }
        public DbSet<MembershipAuditLog> MembershipAuditLogs { get; set; }
        public DbSet<FinancialAuditLog> FinancialAuditLogs { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<AppRole> AppRoles { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<UserType> UserTypes { get; set; }
        public DbSet<UserUserType> UserUserTypes { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
        public DbSet<NotificationHistory> NotificationHistories { get; set; }
        public DbSet<NotificationOutbox> NotificationOutboxes { get; set; }
        public DbSet<DietPlan> DietPlans { get; set; }
        public DbSet<UserDietPlan> UserDietPlans { get; set; }
        public DbSet<DietMeal> DietMeals { get; set; }
        public DbSet<DietMealItem> DietMealItems { get; set; }
        public DbSet<PersonalRecord> PersonalRecords { get; set; }
        public DbSet<UserGoal> UserGoals { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<UserBranchAssignment> UserBranchAssignments { get; set; }
        public DbSet<MembershipPlanBranchPrice> MembershipPlanBranchPrices { get; set; }
        public DbSet<UserMembershipAccessBranch> UserMembershipAccessBranches { get; set; }
        public DbSet<MembershipBillingPeriod> MembershipBillingPeriods { get; set; }
        public DbSet<MemberBranchTransfer> MemberBranchTransfers { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<UserSupplement> UserSupplements { get; set; }
        public DbSet<UserMedicalLog> UserMedicalLogs { get; set; }
        public DbSet<UserAchievement> UserAchievements { get; set; }
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<GymQrCode> GymQrCodes { get; set; }
        /// <summary>QR-driven gym-floor workout sessions (not plan-based <see cref="WorkoutSession"/>).</summary>
        public DbSet<GymQrWorkoutSession> GymQrWorkoutSessions { get; set; }
        public DbSet<GymQrWorkoutLog> GymQrWorkoutLogs { get; set; }
        public DbSet<MemberActivitySummary> MemberActivitySummaries { get; set; }

        /// <summary>Lead / inquiry CRM (<c>gym_leads</c>).</summary>
        public DbSet<GymLead> GymLeads { get; set; }
        /// <summary>Lead follow-ups (<c>lead_followups</c>).</summary>
        public DbSet<LeadFollowup> LeadFollowups { get; set; }
        /// <summary>Lead trials (<c>lead_trials</c>).</summary>
        public DbSet<LeadTrial> LeadTrials { get; set; }

        // Gym Operations module (isolated in GymOps namespace, own tables).
        public DbSet<Equipment> GymOpsEquipment { get; set; }
        public DbSet<MaintenanceLog> GymOpsMaintenanceLogs { get; set; }
        public DbSet<Expense> GymOpsExpenses { get; set; }
        public DbSet<CleaningLog> GymOpsCleaningLogs { get; set; }
        public DbSet<CleaningTaskItem> GymOpsCleaningTaskItems { get; set; }
        public DbSet<Vendor> GymOpsVendors { get; set; }
        public DbSet<EquipmentTransfer> GymOpsEquipmentTransfers { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.BranchStock> RetailBranchStocks { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.StockTransfer> RetailStockTransfers { get; set; }
        public DbSet<BranchClosureRecord> BranchClosureRecords { get; set; }

        // Coupon / Promo Code module
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<CouponUsage> CouponUsages { get; set; }

        // Retail / POS module (isolated under Retail_* prefix; not gym assets)
        public DbSet<GymManagement.Domain.Entities.Retail.ProductCategory> RetailProductCategories { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.Product> RetailProducts { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.InventoryTransaction> RetailInventoryTransactions { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.PosOrder> RetailPosOrders { get; set; }
        public DbSet<GymManagement.Domain.Entities.Retail.PosOrderItem> RetailPosOrderItems { get; set; }
        public DbSet<InvoiceCouponUsage> InvoiceCouponUsages { get; set; }

        // Personal Training module (PT_* tables)
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTPackage> PTPackages { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTPackagePrice> PTPackagePrices { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTPackageBranchPrice> PTPackageBranchPrices { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTPackageInvoice> PTPackageInvoices { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.MemberPTPackage> MemberPTPackages { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.MemberPTPackageHistory> MemberPTPackageHistories { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.TrainerSchedule> PTTrainerSchedules { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.TrainerLeave> PTTrainerLeaves { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTSession> PTSessions { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTSessionHistory> PTSessionHistories { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTAttendance> PTAttendances { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.TrainerCommissionRule> PTCommissionRules { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.TrainerCommission> PTCommissions { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.TrainerPayout> PTPayouts { get; set; }
        public DbSet<GymManagement.Domain.Entities.PersonalTraining.PTNotification> PTNotifications { get; set; }

        // Locker Management module (isolated in LockerMgmt namespace, own tables).
        public DbSet<Locker> LockerMgmtLockers { get; set; }
        public DbSet<LockerTransfer> LockerMgmtTransfers { get; set; }
        public DbSet<LockerAssignment> LockerMgmtAssignments { get; set; }
        public DbSet<LockerAccessLog> LockerMgmtAccessLogs { get; set; }
        public DbSet<LockerMaintenance> LockerMgmtMaintenance { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.QrCode).HasMaxLength(500);
                entity.Property(e => e.MembershipStatus).HasMaxLength(50);
                entity.Property(e => e.Phone).HasMaxLength(10);
                entity.Property(e => e.EmergencyPhone).HasMaxLength(10);
                entity.Property(e => e.AadhaarNumber).HasMaxLength(12);
                entity.HasIndex(e => e.Phone)
                    .IsUnique()
                    .HasDatabaseName("UQ_Users_MobileNumber")
                    .HasFilter("[Phone] IS NOT NULL");
                entity.HasIndex(e => e.Phone)
                    .HasDatabaseName("IX_Users_MobileNumber")
                    .HasFilter("[Phone] IS NOT NULL");
                entity.HasIndex(e => e.AadhaarNumber)
                    .IsUnique()
                    .HasDatabaseName("IX_Users_AadhaarNumber")
                    .HasFilter("[AadhaarNumber] IS NOT NULL AND [IsDeleted] = 0");
                entity.HasIndex(e => e.IsActive).HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.ReceiveEmailNotifications).HasDefaultValue(false);
                entity.Property(e => e.ReceiveSmsNotifications).HasDefaultValue(false);
                entity.Property(e => e.PreferredUtcOffsetMinutes);
                entity.HasIndex(e => e.RegistrationDate);
                entity.HasIndex(e => e.FirstName).HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.LastName).HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => new { e.IsDeleted, e.RegistrationDate, e.Id })
                    .HasDatabaseName("IX_Users_IsDeleted_RegistrationDate_Id");
                entity.HasIndex(e => new { e.IsActive, e.RegistrationDate, e.Id })
                    .HasDatabaseName("IX_Users_IsActive_RegistrationDate_Id")
                    .HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.PreferredGymTime).HasMaxLength(20);
                entity.Property(e => e.TrainingScheduleType).HasMaxLength(20);
                entity.Property(e => e.TrainingDaysOfWeek).HasMaxLength(30);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Users)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.HomeBranch)
                    .WithMany()
                    .HasForeignKey(e => e.HomeBranchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.HomeBranchId);
            });

            // Configure UserDetail
            modelBuilder.Entity<UserDetail>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Height).HasPrecision(10, 2);
                entity.Property(e => e.Weight).HasPrecision(10, 2);
                entity.Property(e => e.BMI).HasPrecision(10, 2);
                entity.Property(e => e.BMR).HasPrecision(10, 2);
                entity.Property(e => e.BodyFatPercentage).HasPrecision(5, 2);
                entity.Property(e => e.MuscleMass).HasPrecision(10, 2);
                entity.Property(e => e.TargetWeight).HasPrecision(10, 2);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserDetails)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Member>(entity =>
            {
                entity.ToTable("Members");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.HasIndex(e => e.IsActive).HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => new { e.UserId, e.PreferredGymTime })
                    .HasDatabaseName("IX_Members_UserId_PreferredGymTime")
                    .HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.FitnessGoal).HasMaxLength(100);
                entity.Property(e => e.MedicalConditions).HasMaxLength(2000);
                entity.Property(e => e.EmergencyContact).HasMaxLength(150);
                entity.Property(e => e.EmergencyPhone).HasMaxLength(10);
                entity.Property(e => e.PreferredGymTime).HasMaxLength(20);
                entity.Property(e => e.TrainingScheduleType).HasMaxLength(20);
                entity.Property(e => e.TrainingDaysOfWeek).HasMaxLength(30);
                entity.Property(e => e.Gender).HasMaxLength(20);
                entity.Property(e => e.HeightCm).HasPrecision(10, 2);
                entity.Property(e => e.WeightKg).HasPrecision(10, 2);
                entity.HasOne(e => e.User)
                    .WithOne(u => u.Member)
                    .HasForeignKey<Member>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Staff>(entity =>
            {
                entity.ToTable("Staff");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.EmployeeCode).HasMaxLength(30);
                entity.HasIndex(e => e.EmployeeCode).IsUnique().HasFilter("[EmployeeCode] IS NOT NULL AND [IsDeleted] = 0");
                entity.Property(e => e.Department).HasMaxLength(80);
                entity.Property(e => e.JobTitle).HasMaxLength(100);
                entity.Property(e => e.ShiftType).HasMaxLength(30);
                entity.HasOne(e => e.User)
                    .WithOne(u => u.StaffProfile)
                    .HasForeignKey<Staff>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserHealthProfile>(entity =>
            {
                entity.ToTable("users_health_profile");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.HealthOverview).HasMaxLength(4000);
                entity.Property(e => e.SmokingStatus).HasMaxLength(30);
                entity.Property(e => e.AlcoholFrequency).HasMaxLength(30);
                entity.Property(e => e.StressLevel).HasMaxLength(20);
                entity.Property(e => e.SleepHours).HasPrecision(4, 1);
                entity.Property(e => e.DoctorName).HasMaxLength(150);
                entity.Property(e => e.DoctorClinic).HasMaxLength(200);
                entity.Property(e => e.DoctorContactNumber).HasMaxLength(30);
                entity.Property(e => e.RiskLevel).HasMaxLength(20);
                entity.Property(e => e.ExerciseRestrictions).HasMaxLength(4000);
                entity.HasOne(e => e.User)
                    .WithOne(u => u.HealthProfile)
                    .HasForeignKey<UserHealthProfile>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserMedicalCondition>(entity =>
            {
                entity.ToTable("users_medical_conditions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ConditionCode).HasMaxLength(50);
                entity.Property(e => e.CustomConditionName).HasMaxLength(200);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.HasOne(e => e.HealthProfile)
                    .WithMany(p => p.MedicalConditions)
                    .HasForeignKey(e => e.UserHealthProfileId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserMedication>(entity =>
            {
                entity.ToTable("users_medications");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MedicationName).HasMaxLength(200);
                entity.Property(e => e.Dosage).HasMaxLength(100);
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.HasOne(e => e.HealthProfile)
                    .WithMany(p => p.Medications)
                    .HasForeignKey(e => e.UserHealthProfileId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserInjury>(entity =>
            {
                entity.ToTable("users_injuries");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.BodyPart).HasMaxLength(80);
                entity.Property(e => e.InjuryType).HasMaxLength(80);
                entity.Property(e => e.Status).HasMaxLength(30);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.HasOne(e => e.HealthProfile)
                    .WithMany(p => p.Injuries)
                    .HasForeignKey(e => e.UserHealthProfileId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserEmergencyContact>(entity =>
            {
                entity.ToTable("users_emergency_contacts");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(150);
                entity.Property(e => e.Relationship).HasMaxLength(80);
                entity.Property(e => e.Mobile).HasMaxLength(20);
                entity.HasOne(e => e.HealthProfile)
                    .WithMany(p => p.EmergencyContacts)
                    .HasForeignKey(e => e.UserHealthProfileId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SupplementMaster>(entity =>
            {
                entity.ToTable("supplements_master");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(200);
                entity.Property(e => e.Category).HasMaxLength(50);
                entity.Property(e => e.Description).HasMaxLength(2000);
                entity.Property(e => e.DefaultDosage).HasMaxLength(120);
                entity.HasIndex(e => e.Category);
                entity.HasIndex(e => new { e.IsActive, e.IsDeleted });
                entity.HasOne(e => e.Product)
                    .WithMany()
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<MemberSupplement>(entity =>
            {
                entity.ToTable("member_supplements");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Dosage).HasMaxLength(120);
                entity.Property(e => e.Timing).HasMaxLength(40);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.Property(e => e.Status).HasMaxLength(30);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.Status });
                entity.HasIndex(e => e.SupplementMasterId);
                entity.HasIndex(e => new { e.StartDate, e.EndDate });
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.SupplementMaster)
                    .WithMany(s => s.MemberSupplements)
                    .HasForeignKey(e => e.SupplementMasterId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.AssignedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.AssignedByUserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Product)
                    .WithMany()
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure Trainer (linked to User; only trainer-specific columns)
            modelBuilder.Entity<Trainer>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("Trainer");
                entity.HasIndex(e => e.UserId).IsUnique();
                entity.Property(e => e.EmployeeCode).HasMaxLength(50);
                entity.HasIndex(e => e.EmployeeCode).IsUnique().HasFilter("[EmployeeCode] IS NOT NULL AND [IsDeleted] = 0");
                entity.HasIndex(e => e.Specialization).HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.Specialization).HasMaxLength(200);
                entity.Property(e => e.CertificationDetails);
                entity.Property(e => e.Salary).HasPrecision(18, 2);
                entity.Property(e => e.CommissionPercentage).HasPrecision(5, 2);
                entity.Property(e => e.Rating).HasPrecision(3, 2);
                entity.Property(e => e.MaxActiveClients);
                entity.Property(e => e.AvailabilityStatus).HasMaxLength(50);
                entity.Property(e => e.JoiningDate).HasColumnType("date");
                entity.HasOne(e => e.User)
                    .WithOne(u => u.Trainer)
                    .HasForeignKey<Trainer>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Trainers)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure BodyPart (top-level only; muscles are in BodyPartMuscles)
            modelBuilder.Entity<BodyPart>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            });

            // Configure BodyPartMuscle (e.g. Upper Chest under Chest)
            modelBuilder.Entity<BodyPartMuscle>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasOne(e => e.BodyPart)
                    .WithMany(bp => bp.BodyPartMuscles)
                    .HasForeignKey(e => e.BodyPartId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.BodyPartId, e.Name }).IsUnique();
            });

            // Configure Exercise
            modelBuilder.Entity<Exercise>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Steps).IsRequired();
                entity.HasOne(e => e.BodyPart)
                    .WithMany(bp => bp.Exercises)
                    .HasForeignKey(e => e.BodyPartId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure ExerciseStep
            modelBuilder.Entity<ExerciseStep>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.StepNumber).IsRequired();
                entity.HasOne(e => e.Exercise)
                    .WithMany(ex => ex.ExerciseSteps)
                    .HasForeignKey(e => e.ExerciseId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.ExerciseId, e.StepNumber }).IsUnique();
            });

            // Configure WorkoutPlan
            modelBuilder.Entity<WorkoutPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Goal).HasMaxLength(120);
                entity.Property(e => e.CheckpointDays).HasMaxLength(100);
                entity.Property(e => e.Thumbnail).HasMaxLength(500);
                entity.Property(e => e.Tags).HasMaxLength(1000);
                entity.Property(e => e.Status).HasMaxLength(32);
                entity.Property(e => e.PlanType).HasMaxLength(32).HasDefaultValue(WorkoutPlanTypes.Program);
                entity.Property(e => e.UseDefaultWarmups).HasDefaultValue(true);
                entity.Property(e => e.UseDefaultStretches).HasDefaultValue(true);
                entity.Property(e => e.TemplateMode).HasMaxLength(50).HasDefaultValue(WorkoutPlanTemplateModes.Legacy);
                entity.Property(e => e.RepeatTemplate).HasDefaultValue(true);
                entity.Property(e => e.TemplateWeekCount).HasDefaultValue(1);
                entity.Property(e => e.Version).HasDefaultValue(1);
                entity.HasOne(e => e.WorkoutCategory)
                    .WithMany(c => c.WorkoutPlans)
                    .HasForeignKey(e => e.WorkoutCategoryId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.AssignedToUser)
                    .WithMany()
                    .HasForeignKey(e => e.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.AssignedToUserId, e.PlanType })
                    .IsUnique()
                    .HasFilter("[PlanType] = N'Personal' AND [IsDeleted] = 0 AND [AssignedToUserId] IS NOT NULL")
                    .HasDatabaseName("UX_WorkoutPlan_OnePersonalPlanPerUser");
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.WorkoutPlans)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.WorkoutPlans)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasMany(e => e.Weeks)
                    .WithOne(w => w.WorkoutPlan)
                    .HasForeignKey(w => w.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure WorkoutPlanWeek (program template week)
            modelBuilder.Entity<WorkoutPlanWeek>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(120);
                entity.HasIndex(e => new { e.WorkoutPlanId, e.WeekNumber })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
            });

            // Configure WorkoutPlanExercise
            modelBuilder.Entity<WorkoutPlanExercise>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Weight).HasPrecision(10, 2);
                entity.Property(e => e.Tempo).HasMaxLength(32);
                entity.Property(e => e.Intensity).HasMaxLength(64);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(wp => wp.WorkoutPlanExercises)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Exercise)
                    .WithMany(ex => ex.WorkoutPlanExercises)
                    .HasForeignKey(e => e.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.WorkoutPlanDay)
                    .WithMany(d => d.WorkoutPlanExercises)
                    .HasForeignKey(e => e.WorkoutPlanDayId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // Configure WorkoutPlanDay
            modelBuilder.Entity<WorkoutPlanDay>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(80);
                entity.Property(e => e.FocusArea).HasMaxLength(120);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(wp => wp.WorkoutPlanDays)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Week)
                    .WithMany(w => w.Days)
                    .HasForeignKey(e => e.WorkoutPlanWeekId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasIndex(e => new { e.WorkoutPlanId, e.OrderIndex });
                entity.HasIndex(e => new { e.WorkoutPlanId, e.DayNumber });
                entity.HasIndex(e => e.WorkoutPlanWeekId);
            });

            modelBuilder.Entity<Warmup>(entity =>
            {
                entity.ToTable("Warmups");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.VideoUrl).HasMaxLength(500);
                entity.Property(e => e.DifficultyLevel).HasMaxLength(50);
                entity.Property(e => e.BodyPart).HasMaxLength(100);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
            });

            modelBuilder.Entity<Stretch>(entity =>
            {
                entity.ToTable("Stretches");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.VideoUrl).HasMaxLength(500);
                entity.Property(e => e.DifficultyLevel).HasMaxLength(50);
                entity.Property(e => e.BodyPart).HasMaxLength(100);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
            });

            modelBuilder.Entity<WorkoutPlanWarmup>(entity =>
            {
                entity.ToTable("WorkoutPlanWarmups");
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(wp => wp.WorkoutPlanWarmups)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.WorkoutPlanDay)
                    .WithMany()
                    .HasForeignKey(e => e.WorkoutPlanDayId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Warmup)
                    .WithMany(w => w.WorkoutPlanWarmups)
                    .HasForeignKey(e => e.WarmupId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.WorkoutPlanId, e.DisplayOrder });
                entity.HasIndex(e => e.WorkoutPlanDayId);
            });

            modelBuilder.Entity<WorkoutPlanStretch>(entity =>
            {
                entity.ToTable("WorkoutPlanStretches");
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(wp => wp.WorkoutPlanStretches)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.WorkoutPlanDay)
                    .WithMany()
                    .HasForeignKey(e => e.WorkoutPlanDayId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(e => e.Stretch)
                    .WithMany(s => s.WorkoutPlanStretches)
                    .HasForeignKey(e => e.StretchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.WorkoutPlanId, e.DisplayOrder });
                entity.HasIndex(e => e.WorkoutPlanDayId);
            });

            modelBuilder.Entity<WorkoutPlanVersion>(entity =>
            {
                entity.ToTable("WorkoutPlanVersions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SnapshotJson).IsRequired();
                entity.Property(e => e.ChangeSummary).HasMaxLength(500);
                entity.Property(e => e.CreatedByUserName).HasMaxLength(200);
                entity.HasIndex(e => new { e.WorkoutPlanId, e.VersionNumber }).IsUnique();
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(p => p.PlanVersions)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<WorkoutCategory>(entity =>
            {
                entity.ToTable("WorkoutCategories");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            modelBuilder.Entity<WorkoutCategoryWarmup>(entity =>
            {
                entity.ToTable("WorkoutCategoryWarmups");
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.WorkoutCategory)
                    .WithMany(c => c.CategoryWarmups)
                    .HasForeignKey(e => e.WorkoutCategoryId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Warmup)
                    .WithMany()
                    .HasForeignKey(e => e.WarmupId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.WorkoutCategoryId, e.DisplayOrder }).IsUnique();
                entity.HasIndex(e => new { e.WorkoutCategoryId, e.WarmupId }).IsUnique();
            });

            modelBuilder.Entity<WorkoutCategoryStretch>(entity =>
            {
                entity.ToTable("WorkoutCategoryStretches");
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.WorkoutCategory)
                    .WithMany(c => c.CategoryStretches)
                    .HasForeignKey(e => e.WorkoutCategoryId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Stretch)
                    .WithMany()
                    .HasForeignKey(e => e.StretchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.WorkoutCategoryId, e.DisplayOrder }).IsUnique();
                entity.HasIndex(e => new { e.WorkoutCategoryId, e.StretchId }).IsUnique();
            });

            // Configure UserSchedule
            modelBuilder.Entity<UserSchedule>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Schedules)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.Schedules)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany(wp => wp.UserSchedules)
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure WorkoutSession (User optional to avoid query filter conflict with User's HasQueryFilter)
            modelBuilder.Entity<WorkoutSession>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).HasMaxLength(20);
                entity.Property(e => e.CaloriesBurned).HasPrecision(10, 2);
                entity.Property(e => e.CompletionPercent).HasPrecision(5, 2);
                entity.Property(e => e.TotalVolume).HasPrecision(14, 2);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Member)
                    .WithMany()
                    .HasForeignKey(e => e.MemberId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany()
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.MemberId)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0 AND [Status] = N'InProgress' AND [MemberId] IS NOT NULL")
                    .HasDatabaseName("IX_WorkoutSessions_OneInProgressPerMember");
                entity.HasOne(e => e.MemberWorkoutCycle)
                    .WithMany()
                    .HasForeignKey(e => e.MemberWorkoutCycleId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.MemberWorkoutCycleId);
            });

            modelBuilder.Entity<MemberWorkoutCycle>(entity =>
            {
                entity.ToTable("MemberWorkoutCycles");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.Property(e => e.AnchorDate).HasColumnType("date");
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.StartedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.StartedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.WorkoutPlan)
                    .WithMany()
                    .HasForeignKey(e => e.WorkoutPlanId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PreviousCycle)
                    .WithMany()
                    .HasForeignKey(e => e.PreviousCycleId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.WorkoutPlanId })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0 AND [IsCurrent] = 1")
                    .HasDatabaseName("IX_MemberWorkoutCycles_OneCurrent");
                entity.HasIndex(e => new { e.UserId, e.WorkoutPlanId, e.AnchorDate })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0")
                    .HasDatabaseName("IX_MemberWorkoutCycles_UserPlanAnchorDate");
            });

            modelBuilder.Entity<MemberInactivityFollowUp>(entity =>
            {
                entity.ToTable("MemberInactivityFollowUps");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.EpisodeKey).IsRequired().HasMaxLength(80);
                entity.Property(e => e.Outcome).IsRequired().HasMaxLength(40);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.RecordedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.EpisodeKey });
            });

            modelBuilder.Entity<WorkoutSessionExercise>(entity =>
            {
                entity.ToTable("WorkoutSessionExercises");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.ExerciseName).HasMaxLength(200);
                entity.Property(e => e.TargetWeight).HasPrecision(10, 2);
                entity.Property(e => e.ActualWeight).HasPrecision(10, 2);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasOne(e => e.WorkoutSession)
                    .WithMany(s => s.SessionExercises)
                    .HasForeignKey(e => e.WorkoutSessionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Exercise)
                    .WithMany()
                    .HasForeignKey(e => e.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.WorkoutSessionId, e.ExerciseId, e.SetNumber });
            });

            // Configure WorkoutLog (per-set log: session, exercise, set number, reps, weight, notes)
            modelBuilder.Entity<WorkoutLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.WeightUsed).HasPrecision(10, 2);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.HasOne(e => e.WorkoutSession)
                    .WithMany(s => s.WorkoutLogs)
                    .HasForeignKey(e => e.WorkoutSessionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Exercise)
                    .WithMany(ex => ex.WorkoutLogs)
                    .HasForeignKey(e => e.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("WorkoutLogs");
            });

            // Configure UserInstructor (User-Trainer assignments)
            modelBuilder.Entity<UserInstructor>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.InstructorAssignments)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.UserAssignments)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.TrainerId, e.UserId })
                    .HasDatabaseName("IX_UserInstructors_TrainerId_UserId")
                    .HasFilter("[IsDeleted] = 0 AND [IsActive] = 1 AND [EndDate] IS NULL");
            });

            // Configure UserType
            modelBuilder.Entity<UserType>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Name).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.ToTable("UserTypes");
            });

            // Configure UserUserType (many-to-many: User <-> UserType)
            modelBuilder.Entity<UserUserType>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserUserTypes)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.UserType)
                    .WithMany(ut => ut.UserUserTypes)
                    .HasForeignKey(e => e.UserTypeId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.UserTypeId }).IsUnique();
                entity.HasIndex(e => new { e.UserTypeId, e.UserId })
                    .HasDatabaseName("IX_UserUserTypes_UserTypeId_UserId")
                    .HasFilter("[IsDeleted] = 0");
                entity.ToTable("UserUserTypes");
            });

            // User <-> AppRole (Roles): explicit UserRoles junction table
            modelBuilder.Entity<UserRole>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserRoles)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Role)
                    .WithMany(r => r.UserRoles)
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.RoleId })
                    .IsUnique()
                    .HasDatabaseName("IX_UserRoles_UserId_RoleId")
                    .HasFilter(null);
                entity.HasIndex(e => new { e.RoleId, e.UserId })
                    .HasDatabaseName("IX_UserRoles_RoleId_UserId")
                    .HasFilter("[IsDeleted] = 0");
                entity.ToTable("UserRoles");
            });

            // Configure TrainerFeedback
            modelBuilder.Entity<TrainerFeedback>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("TrainerFeedbacks");
                entity.Property(e => e.Rating).IsRequired();
                entity.Property(e => e.Rating).HasAnnotation("CheckConstraint", "Rating >= 1 AND Rating <= 5");
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.Feedbacks)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Feedbacks)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure TrainerSpecialization
            modelBuilder.Entity<TrainerSpecialization>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SpecializationName).IsRequired().HasMaxLength(200);
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.Specializations)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("TrainerSpecializations");
            });

            // Configure TrainerCertification
            modelBuilder.Entity<TrainerCertification>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CertificateName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.IssuedBy).HasMaxLength(200);
                entity.Property(e => e.IssueDate).HasColumnType("date");
                entity.Property(e => e.ExpiryDate).HasColumnType("date");
                entity.HasOne(e => e.Trainer)
                    .WithMany(i => i.Certifications)
                    .HasForeignKey(e => e.TrainerId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("TrainerCertifications");
            });

            // Configure BodyMetricsLog (history; latest snapshot is in UserDetails)
            modelBuilder.Entity<BodyMetricsLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.WeightKg).HasPrecision(10, 2);
                entity.Property(e => e.HeightCm).HasPrecision(10, 2);
                entity.Property(e => e.BodyFatPct).HasPrecision(5, 2);
                entity.Property(e => e.MuscleMassKg).HasPrecision(10, 2);
                entity.Property(e => e.SkeletalMuscleMassKg).HasPrecision(10, 2);
                entity.Property(e => e.FatFreeMassKg).HasPrecision(10, 2);
                entity.Property(e => e.VisceralFatValue).HasPrecision(10, 2);
                entity.Property(e => e.VisceralFatUnit).HasMaxLength(20);
                entity.Property(e => e.BicepsCm).HasPrecision(10, 2);
                entity.Property(e => e.LeftBicepsCm).HasPrecision(10, 2);
                entity.Property(e => e.RightBicepsCm).HasPrecision(10, 2);
                entity.Property(e => e.CalvesCm).HasPrecision(10, 2);
                entity.Property(e => e.LeftCalfCm).HasPrecision(10, 2);
                entity.Property(e => e.RightCalfCm).HasPrecision(10, 2);
                entity.Property(e => e.ChestCm).HasPrecision(10, 2);
                entity.Property(e => e.ForearmsCm).HasPrecision(10, 2);
                entity.Property(e => e.LeftForearmCm).HasPrecision(10, 2);
                entity.Property(e => e.RightForearmCm).HasPrecision(10, 2);
                entity.Property(e => e.HipsCm).HasPrecision(10, 2);
                entity.Property(e => e.NeckCm).HasPrecision(10, 2);
                entity.Property(e => e.ShouldersCm).HasPrecision(10, 2);
                entity.Property(e => e.ThighsCm).HasPrecision(10, 2);
                entity.Property(e => e.LeftThighCm).HasPrecision(10, 2);
                entity.Property(e => e.RightThighCm).HasPrecision(10, 2);
                entity.Property(e => e.WaistCm).HasPrecision(10, 2);
                entity.Property(e => e.MeasurementSource).HasMaxLength(40);
                entity.Property(e => e.DeviceName).HasMaxLength(120);
                entity.Property(e => e.MeasurementNotes).HasMaxLength(1000);
                entity.Property(e => e.ClientRequestId).HasMaxLength(64);
                entity.Property(e => e.SourceRecordId).HasMaxLength(80);
                entity.Property(e => e.OriginalUnit).HasMaxLength(20);
                entity.Property(e => e.MeasurementType).HasMaxLength(40);
                entity.Property(e => e.MeasurementDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(e => e.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.MeasurementDate, e.CreatedDate });
                entity.HasIndex(e => new { e.UserId, e.ClientRequestId })
                    .IsUnique()
                    .HasFilter("[ClientRequestId] IS NOT NULL AND [IsDeleted] = 0");
                entity.HasIndex(e => new { e.UserId, e.SourceRecordId })
                    .IsUnique()
                    .HasFilter("[SourceRecordId] IS NOT NULL AND [IsDeleted] = 0");
                entity.ToTable("BodyMetricsLogs");
            });

            // Configure AttendanceLog
            modelBuilder.Entity<AttendanceLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CheckInTime).IsRequired();
                entity.Property(e => e.AttendanceDate).IsRequired();
                entity.Property(e => e.ExceptionReason).HasMaxLength(250);
                entity.Property(e => e.CorrectionAuditNote).HasMaxLength(1000);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.AttendanceLogs)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.LoggedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.LoggedByUserId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasIndex(e => e.AttendanceDate);
                entity.HasOne(e => e.Branch)
                    .WithMany()
                    .HasForeignKey(e => e.BranchId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.BranchId);
                entity.HasIndex(e => new { e.UserId, e.AttendanceDate })
                    .IsUnique()
                    .HasFilter("[UserId] IS NOT NULL AND [IsDeleted] = 0");
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("AuditLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Entity).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => new { e.Entity, e.CreatedAt });
                entity.HasIndex(e => e.UserId);
            });

            // Configure UserBodyImage
            modelBuilder.Entity<UserBodyImage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ImageUrl).IsRequired();
                entity.Property(e => e.ImageType).IsRequired().HasMaxLength(32);
                entity.Property(e => e.ImageDate).IsRequired();
                entity.Property(e => e.WeightKg).HasPrecision(10, 2);
                entity.Property(e => e.BodyFatPercent).HasPrecision(5, 2);
                entity.Property(e => e.PhotoSetKey).HasMaxLength(64);
                entity.Property(e => e.ClientRequestId).HasMaxLength(64);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.BodyImages)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.UserId, e.ClientRequestId })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0 AND [ClientRequestId] IS NOT NULL")
                    .HasDatabaseName("IX_UserBodyImages_UserClientRequest");
                entity.HasIndex(e => new { e.UserId, e.PhotoSetKey, e.ImageType })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0 AND [PhotoSetKey] IS NOT NULL")
                    .HasDatabaseName("IX_UserBodyImages_UserSetAngle");
            });

            modelBuilder.Entity<MemberWorkoutCheckpoint>(entity =>
            {
                entity.ToTable("MemberWorkoutCheckpoints");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
                entity.Property(e => e.ScheduledDate).HasColumnType("date");
                entity.Property(e => e.RecordedDate).HasColumnType("date");
                entity.Property(e => e.PhotoSetKey).HasMaxLength(64);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.Property(e => e.SkipReason).HasMaxLength(500);
                entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MemberWorkoutCycle).WithMany().HasForeignKey(e => e.MemberWorkoutCycleId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.BodyMetricsLog).WithMany().HasForeignKey(e => e.BodyMetricsLogId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.MemberWorkoutCycleId, e.DayNumber })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0")
                    .HasDatabaseName("IX_MemberWorkoutCheckpoints_CycleDay");
            });

            modelBuilder.Entity<TrainerMemberAssessment>(entity =>
            {
                entity.ToTable("TrainerMemberAssessments");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AssessmentDate).HasColumnType("date");
                entity.Property(e => e.NextAssessmentDate).HasColumnType("date");
                entity.Property(e => e.ProgressObservations).HasMaxLength(2000);
                entity.Property(e => e.TechniqueObservations).HasMaxLength(2000);
                entity.Property(e => e.StrengthEnduranceChanges).HasMaxLength(2000);
                entity.Property(e => e.WorkoutAdherence).HasMaxLength(2000);
                entity.Property(e => e.RecoveryFeedback).HasMaxLength(2000);
                entity.Property(e => e.MemberReportedConcerns).HasMaxLength(2000);
                entity.Property(e => e.NextProgramRecommendations).HasMaxLength(2000);
                entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.TrainerUser).WithMany().HasForeignKey(e => e.TrainerUserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MemberWorkoutCycle).WithMany().HasForeignKey(e => e.MemberWorkoutCycleId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.AssessmentDate });
            });

            modelBuilder.Entity<MemberSelfReport>(entity =>
            {
                entity.ToTable("MemberSelfReports");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PersonalNotes).HasMaxLength(1000);
                entity.Property(e => e.ClientRequestId).HasMaxLength(64);
                entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.UserId, e.ClientRequestId })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0 AND [ClientRequestId] IS NOT NULL")
                    .HasDatabaseName("IX_MemberSelfReports_UserClientRequest");
            });

            modelBuilder.Entity<TransformationReminderLog>(entity =>
            {
                entity.ToTable("TransformationReminderLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ReminderType).IsRequired().HasMaxLength(40);
                entity.Property(e => e.DedupKey).IsRequired().HasMaxLength(120);
                entity.Property(e => e.Channel).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(500);
                entity.Property(e => e.LocalDate).HasColumnType("date");
                entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.DedupKey)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0")
                    .HasDatabaseName("IX_TransformationReminderLogs_DedupKey");
            });

            // Configure MembershipPlan
            modelBuilder.Entity<MembershipPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PlanName).IsRequired().HasMaxLength(50);
                entity.Property(e => e.DurationDays).IsRequired();
                entity.Property(e => e.Price).HasPrecision(10, 2);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.MembershipPlans)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("membership_plans");
            });

            // Configure MembershipStatusLookup (allowed values: Active, Expired, Frozen, Cancelled, Pending)
            modelBuilder.Entity<MembershipStatusLookup>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
                entity.ToTable("membership_status");
            });

            // Configure UserMembership
            modelBuilder.Entity<UserMembership>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.StartDate).IsRequired();
                entity.Property(e => e.EndDate).IsRequired();
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(50);
                entity.Property(e => e.FreezeReason).HasMaxLength(500);
                entity.Property(e => e.AgreedPrice).HasPrecision(18, 2);
                entity.Property(e => e.AccessScope).HasMaxLength(32);
                entity.HasOne(e => e.SellingBranch).WithMany().HasForeignKey(e => e.SellingBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserMemberships)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Plan)
                    .WithMany(p => p.UserMemberships)
                    .HasForeignKey(e => e.PlanId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.EndDate);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.UserId)
                    .IsUnique()
                    .HasDatabaseName("IX_user_memberships_one_active_per_user")
                    .HasFilter("[IsDeleted] = 0 AND [Status] = N'Active'");
                entity.ToTable("user_memberships");
            });

            // Configure Payment
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Amount).HasPrecision(10, 2);
                entity.Property(e => e.PaymentDate).IsRequired();
                entity.Property(e => e.PaymentMode).IsRequired().HasConversion<string>();
                entity.Property(e => e.ReceiptNo).HasMaxLength(50);
                entity.HasIndex(e => e.ReceiptNo)
                    .IsUnique()
                    .HasFilter("[ReceiptNo] IS NOT NULL AND [IsDeleted] = 0");
                entity.HasOne(e => e.Membership)
                    .WithMany(m => m.Payments)
                    .HasForeignKey(e => e.MembershipId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.MembershipId);
                entity.HasIndex(e => e.PaymentDate);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Payments)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("payments");
            });

            modelBuilder.Entity<MembershipPayment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PaymentNumber).IsRequired().HasMaxLength(40);
                entity.HasIndex(e => e.PaymentNumber)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.InvoiceNumber).HasMaxLength(50);
                entity.Property(e => e.TotalAmount).HasPrecision(12, 2);
                entity.Property(e => e.PaidAmount).HasPrecision(12, 2);
                entity.Property(e => e.PendingAmount).HasPrecision(12, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.WaiverAmount).HasPrecision(12, 2);
                entity.Property(e => e.PaymentStatus).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.LastPaymentMethod).HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.Property(e => e.CouponCode).HasMaxLength(50);
                entity.Property(e => e.CouponDiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.OriginalAmount).HasPrecision(12, 2);
                entity.Property(e => e.FinalBillAmount).HasPrecision(12, 2);
                entity.Property(e => e.CouponDiscountValue).HasPrecision(12, 2);
                entity.Property(e => e.CouponDiscountType).HasConversion<string>().HasMaxLength(20);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.MembershipId)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.PaymentStatus);
                entity.HasIndex(e => e.NextDueDate);
                entity.HasIndex(e => e.SellingBranchId);
                entity.HasOne(e => e.SellingBranch).WithMany().HasForeignKey(e => e.SellingBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Membership)
                    .WithMany(m => m.MembershipPayments)
                    .HasForeignKey(e => e.MembershipId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Invoice)
                    .WithMany()
                    .HasForeignKey(e => e.InvoiceId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Organization)
                    .WithMany()
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("membership_payments");
            });

            modelBuilder.Entity<MembershipPaymentTransaction>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ReceiptNumber).IsRequired().HasMaxLength(40);
                entity.Property(e => e.TransactionAmount).HasPrecision(12, 2);
                entity.Property(e => e.RefundAmount).HasPrecision(12, 2);
                entity.Property(e => e.TransactionMethod).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.ReferenceNumber).HasMaxLength(120);
                entity.Property(e => e.Remarks).HasMaxLength(1000);
                entity.Property(e => e.VoidReason).HasMaxLength(500);
                entity.Property(e => e.RefundReason).HasMaxLength(500);
                entity.HasIndex(e => e.PaymentId);
                entity.HasIndex(e => e.TransactionDate);
                entity.HasIndex(e => e.ReceiptNumber).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.Status);
                entity.HasOne(e => e.Payment)
                    .WithMany(p => p.Transactions)
                    .HasForeignKey(e => e.PaymentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("membership_payment_transactions");
            });

            modelBuilder.Entity<OnlinePaymentOrder>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Gateway).IsRequired().HasMaxLength(40);
                entity.Property(e => e.GatewayOrderId).IsRequired().HasMaxLength(80);
                entity.Property(e => e.GatewayPaymentId).HasMaxLength(80);
                entity.Property(e => e.Amount).HasPrecision(12, 2);
                entity.Property(e => e.Currency).IsRequired().HasMaxLength(8);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
                entity.Property(e => e.CapturedAmount).HasPrecision(12, 2);
                entity.Property(e => e.StatusReason).HasMaxLength(300);
                entity.HasIndex(e => e.GatewayOrderId).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.GatewayPaymentId)
                    .IsUnique()
                    .HasFilter("[GatewayPaymentId] IS NOT NULL AND [IsDeleted] = 0");
                entity.HasIndex(e => new { e.Status, e.CreatedDate });
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.MembershipPaymentId);
                entity.HasOne(e => e.MembershipPayment)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipPaymentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("online_payment_orders");
            });

            modelBuilder.Entity<WaiveOffRequest>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RequestedAmount).HasPrecision(12, 2);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.RejectionReason).HasMaxLength(1000);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.MembershipPaymentId);
                entity.HasIndex(e => e.Status);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MembershipPayment)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipPaymentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("waive_off_requests");
            });

            modelBuilder.Entity<MembershipApprovalRequest>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.AdminRemarks).HasMaxLength(1000);
                entity.Property(e => e.ProposedChangesJson).HasMaxLength(4000);
                entity.Property(e => e.RequestType).IsRequired().HasConversion<string>().HasMaxLength(40);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.PreviousMembershipStatus).HasConversion<string>().HasMaxLength(50);
                entity.HasIndex(e => e.MembershipId);
                entity.HasIndex(e => e.MemberId);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.RequestedDate);
                entity.HasOne(e => e.Membership)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Member)
                    .WithMany()
                    .HasForeignKey(e => e.MemberId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.RequestedBy)
                    .WithMany()
                    .HasForeignKey(e => e.RequestedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("membership_approval_requests");
            });

            modelBuilder.Entity<MembershipAuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).IsRequired().HasConversion<string>().HasMaxLength(60);
                entity.Property(e => e.OldValue).HasMaxLength(4000);
                entity.Property(e => e.NewValue).HasMaxLength(4000);
                entity.Property(e => e.IPAddress).HasMaxLength(64);
                entity.Property(e => e.DeviceInfo).HasMaxLength(512);
                entity.HasIndex(e => e.MembershipId);
                entity.HasIndex(e => e.PerformedDate);
                entity.HasOne(e => e.Membership)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PerformedBy)
                    .WithMany()
                    .HasForeignKey(e => e.PerformedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("membership_audit_logs");
            });

            modelBuilder.Entity<FinancialAuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.EntityType).IsRequired().HasMaxLength(80);
                entity.Property(e => e.Action).IsRequired().HasMaxLength(80);
                entity.Property(e => e.DetailsJson).HasMaxLength(4000);
                entity.HasIndex(e => e.EntityType);
                entity.HasIndex(e => e.MembershipPaymentId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.CreatedDate);
                entity.ToTable("financial_audit_logs");
            });

            modelBuilder.Entity<WorkoutPlanAuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).HasConversion<string>().HasMaxLength(40);
                entity.Property(e => e.WorkoutPlanName).HasMaxLength(200);
                entity.Property(e => e.PerformedByUserName).HasMaxLength(200);
                entity.Property(e => e.ChangeDetails).HasMaxLength(4000);
                entity.Property(e => e.SnapshotJson).HasColumnType("nvarchar(max)");
                entity.Property(e => e.IPAddress).HasMaxLength(64);
                entity.Property(e => e.DeviceInfo).HasMaxLength(512);
                entity.HasIndex(e => e.WorkoutPlanId);
                entity.HasIndex(e => e.AssignedToUserId);
                entity.HasIndex(e => e.PerformedDate);
                entity.HasIndex(e => e.Action);
                entity.ToTable("workout_plan_audit_logs");
            });

            modelBuilder.Entity<GymSetting>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("GymSettings");
                entity.Property(e => e.GymName).HasMaxLength(200);
                entity.Property(e => e.GymLogoUrl).HasMaxLength(500);
                entity.Property(e => e.InvoiceLogoUrl).HasMaxLength(500);
                entity.Property(e => e.SmtpHost).HasMaxLength(255);
                entity.Property(e => e.SmtpUsername).HasMaxLength(255);
                entity.Property(e => e.EmailFromAddress).HasMaxLength(255);
                entity.Property(e => e.EmailFromDisplayName).HasMaxLength(255);
                entity.Property(e => e.SmsWebhookUrl).HasMaxLength(500);
                entity.Property(e => e.SmsSenderId).HasMaxLength(50);
                entity.Property(e => e.WhatsAppWebhookUrl).HasMaxLength(500);
                entity.Property(e => e.WhatsAppSenderId).HasMaxLength(50);
            });

            // Configure Invoice
            modelBuilder.Entity<Invoice>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.InvoiceNumber).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.InvoiceNumber)
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.Subtotal).HasPrecision(10, 2);
                entity.Property(e => e.TaxAmount).HasPrecision(10, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(10, 2);
                entity.Property(e => e.TotalAmount).HasPrecision(10, 2);
                entity.Property(e => e.Currency).HasMaxLength(10);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.Property(e => e.CouponCode).HasMaxLength(50);
                entity.Property(e => e.CouponDiscountAmount).HasPrecision(10, 2);
                entity.Property(e => e.BillingAddress).HasMaxLength(100);
                entity.Property(e => e.BillingCity).HasMaxLength(100);
                entity.Property(e => e.BillingState).HasMaxLength(100);
                entity.Property(e => e.BillingZip).HasMaxLength(20);
                entity.Property(e => e.BillingCountry).HasMaxLength(100);

                entity.HasOne(e => e.UserMembership)
                    .WithMany(um => um.Invoices)
                    .HasForeignKey(e => e.UserMembershipId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Payment)
                    .WithMany(p => p.Invoices)
                    .HasForeignKey(e => e.PaymentId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Invoices)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.ToTable("Invoices");
            });

            // Configure InvoiceItem
            modelBuilder.Entity<InvoiceItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Quantity).HasPrecision(10, 2);
                entity.Property(e => e.Unit).IsRequired().HasMaxLength(50);
                entity.Property(e => e.UnitPrice).HasPrecision(10, 2);
                entity.Property(e => e.Total).HasPrecision(10, 2);
                entity.Property(e => e.Notes).HasMaxLength(500);

                entity.HasOne(e => e.Invoice)
                    .WithMany(i => i.InvoiceItems)
                    .HasForeignKey(e => e.InvoiceId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.ToTable("InvoiceItems");
            });

            // Configure Notification
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Message).IsRequired();
                entity.Property(e => e.NotificationType).HasMaxLength(50);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Notifications)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("Notifications");
            });

            // Configure DietPlan
            modelBuilder.Entity<DietPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.PlanName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.GoalType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.CreatorType).HasMaxLength(50);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.DietPlans)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("DietPlans");
            });

            // Configure UserDietPlan
            modelBuilder.Entity<UserDietPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.StartDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserDietPlans)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.DietPlan)
                    .WithMany(d => d.UserDietPlans)
                    .HasForeignKey(e => e.DietPlanId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.AssignedByTrainer)
                    .WithMany(t => t.AssignedUserDietPlans)
                    .HasForeignKey(e => e.AssignedByTrainerId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("UserDietPlans");
            });

            // Configure DietMeal
            modelBuilder.Entity<DietMeal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MealName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.HasOne(e => e.DietPlan)
                    .WithMany(d => d.DietMeals)
                    .HasForeignKey(e => e.DietPlanId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("DietMeals");
            });

            // Configure DietMealItem
            modelBuilder.Entity<DietMealItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FoodName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Quantity).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ProteinGrams).HasPrecision(6, 2);
                entity.Property(e => e.CarbsGrams).HasPrecision(6, 2);
                entity.Property(e => e.FatsGrams).HasPrecision(6, 2);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.HasOne(e => e.DietMeal)
                    .WithMany(m => m.DietMealItems)
                    .HasForeignKey(e => e.DietMealId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("DietMealItems");
            });

            // Configure PersonalRecord
            modelBuilder.Entity<PersonalRecord>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MaxWeight).HasPrecision(10, 2);
                entity.Property(e => e.RecordDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany(u => u.PersonalRecords)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Exercise)
                    .WithMany(ex => ex.PersonalRecords)
                    .HasForeignKey(e => e.ExerciseId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("PersonalRecords");
            });

            // Configure UserGoal
            modelBuilder.Entity<UserGoal>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.GoalType).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
                entity.Property(e => e.TargetValue).HasPrecision(10, 2);
                entity.Property(e => e.CurrentValue).HasPrecision(10, 2);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserGoals)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("UserGoals");
            });

            // Configure MemberActivitySummary
            modelBuilder.Entity<MemberActivitySummary>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ComplianceScore).HasPrecision(5, 2);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("MemberActivitySummary");
            });

            // Configure Organization
            modelBuilder.Entity<Organization>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.OrganizationType).HasMaxLength(100);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.ToTable("Organizations");
            });

            // Configure Branch (belongs to Organization)
            modelBuilder.Entity<Branch>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.BranchName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.ContactNumber).HasMaxLength(50);
                entity.Property(e => e.Latitude).HasPrecision(12, 8);
                entity.Property(e => e.Longitude).HasPrecision(12, 8);
                entity.Property(e => e.Esp32DoorBaseUrl).HasMaxLength(500);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Branches)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("Branches");
            });

            modelBuilder.Entity<UserBranchAssignment>(entity =>
            {
                entity.ToTable("UserBranchAssignments");
                entity.HasIndex(e => new { e.UserId, e.BranchId })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
                entity.HasOne(e => e.User).WithMany(u => u.BranchAssignments).HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MembershipPlanBranchPrice>(entity =>
            {
                entity.ToTable("MembershipPlanBranchPrices");
                entity.Property(e => e.Price).HasPrecision(18, 2);
                entity.HasIndex(e => new { e.PlanId, e.BranchId })
                    .IsUnique()
                    .HasFilter("[IsDeleted] = 0");
                entity.HasOne(e => e.Plan).WithMany().HasForeignKey(e => e.PlanId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<UserMembershipAccessBranch>(entity =>
            {
                entity.ToTable("UserMembershipAccessBranches");
                entity.HasIndex(e => new { e.UserMembershipId, e.BranchId }).IsUnique();
                entity.HasOne(e => e.UserMembership).WithMany(m => m.AccessBranches).HasForeignKey(e => e.UserMembershipId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MembershipBillingPeriod>(entity =>
            {
                entity.ToTable("MembershipBillingPeriods");
                entity.Property(e => e.AgreedPrice).HasPrecision(18, 2);
                entity.Property(e => e.FeeType).HasMaxLength(32);
                entity.HasOne(e => e.UserMembership).WithMany().HasForeignKey(e => e.UserMembershipId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.MembershipPayment).WithMany().HasForeignKey(e => e.MembershipPaymentId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.SellingBranch).WithMany().HasForeignKey(e => e.SellingBranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MemberBranchTransfer>(entity =>
            {
                entity.ToTable("MemberBranchTransfers");
                entity.Property(e => e.Reason).HasMaxLength(500);
                entity.Property(e => e.AccessDecision).HasMaxLength(32);
                entity.Property(e => e.FinancialDecision).HasMaxLength(32);
                entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FromBranch).WithMany().HasForeignKey(e => e.FromBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ToBranch).WithMany().HasForeignKey(e => e.ToBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ActingUser).WithMany().HasForeignKey(e => e.ActingUserId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GymQrCode>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.QrToken).IsRequired().HasMaxLength(64);
                entity.HasIndex(e => e.QrToken).IsUnique();
                entity.Property(e => e.ExpiryDate).IsRequired();
                entity.HasOne(e => e.Branch)
                    .WithMany(b => b.GymQrCodes)
                    .HasForeignKey(e => e.BranchId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.BranchId, e.IsActive });
                entity.ToTable("GymQrCodes");
            });

            // Configure Message
            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MessageText).IsRequired();
                entity.Property(e => e.SentDate).IsRequired();
                entity.HasOne(e => e.Sender)
                    .WithMany(u => u.MessagesSent)
                    .HasForeignKey(e => e.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Receiver)
                    .WithMany(u => u.MessagesReceived)
                    .HasForeignKey(e => e.ReceiverId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("Messages");
            });

            // Configure Announcement
            modelBuilder.Entity<Announcement>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).HasMaxLength(200);
                entity.Property(e => e.CreatedDate).IsRequired();
                entity.Property(e => e.AudienceScope).IsRequired().HasMaxLength(32);
                entity.HasOne(e => e.Branch)
                    .WithMany(b => b.Announcements)
                    .HasForeignKey(e => e.BranchId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Organization)
                    .WithMany(o => o.Announcements)
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("Announcements");
            });

            // Configure UserSupplement
            modelBuilder.Entity<UserSupplement>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SupplementName).HasMaxLength(200);
                entity.Property(e => e.Dosage).HasMaxLength(100);
                entity.Property(e => e.Frequency).HasMaxLength(100);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserSupplements)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("UserSupplements");
            });

            // Configure UserMedicalLog
            modelBuilder.Entity<UserMedicalLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ConditionName).HasMaxLength(200);
                entity.Property(e => e.Severity).HasMaxLength(100);
                entity.Property(e => e.ReportedDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserMedicalLogs)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("UserMedicalLogs");
            });

            // Configure UserAchievement
            modelBuilder.Entity<UserAchievement>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AchievementType).HasMaxLength(100);
                entity.Property(e => e.AchievementDate).IsRequired();
                entity.HasOne(e => e.User)
                    .WithMany(u => u.UserAchievements)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("UserAchievements");
            });

            // Device management & session security
            modelBuilder.Entity<UserDevice>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.DeviceUniqueId).IsRequired().HasMaxLength(128);
                entity.Property(e => e.DeviceName).HasMaxLength(128);
                entity.Property(e => e.DeviceModel).HasMaxLength(128);
                entity.Property(e => e.Platform).HasMaxLength(64);
                entity.Property(e => e.OsVersion).HasMaxLength(64);
                entity.Property(e => e.AppVersion).HasMaxLength(32);
                entity.Property(e => e.FirebaseUid).HasMaxLength(128);
                entity.Property(e => e.FcmToken).HasMaxLength(512);
                entity.Property(e => e.FcmTokenUpdatedAt);
                entity.HasIndex(e => new { e.UserId, e.DeviceUniqueId }).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.UserId);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("UserDevices");
            });

            modelBuilder.Entity<UserSession>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SessionId).IsRequired().HasMaxLength(100);
                entity.Property(e => e.JwtTokenHash).IsRequired().HasMaxLength(128);
                entity.Property(e => e.RefreshTokenHash).IsRequired().HasMaxLength(128);
                entity.HasIndex(e => e.SessionId).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.HasIndex(e => e.RefreshTokenHash);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.DeviceId);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Device)
                    .WithMany(d => d.Sessions)
                    .HasForeignKey(e => e.DeviceId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("UserSessions");
            });

            modelBuilder.Entity<LoginHistoryEntry>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.LoginStatus).IsRequired().HasMaxLength(32);
                entity.Property(e => e.Platform).HasMaxLength(64);
                entity.Property(e => e.AppVersion).HasMaxLength(32);
                entity.Property(e => e.IPAddress).HasMaxLength(64);
                entity.Property(e => e.Location).HasMaxLength(256);
                entity.Property(e => e.FailureReason).HasMaxLength(255);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.LoginDate);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Device)
                    .WithMany(d => d.LoginHistory)
                    .HasForeignKey(e => e.DeviceId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("LoginHistory");
            });

            // LoginActivity (auth audit)
            modelBuilder.Entity<LoginActivity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.IPAddress).HasMaxLength(50);
                entity.Property(e => e.DeviceInfo).HasMaxLength(255);
                entity.Property(e => e.Status).HasMaxLength(20);
                entity.Property(e => e.FailureReason).HasMaxLength(255);
                entity.Property(e => e.SessionId).HasMaxLength(100);
                entity.Property(e => e.LoginTime).IsRequired();
                entity.HasIndex(e => e.AuthUserId);
                entity.HasIndex(e => e.LoginTime);
                entity.HasIndex(e => e.SessionId);
                entity.HasOne(e => e.AuthUser)
                    .WithMany(a => a.LoginActivities)
                    .HasForeignKey(e => e.AuthUserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.LoginActivities)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("LoginActivity");
            });

            // Configure AuthUser (single auth table for all roles)
            modelBuilder.Entity<AuthUser>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
                entity.HasIndex(e => e.Email).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.Theme).IsRequired().HasMaxLength(5).HasDefaultValue("dark");
                entity.Property(e => e.RefreshToken);
                entity.Property(e => e.RefreshTokenExpiry);
                entity.Property(e => e.PreviousRefreshTokenHash).HasMaxLength(128);
                entity.Property(e => e.RefreshTokenCompromisedAt);
                entity.Property(e => e.FailedLoginAttempts);
                entity.Property(e => e.LockoutEnd);
                entity.Property(e => e.PasswordResetTokenHash).HasMaxLength(128);
                entity.Property(e => e.PasswordResetExpiry);
                entity.HasOne(e => e.User)
                    .WithOne(u => u.AuthUser)
                    .HasForeignKey<AuthUser>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.Email)
                    .HasDatabaseName("IX_AuthUsers_Email")
                    .HasFilter("[IsDeleted] = 0");
                entity.ToTable("AuthUsers");
            });

            modelBuilder.Entity<AuthUser>().HasQueryFilter(e => !e.IsDeleted);

            // Soft delete query filter
            modelBuilder.Entity<User>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Member>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Staff>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Trainer>().HasQueryFilter(e => !e.IsDeleted);

            // Role & Permission (role_tbl, permissions, role_permissions)
            modelBuilder.Entity<AppRole>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Name).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.ToTable("Roles");
            });
            modelBuilder.Entity<Permission>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Code).IsUnique();
                entity.ToTable("Permissions");
            });
            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.Role)
                    .WithMany(r => r.RolePermissions)
                    .HasForeignKey(e => e.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Permission)
                    .WithMany(p => p.RolePermissions)
                    .HasForeignKey(e => e.PermissionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => new { e.RoleId, e.PermissionId }).IsUnique();
                entity.ToTable("RolePermissions");
            });

            modelBuilder.Entity<Exercise>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Warmup>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Stretch>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WorkoutPlanWarmup>().HasQueryFilter(e => !e.IsDeleted && e.Warmup != null && !e.Warmup.IsDeleted);
            modelBuilder.Entity<WorkoutPlanStretch>().HasQueryFilter(e => !e.IsDeleted && e.Stretch != null && !e.Stretch.IsDeleted);
            modelBuilder.Entity<WorkoutCategory>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WorkoutCategoryWarmup>().HasQueryFilter(e => !e.IsDeleted && e.Warmup != null && !e.Warmup.IsDeleted);
            modelBuilder.Entity<WorkoutCategoryStretch>().HasQueryFilter(e => !e.IsDeleted && e.Stretch != null && !e.Stretch.IsDeleted);
            modelBuilder.Entity<WorkoutPlanVersion>().HasQueryFilter(e => !e.IsDeleted);
            // Matching filters for dependents of User/Exercise so 10622 warnings are resolved
            modelBuilder.Entity<UserDetail>().HasQueryFilter(ud => ud.User != null && !ud.User.IsDeleted);
            modelBuilder.Entity<UserSchedule>().HasQueryFilter(us => !us.IsDeleted && us.User != null && !us.User.IsDeleted);
            modelBuilder.Entity<WorkoutPlanExercise>().HasQueryFilter(wpe => wpe.Exercise != null && !wpe.Exercise.IsDeleted);
            modelBuilder.Entity<WorkoutPlanDay>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WorkoutPlanWeek>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<ExerciseStep>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WorkoutSession>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MemberWorkoutCycle>().HasQueryFilter(e => !e.IsDeleted && e.User != null && !e.User.IsDeleted);
            modelBuilder.Entity<MemberInactivityFollowUp>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WorkoutPlan>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<BodyPart>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<BodyPartMuscle>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserInstructor>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<TrainerFeedback>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<TrainerSpecialization>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<TrainerCertification>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<BodyMetricsLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<AttendanceLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<GymQrCode>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<LoginActivity>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserDevice>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserSession>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<LoginHistoryEntry>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserBodyImage>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MemberWorkoutCheckpoint>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<TrainerMemberAssessment>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MemberSelfReport>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<TransformationReminderLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserHealthProfile>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserMedicalCondition>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserMedication>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserInjury>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserEmergencyContact>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<SupplementMaster>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MemberSupplement>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MembershipPlan>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserMembership>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Payment>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MembershipPayment>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MembershipPaymentTransaction>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<OnlinePaymentOrder>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<WaiveOffRequest>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MembershipApprovalRequest>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MembershipAuditLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<FinancialAuditLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Invoice>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<InvoiceItem>().HasQueryFilter(ii => ii.Invoice != null && !ii.Invoice.IsDeleted && !ii.IsDeleted);
            modelBuilder.Entity<AppRole>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Permission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RolePermission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserType>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserUserType>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserRole>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<DietPlan>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserDietPlan>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<UserBranchAssignment>().HasQueryFilter(e => !e.IsDeleted && e.User != null && !e.User.IsDeleted);
            modelBuilder.Entity<MembershipPlanBranchPrice>().HasQueryFilter(e => !e.IsDeleted);

            // Lead CRM (gym_leads, lead_followups, lead_trials)
            modelBuilder.Entity<GymLead>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("gym_leads");
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(200);
                entity.HasOne(e => e.InterestedBranch).WithMany().HasForeignKey(e => e.InterestedBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.InterestedBranchId);
                entity.Property(e => e.Phone).HasMaxLength(100);
                entity.Property(e => e.Email).HasMaxLength(256);
                entity.Property(e => e.Gender).HasMaxLength(32);
                entity.Property(e => e.Occupation).HasMaxLength(200);
                entity.Property(e => e.FitnessGoal).HasMaxLength(500);
                entity.Property(e => e.LeadSource).HasMaxLength(100);
                entity.Property(e => e.CustomLeadSource).HasMaxLength(150);
                entity.Property(e => e.ReferenceName).HasMaxLength(200);
                entity.Property(e => e.Notes).HasMaxLength(4000);
                entity.Property(e => e.Status)
                    .IsRequired()
                    .HasMaxLength(32)
                    .HasConversion<string>();
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.LeadSource);
                entity.HasIndex(e => e.CreatedDate);
                entity.HasIndex(e => e.NextFollowUpAt);
                entity.HasIndex(e => e.ConvertedMemberId);
                entity.HasOne(e => e.ConvertedMember)
                    .WithMany()
                    .HasForeignKey(e => e.ConvertedMemberId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Organization)
                    .WithMany()
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
            modelBuilder.Entity<LeadFollowup>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("lead_followups");
                entity.Property(e => e.Notes).IsRequired().HasMaxLength(4000);
                entity.Property(e => e.CallRemarks).HasMaxLength(2000);
                entity.HasIndex(e => e.GymLeadId);
                entity.HasIndex(e => e.NextFollowUpAt);
                entity.HasOne(e => e.GymLead)
                    .WithMany(l => l.Followups)
                    .HasForeignKey(e => e.GymLeadId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
            modelBuilder.Entity<LeadTrial>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("lead_trials");
                entity.Property(e => e.Feedback).HasMaxLength(4000);
                entity.HasIndex(e => e.GymLeadId);
                entity.HasIndex(e => e.AssignedTrainerId);
                entity.HasIndex(e => e.TrialDate);
                entity.HasOne(e => e.GymLead)
                    .WithMany(l => l.Trials)
                    .HasForeignKey(e => e.GymLeadId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.AssignedTrainer)
                    .WithMany()
                    .HasForeignKey(e => e.AssignedTrainerId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<GymLead>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<LeadFollowup>().HasQueryFilter(f => f.GymLead != null && !f.GymLead.IsDeleted && !f.IsDeleted);
            modelBuilder.Entity<LeadTrial>().HasQueryFilter(t => t.GymLead != null && !t.GymLead.IsDeleted && !t.IsDeleted);

            // -----------------------------------------------------------------
            // Gym Operations module (isolated; own tables under GymOps_* prefix)
            // -----------------------------------------------------------------
            modelBuilder.Entity<Equipment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Brand).HasMaxLength(100);
                entity.Property(e => e.SerialNumber).HasMaxLength(100);
                entity.Property(e => e.Location).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PurchaseCost).HasPrecision(18, 2);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.Category);
                entity.HasIndex(e => e.BranchId);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("GymOps_Equipment");
            });

            modelBuilder.Entity<MaintenanceLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PerformedBy).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.Cost).HasPrecision(18, 2);
                entity.HasOne(e => e.Equipment)
                    .WithMany(eq => eq.MaintenanceLogs)
                    .HasForeignKey(e => e.EquipmentId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.EquipmentId);
                entity.HasIndex(e => e.PerformedAt);
                entity.HasIndex(e => e.BranchId);
                entity.ToTable("GymOps_MaintenanceLogs");
            });

            modelBuilder.Entity<Expense>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Amount).HasPrecision(18, 2);
                entity.Property(e => e.PaymentStatus).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Vendor).HasMaxLength(200);
                entity.Property(e => e.ReceiptUrl).HasMaxLength(500);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.HasIndex(e => e.ExpenseDate);
                entity.HasIndex(e => e.Category);
                entity.HasIndex(e => e.BranchId);
                entity.ToTable("GymOps_Expenses");
            });

            modelBuilder.Entity<CleaningLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Area).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Shift).IsRequired().HasMaxLength(50);
                entity.Property(e => e.PerformedBy).HasMaxLength(150);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.HasIndex(e => e.LogDate);
                entity.HasIndex(e => e.BranchId);
                entity.ToTable("GymOps_CleaningLogs");
            });

            modelBuilder.Entity<CleaningTaskItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Label).IsRequired().HasMaxLength(200);
                entity.HasOne(e => e.CleaningLog)
                    .WithMany(l => l.Tasks)
                    .HasForeignKey(e => e.CleaningLogId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.ToTable("GymOps_CleaningTaskItems");
            });

            modelBuilder.Entity<Vendor>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
                entity.Property(e => e.ContactPerson).HasMaxLength(150);
                entity.Property(e => e.Phone).HasMaxLength(50);
                entity.Property(e => e.Email).HasMaxLength(255);
                entity.Property(e => e.Address).HasMaxLength(500);
                entity.Property(e => e.Rating).HasPrecision(3, 2);
                entity.Property(e => e.ContractStatus).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.HasIndex(e => e.Category);
                entity.HasIndex(e => e.ContractStatus);
                entity.ToTable("GymOps_Vendors");
            });

            modelBuilder.Entity<Equipment>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<MaintenanceLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<Expense>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<CleaningLog>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<CleaningTaskItem>().HasQueryFilter(t => !t.IsDeleted && t.CleaningLog != null && !t.CleaningLog.IsDeleted);
            modelBuilder.Entity<Vendor>().HasQueryFilter(e => !e.IsDeleted);

            modelBuilder.Entity<LockerTransfer>(entity =>
            {
                entity.ToTable("LockerMgmt_Transfers");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.HasIndex(e => e.LockerId);
                entity.HasIndex(e => e.EffectiveDate);
                entity.HasOne(e => e.Locker).WithMany().HasForeignKey(e => e.LockerId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FromBranch).WithMany().HasForeignKey(e => e.FromBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ToBranch).WithMany().HasForeignKey(e => e.ToBranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<EquipmentTransfer>(entity =>
            {
                entity.ToTable("GymOps_EquipmentTransfers");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.HasIndex(e => e.EquipmentId);
                entity.HasIndex(e => e.EffectiveDate);
                entity.HasOne(e => e.Equipment).WithMany().HasForeignKey(e => e.EquipmentId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FromBranch).WithMany().HasForeignKey(e => e.FromBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ToBranch).WithMany().HasForeignKey(e => e.ToBranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.BranchStock>(entity =>
            {
                entity.ToTable("Retail_BranchStocks");
                entity.Property(e => e.Quantity);
                entity.HasIndex(e => new { e.ProductId, e.BranchId }).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.BranchStock>()
                .HasQueryFilter(e => !e.IsDeleted && e.Product != null && !e.Product.IsDeleted);

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.StockTransfer>(entity =>
            {
                entity.ToTable("Retail_StockTransfers");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Reason).IsRequired().HasMaxLength(500);
                entity.HasIndex(e => e.ProductId);
                entity.HasIndex(e => e.EffectiveDate);
                entity.HasOne(e => e.Product).WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.FromBranch).WithMany().HasForeignKey(e => e.FromBranchId).OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.ToBranch).WithMany().HasForeignKey(e => e.ToBranchId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<BranchClosureRecord>(entity =>
            {
                entity.ToTable("BranchClosureRecords");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.HandlingPolicy).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.CountsSnapshot).IsRequired().HasMaxLength(2000);
                entity.HasIndex(e => e.BranchId);
                entity.HasOne(e => e.Branch).WithMany().HasForeignKey(e => e.BranchId).OnDelete(DeleteBehavior.Restrict);
            });

            // -----------------------------------------------------------------
            // Locker Management module (isolated; own tables under LockerMgmt_* prefix)
            // -----------------------------------------------------------------
            modelBuilder.Entity<Locker>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.LockerNumber).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Size).IsRequired().HasMaxLength(20);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(30);
                entity.Property(e => e.Location).HasMaxLength(150);
                entity.HasIndex(e => new { e.BranchId, e.LockerNumber }).IsUnique().HasFilter("[IsDeleted] = 0 AND [BranchId] IS NOT NULL");
                entity.HasIndex(e => e.LockerNumber).IsUnique().HasFilter("[IsDeleted] = 0 AND [BranchId] IS NULL");
                entity.HasIndex(e => e.BranchId);
                entity.HasIndex(e => e.Status);
                entity.HasQueryFilter(e => !e.IsDeleted);
                entity.ToTable("LockerMgmt_Lockers");
            });

            modelBuilder.Entity<LockerAssignment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MemberName).IsRequired().HasMaxLength(150);
                entity.HasOne(e => e.Locker)
                    .WithMany(l => l.Assignments)
                    .HasForeignKey(e => e.LockerId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(e => e.LockerId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.ExpiryDate);
                entity.HasIndex(e => e.BranchId);
                entity.ToTable("LockerMgmt_Assignments");
            });

            modelBuilder.Entity<LockerAccessLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.MemberName).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Action).IsRequired().HasMaxLength(10);
                entity.HasOne(e => e.Locker)
                    .WithMany(l => l.AccessLogs)
                    .HasForeignKey(e => e.LockerId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.LockerId);
                entity.HasIndex(e => e.AccessTime);
                entity.ToTable("LockerMgmt_AccessLogs");
            });

            modelBuilder.Entity<LockerMaintenance>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Issue).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
                entity.HasOne(e => e.Locker)
                    .WithMany(l => l.MaintenanceRecords)
                    .HasForeignKey(e => e.LockerId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.LockerId);
                entity.HasIndex(e => e.Status);
                entity.ToTable("LockerMgmt_Maintenance");
            });

            modelBuilder.Entity<Locker>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<LockerAssignment>().HasQueryFilter(e => !e.IsDeleted && e.Locker != null && !e.Locker.IsDeleted);
            modelBuilder.Entity<LockerAccessLog>().HasQueryFilter(e => !e.IsDeleted && e.Locker != null && !e.Locker.IsDeleted);
            modelBuilder.Entity<LockerMaintenance>().HasQueryFilter(e => !e.IsDeleted && e.Locker != null && !e.Locker.IsDeleted);

            // -----------------------------------------------------------------
            // Coupon / Promo Code module
            // -----------------------------------------------------------------
            modelBuilder.Entity<Coupon>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CouponCode).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.CouponCode).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.CouponName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.DiscountType).IsRequired().HasConversion<string>().HasMaxLength(20);
                entity.Property(e => e.DiscountValue).HasPrecision(12, 2);
                entity.Property(e => e.MinimumInvoiceAmount).HasPrecision(12, 2);
                entity.Property(e => e.MaximumDiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.ApplicableMembershipIds).HasMaxLength(2000);
                entity.Property(e => e.ApplicableBranchIds).HasMaxLength(2000);
                entity.Property(e => e.BranchScope).IsRequired().HasMaxLength(32).HasDefaultValue("AllBranches");
                entity.Property(e => e.ApplicableUserTypes).HasMaxLength(2000);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.ValidTo);
                entity.HasOne(e => e.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedByUserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne(e => e.Organization)
                    .WithMany()
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("Coupons");
            });

            modelBuilder.Entity<CouponUsage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.DiscountAmount).HasPrecision(12, 2);
                entity.HasIndex(e => new { e.CouponId, e.UserId });
                entity.HasIndex(e => e.MembershipPaymentId);
                entity.HasOne(e => e.Coupon)
                    .WithMany(c => c.Usages)
                    .HasForeignKey(e => e.CouponId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MembershipPayment)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipPaymentId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Invoice)
                    .WithMany()
                    .HasForeignKey(e => e.InvoiceId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("CouponUsages");
            });

            modelBuilder.Entity<Coupon>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<CouponUsage>().HasQueryFilter(e => !e.IsDeleted);

            modelBuilder.Entity<InvoiceCouponUsage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.OriginalAmount).HasPrecision(12, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.FinalAmount).HasPrecision(12, 2);
                entity.Property(e => e.UsageType).HasConversion<string>().HasMaxLength(30);
                entity.HasIndex(e => e.CouponId);
                entity.HasIndex(e => e.MembershipPaymentId);
                entity.HasIndex(e => e.UserId);
                entity.HasOne(e => e.Coupon)
                    .WithMany()
                    .HasForeignKey(e => e.CouponId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MembershipPayment)
                    .WithMany()
                    .HasForeignKey(e => e.MembershipPaymentId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Invoice)
                    .WithMany()
                    .HasForeignKey(e => e.InvoiceId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("invoice_coupon_usage");
            });

            modelBuilder.Entity<InvoiceCouponUsage>().HasQueryFilter(e => !e.IsDeleted);

            // -----------------------------------------------------------------
            // Retail / POS module (isolated; tables under Retail_* prefix)
            // -----------------------------------------------------------------
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.ProductCategory>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.HasIndex(e => e.Name);
                entity.HasOne(e => e.ParentCategory)
                    .WithMany(p => p.SubCategories)
                    .HasForeignKey(e => e.ParentCategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Organization>()
                    .WithMany()
                    .HasForeignKey(e => e.OrganizationId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("Retail_ProductCategories");
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.Product>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(2000);
                entity.Property(e => e.Sku).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.Sku).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.Barcode).HasMaxLength(100);
                entity.HasIndex(e => e.Barcode);
                entity.Property(e => e.Brand).HasMaxLength(150);
                entity.Property(e => e.Flavor).HasMaxLength(100);
                entity.Property(e => e.Size).HasMaxLength(50);
                entity.Property(e => e.Unit).HasMaxLength(50);
                entity.Property(e => e.BatchNumber).HasMaxLength(100);
                entity.Property(e => e.GstPercent).HasPrecision(5, 2);
                entity.Property(e => e.Mrp).HasPrecision(12, 2);
                entity.Property(e => e.PurchasePrice).HasPrecision(12, 2);
                entity.Property(e => e.SellingPrice).HasPrecision(12, 2);
                entity.Property(e => e.ImageUrl).HasMaxLength(500);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CategoryId);
                entity.HasIndex(e => e.ExpiryDate);
                entity.HasOne(e => e.Category)
                    .WithMany(c => c.Products)
                    .HasForeignKey(e => e.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("Retail_Products");
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.InventoryTransaction>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TransactionType).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.UnitPrice).HasPrecision(12, 2);
                entity.Property(e => e.ReferenceNumber).HasMaxLength(120);
                entity.Property(e => e.Notes).HasMaxLength(1000);
                entity.HasIndex(e => e.ProductId);
                entity.HasIndex(e => e.TransactionDate);
                entity.HasIndex(e => e.PosOrderId);
                entity.HasIndex(e => e.BranchId);
                entity.HasOne(e => e.Product)
                    .WithMany(p => p.InventoryTransactions)
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.PosOrder)
                    .WithMany(o => o.InventoryTransactions)
                    .HasForeignKey(e => e.PosOrderId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.ToTable("Retail_InventoryTransactions");
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.PosOrder>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.OrderNumber).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.OrderNumber).IsUnique().HasFilter("[IsDeleted] = 0");
                entity.Property(e => e.CustomerName).HasMaxLength(200);
                entity.Property(e => e.CustomerPhone).HasMaxLength(50);
                entity.Property(e => e.Subtotal).HasPrecision(12, 2);
                entity.Property(e => e.TaxAmount).HasPrecision(12, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.CouponDiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.CouponCode).HasMaxLength(50);
                entity.Property(e => e.TotalAmount).HasPrecision(12, 2);
                entity.Property(e => e.PaymentMethod).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.PaymentReference).HasMaxLength(120);
                entity.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(30);
                entity.Property(e => e.Notes).HasMaxLength(2000);
                entity.HasIndex(e => e.OrderDate);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CustomerUserId);
                entity.HasIndex(e => e.BranchId);
                entity.ToTable("Retail_PosOrders");
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.PosOrderItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ProductName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Sku).IsRequired().HasMaxLength(50);
                entity.Property(e => e.UnitPrice).HasPrecision(12, 2);
                entity.Property(e => e.GstPercent).HasPrecision(5, 2);
                entity.Property(e => e.DiscountAmount).HasPrecision(12, 2);
                entity.Property(e => e.Subtotal).HasPrecision(12, 2);
                entity.Property(e => e.TaxAmount).HasPrecision(12, 2);
                entity.Property(e => e.LineTotal).HasPrecision(12, 2);
                entity.HasIndex(e => e.OrderId);
                entity.HasIndex(e => e.ProductId);
                entity.HasOne(e => e.Order)
                    .WithMany(o => o.Items)
                    .HasForeignKey(e => e.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Product)
                    .WithMany()
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.ToTable("Retail_PosOrderItems");
            });

            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.ProductCategory>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.Product>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.InventoryTransaction>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.PosOrder>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<GymManagement.Domain.Entities.Retail.PosOrderItem>().HasQueryFilter(e => !e.IsDeleted);

            PersonalTrainingModelConfiguration.Apply(modelBuilder);

            modelBuilder.Entity<GymQrWorkoutSession>(entity =>
            {
                entity.ToTable("GymQrWorkoutSessions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Status).HasMaxLength(32).IsRequired();
                entity.Property(e => e.StartTimeUtc).HasColumnName("StartTimeUtc");
                entity.Property(e => e.EndTimeUtc).HasColumnName("EndTimeUtc");
                entity.Property(e => e.LastActivityAtUtc).HasColumnName("LastActivityAtUtc");
                entity.HasIndex(e => new { e.MemberUserId, e.BranchId, e.Status });
                entity.HasIndex(e => e.LastActivityAtUtc);
                entity.HasOne(e => e.Member)
                    .WithMany()
                    .HasForeignKey(e => e.MemberUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.Branch)
                    .WithMany()
                    .HasForeignKey(e => e.BranchId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<GymQrWorkoutLog>(entity =>
            {
                entity.ToTable("GymQrWorkoutLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.ExerciseName).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Weight).HasPrecision(12, 3);
                entity.HasOne(e => e.Session)
                    .WithMany(s => s.Logs)
                    .HasForeignKey(e => e.SessionId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.SessionId);
            });
        }

        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is BaseEntity && (e.State == EntityState.Added || e.State == EntityState.Modified));

            foreach (var entry in entries)
            {
                var entity = (BaseEntity)entry.Entity;
                
                if (entry.State == EntityState.Added)
                {
                    entity.CreatedDate = DateTime.UtcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entity.UpdatedDate = DateTime.UtcNow;
                }
            }
        }
    }
}

