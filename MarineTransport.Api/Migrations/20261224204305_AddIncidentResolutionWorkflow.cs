using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarineTransport.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddIncidentResolutionWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CaptainResolutionDescription",
                table: "Incidents",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CaptainResolutionReportedAt",
                table: "Incidents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CaptainResolutionReportedById",
                table: "Incidents",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CaptainResolutionDescription",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "CaptainResolutionReportedAt",
                table: "Incidents");

            migrationBuilder.DropColumn(
                name: "CaptainResolutionReportedById",
                table: "Incidents");
        }
    }
}
