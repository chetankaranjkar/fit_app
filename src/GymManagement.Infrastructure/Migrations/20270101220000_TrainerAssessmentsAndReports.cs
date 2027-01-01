using System;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagement.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20270101220000_TrainerAssessmentsAndReports")]
    public partial class TrainerAssessmentsAndReports : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PreferredUtcOffsetMinutes",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TrainerMemberAssessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TrainerUserId = table.Column<int>(type: "int", nullable: false),
                    MemberWorkoutCycleId = table.Column<int>(type: "int", nullable: true),
                    AssessmentDate = table.Column<DateTime>(type: "date", nullable: false),
                    ProgressObservations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    TechniqueObservations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StrengthEnduranceChanges = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WorkoutAdherence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RecoveryFeedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MemberReportedConcerns = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NextProgramRecommendations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NextAssessmentDate = table.Column<DateTime>(type: "date", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainerMemberAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrainerMemberAssessments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TrainerMemberAssessments_Users_TrainerUserId",
                        column: x => x.TrainerUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TrainerMemberAssessments_MemberWorkoutCycles_MemberWorkoutCycleId",
                        column: x => x.MemberWorkoutCycleId,
                        principalTable: "MemberWorkoutCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MemberSelfReports",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EnergyLevel = table.Column<int>(type: "int", nullable: true),
                    SleepQuality = table.Column<int>(type: "int", nullable: true),
                    MuscleSoreness = table.Column<int>(type: "int", nullable: true),
                    WorkoutDifficulty = table.Column<int>(type: "int", nullable: true),
                    Recovery = table.Column<int>(type: "int", nullable: true),
                    PersonalNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ClientRequestId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberSelfReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberSelfReports_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransformationReminderLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ReminderType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DedupKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LocalDate = table.Column<DateTime>(type: "date", nullable: false),
                    UtcOffsetMinutes = table.Column<int>(type: "int", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransformationReminderLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransformationReminderLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TrainerMemberAssessments_UserId_AssessmentDate",
                table: "TrainerMemberAssessments",
                columns: new[] { "UserId", "AssessmentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TrainerMemberAssessments_TrainerUserId",
                table: "TrainerMemberAssessments",
                column: "TrainerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainerMemberAssessments_MemberWorkoutCycleId",
                table: "TrainerMemberAssessments",
                column: "MemberWorkoutCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberSelfReports_UserId",
                table: "MemberSelfReports",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberSelfReports_UserClientRequest",
                table: "MemberSelfReports",
                columns: new[] { "UserId", "ClientRequestId" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [ClientRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationReminderLogs_UserId",
                table: "TransformationReminderLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TransformationReminderLogs_DedupKey",
                table: "TransformationReminderLogs",
                column: "DedupKey",
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "TrainerMemberAssessments");
            migrationBuilder.DropTable(name: "MemberSelfReports");
            migrationBuilder.DropTable(name: "TransformationReminderLogs");
            migrationBuilder.DropColumn(name: "PreferredUtcOffsetMinutes", table: "Users");
        }
    }
}
