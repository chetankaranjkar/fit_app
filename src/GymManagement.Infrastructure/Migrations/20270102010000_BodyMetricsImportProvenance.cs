using System;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymManagement.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20270102010000_BodyMetricsImportProvenance")]
    public partial class BodyMetricsImportProvenance : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SourceRecordId",
                table: "BodyMetricsLogs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalUnit",
                table: "BodyMetricsLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeasurementType",
                table: "BodyMetricsLogs",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ImportedAt",
                table: "BodyMetricsLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BodyMetricsLogs_UserId_SourceRecordId",
                table: "BodyMetricsLogs",
                columns: new[] { "UserId", "SourceRecordId" },
                unique: true,
                filter: "[SourceRecordId] IS NOT NULL AND [IsDeleted] = 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BodyMetricsLogs_UserId_SourceRecordId",
                table: "BodyMetricsLogs");

            migrationBuilder.DropColumn(name: "SourceRecordId", table: "BodyMetricsLogs");
            migrationBuilder.DropColumn(name: "OriginalUnit", table: "BodyMetricsLogs");
            migrationBuilder.DropColumn(name: "MeasurementType", table: "BodyMetricsLogs");
            migrationBuilder.DropColumn(name: "ImportedAt", table: "BodyMetricsLogs");
        }
    }
}
