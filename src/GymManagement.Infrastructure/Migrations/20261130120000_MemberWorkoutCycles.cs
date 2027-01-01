using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagement.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261130120000_MemberWorkoutCycles")]
    public partial class MemberWorkoutCycles : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MemberWorkoutCycles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    WorkoutPlanId = table.Column<int>(type: "int", nullable: false),
                    CycleNumber = table.Column<int>(type: "int", nullable: false),
                    AnchorUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AnchorDate = table.Column<DateTime>(type: "date", nullable: false),
                    StartedByUserId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    PreviousCycleId = table.Column<int>(type: "int", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberWorkoutCycles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCycles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCycles_Users_StartedByUserId",
                        column: x => x.StartedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCycles_WorkoutPlans_WorkoutPlanId",
                        column: x => x.WorkoutPlanId,
                        principalTable: "WorkoutPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCycles_MemberWorkoutCycles_PreviousCycleId",
                        column: x => x.PreviousCycleId,
                        principalTable: "MemberWorkoutCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCycles_OneCurrent",
                table: "MemberWorkoutCycles",
                columns: new[] { "UserId", "WorkoutPlanId" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCycles_UserPlanAnchorDate",
                table: "MemberWorkoutCycles",
                columns: new[] { "UserId", "WorkoutPlanId", "AnchorDate" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCycles_StartedByUserId",
                table: "MemberWorkoutCycles",
                column: "StartedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCycles_WorkoutPlanId",
                table: "MemberWorkoutCycles",
                column: "WorkoutPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCycles_PreviousCycleId",
                table: "MemberWorkoutCycles",
                column: "PreviousCycleId");

            migrationBuilder.AddColumn<int>(
                name: "MemberWorkoutCycleId",
                table: "WorkoutSessions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutSessions_MemberWorkoutCycleId",
                table: "WorkoutSessions",
                column: "MemberWorkoutCycleId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkoutSessions_MemberWorkoutCycles_MemberWorkoutCycleId",
                table: "WorkoutSessions",
                column: "MemberWorkoutCycleId",
                principalTable: "MemberWorkoutCycles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkoutSessions_MemberWorkoutCycles_MemberWorkoutCycleId",
                table: "WorkoutSessions");
            migrationBuilder.DropIndex(
                name: "IX_WorkoutSessions_MemberWorkoutCycleId",
                table: "WorkoutSessions");
            migrationBuilder.DropColumn(
                name: "MemberWorkoutCycleId",
                table: "WorkoutSessions");
            migrationBuilder.DropTable(name: "MemberWorkoutCycles");
        }
    }
}
