using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagement.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20270101120000_ExtendBodyMetricsLogs")]
    public partial class ExtendBodyMetricsLogs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "WeightKg",
                table: "BodyMetricsLogs",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            AddDecimal(migrationBuilder, "SkeletalMuscleMassKg");
            AddDecimal(migrationBuilder, "FatFreeMassKg");
            AddDecimal(migrationBuilder, "VisceralFatValue");
            AddDecimal(migrationBuilder, "LeftBicepsCm");
            AddDecimal(migrationBuilder, "RightBicepsCm");
            AddDecimal(migrationBuilder, "LeftForearmCm");
            AddDecimal(migrationBuilder, "RightForearmCm");
            AddDecimal(migrationBuilder, "LeftThighCm");
            AddDecimal(migrationBuilder, "RightThighCm");
            AddDecimal(migrationBuilder, "LeftCalfCm");
            AddDecimal(migrationBuilder, "RightCalfCm");

            migrationBuilder.AddColumn<string>(
                name: "VisceralFatUnit",
                table: "BodyMetricsLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeasurementSource",
                table: "BodyMetricsLogs",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeviceName",
                table: "BodyMetricsLogs",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeasurementNotes",
                table: "BodyMetricsLogs",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClientRequestId",
                table: "BodyMetricsLogs",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordedByUserId",
                table: "BodyMetricsLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BodyMetricsLogs_UserId_MeasurementDate_CreatedDate",
                table: "BodyMetricsLogs",
                columns: new[] { "UserId", "MeasurementDate", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_BodyMetricsLogs_UserId_ClientRequestId",
                table: "BodyMetricsLogs",
                columns: new[] { "UserId", "ClientRequestId" },
                unique: true,
                filter: "[ClientRequestId] IS NOT NULL AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BodyMetricsLogs_RecordedByUserId",
                table: "BodyMetricsLogs",
                column: "RecordedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_BodyMetricsLogs_Users_RecordedByUserId",
                table: "BodyMetricsLogs",
                column: "RecordedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BodyMetricsLogs_Users_RecordedByUserId",
                table: "BodyMetricsLogs");

            migrationBuilder.DropIndex(name: "IX_BodyMetricsLogs_UserId_MeasurementDate_CreatedDate", table: "BodyMetricsLogs");
            migrationBuilder.DropIndex(name: "IX_BodyMetricsLogs_UserId_ClientRequestId", table: "BodyMetricsLogs");
            migrationBuilder.DropIndex(name: "IX_BodyMetricsLogs_RecordedByUserId", table: "BodyMetricsLogs");

            foreach (var column in new[]
            {
                "SkeletalMuscleMassKg", "FatFreeMassKg", "VisceralFatValue", "VisceralFatUnit",
                "LeftBicepsCm", "RightBicepsCm", "LeftForearmCm", "RightForearmCm",
                "LeftThighCm", "RightThighCm", "LeftCalfCm", "RightCalfCm",
                "MeasurementSource", "DeviceName", "MeasurementNotes", "ClientRequestId", "RecordedByUserId",
            })
            {
                migrationBuilder.DropColumn(name: column, table: "BodyMetricsLogs");
            }

            migrationBuilder.AlterColumn<decimal>(
                name: "WeightKg",
                table: "BodyMetricsLogs",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2,
                oldNullable: true);
        }

        private static void AddDecimal(MigrationBuilder migrationBuilder, string name)
        {
            migrationBuilder.AddColumn<decimal>(
                name: name,
                table: "BodyMetricsLogs",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);
        }
    }
}
