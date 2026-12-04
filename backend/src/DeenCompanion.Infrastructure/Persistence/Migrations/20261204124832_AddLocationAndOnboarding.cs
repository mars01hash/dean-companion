using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeenCompanion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationAndOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing users are back-filled with the documented default location:
            // Dhaka, Bangladesh (D-036). New rows always receive explicit values.
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OnboardingCompletedAtUtc",
                schema: "profile",
                table: "UserProfiles",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                schema: "profile",
                table: "UserPreferences",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 23.8103m);

            migrationBuilder.AddColumn<string>(
                name: "LocationName",
                schema: "profile",
                table: "UserPreferences",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Dhaka, Bangladesh");

            migrationBuilder.AddColumn<string>(
                name: "LocationSource",
                schema: "profile",
                table: "UserPreferences",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Default");

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                schema: "profile",
                table: "UserPreferences",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 90.4125m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserPreferences_Latitude",
                schema: "profile",
                table: "UserPreferences",
                sql: "[Latitude] BETWEEN -90 AND 90");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserPreferences_Longitude",
                schema: "profile",
                table: "UserPreferences",
                sql: "[Longitude] BETWEEN -180 AND 180");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UserPreferences_Latitude",
                schema: "profile",
                table: "UserPreferences");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserPreferences_Longitude",
                schema: "profile",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "OnboardingCompletedAtUtc",
                schema: "profile",
                table: "UserProfiles");

            migrationBuilder.DropColumn(
                name: "Latitude",
                schema: "profile",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "LocationName",
                schema: "profile",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "LocationSource",
                schema: "profile",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "Longitude",
                schema: "profile",
                table: "UserPreferences");
        }
    }
}
