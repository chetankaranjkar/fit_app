using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagement.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20270101180000_TransformationPhotosAndCheckpoints")]
    public partial class TransformationPhotosAndCheckpoints : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CheckpointDays",
                table: "WorkoutPlans",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoSetKey",
                table: "UserBodyImages",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BodyMetricsLogId",
                table: "UserBodyImages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MemberWorkoutCycleId",
                table: "UserBodyImages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MemberWorkoutCheckpointId",
                table: "UserBodyImages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClientRequestId",
                table: "UserBodyImages",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ImageType",
                table: "UserBodyImages",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "MemberWorkoutCheckpoints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    MemberWorkoutCycleId = table.Column<int>(type: "int", nullable: false),
                    DayNumber = table.Column<int>(type: "int", nullable: false),
                    ScheduledDate = table.Column<DateTime>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RecordedDate = table.Column<DateTime>(type: "date", nullable: true),
                    BodyMetricsLogId = table.Column<int>(type: "int", nullable: true),
                    PhotoSetKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SkipReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberWorkoutCheckpoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCheckpoints_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCheckpoints_MemberWorkoutCycles_MemberWorkoutCycleId",
                        column: x => x.MemberWorkoutCycleId,
                        principalTable: "MemberWorkoutCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MemberWorkoutCheckpoints_BodyMetricsLogs_BodyMetricsLogId",
                        column: x => x.BodyMetricsLogId,
                        principalTable: "BodyMetricsLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserBodyImages_UserClientRequest",
                table: "UserBodyImages",
                columns: new[] { "UserId", "ClientRequestId" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [ClientRequestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserBodyImages_UserSetAngle",
                table: "UserBodyImages",
                columns: new[] { "UserId", "PhotoSetKey", "ImageType" },
                unique: true,
                filter: "[IsDeleted] = 0 AND [PhotoSetKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCheckpoints_CycleDay",
                table: "MemberWorkoutCheckpoints",
                columns: new[] { "MemberWorkoutCycleId", "DayNumber" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCheckpoints_UserId",
                table: "MemberWorkoutCheckpoints",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberWorkoutCheckpoints_BodyMetricsLogId",
                table: "MemberWorkoutCheckpoints",
                column: "BodyMetricsLogId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "MemberWorkoutCheckpoints");
            migrationBuilder.DropIndex(name: "IX_UserBodyImages_UserClientRequest", table: "UserBodyImages");
            migrationBuilder.DropIndex(name: "IX_UserBodyImages_UserSetAngle", table: "UserBodyImages");
            migrationBuilder.DropColumn(name: "CheckpointDays", table: "WorkoutPlans");
            migrationBuilder.DropColumn(name: "PhotoSetKey", table: "UserBodyImages");
            migrationBuilder.DropColumn(name: "BodyMetricsLogId", table: "UserBodyImages");
            migrationBuilder.DropColumn(name: "MemberWorkoutCycleId", table: "UserBodyImages");
            migrationBuilder.DropColumn(name: "MemberWorkoutCheckpointId", table: "UserBodyImages");
            migrationBuilder.DropColumn(name: "ClientRequestId", table: "UserBodyImages");
            migrationBuilder.AlterColumn<string>(
                name: "ImageType",
                table: "UserBodyImages",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);
        }
    }
}
