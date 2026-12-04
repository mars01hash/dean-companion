using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeenCompanion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "prayer");

            migrationBuilder.CreateTable(
                name: "PrayerConfigurations",
                schema: "prayer",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AsrMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    HighLatitudeRule = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FajrAdjustment = table.Column<int>(type: "int", nullable: false),
                    SunriseAdjustment = table.Column<int>(type: "int", nullable: false),
                    DhuhrAdjustment = table.Column<int>(type: "int", nullable: false),
                    AsrAdjustment = table.Column<int>(type: "int", nullable: false),
                    MaghribAdjustment = table.Column<int>(type: "int", nullable: false),
                    IshaAdjustment = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerConfigurations", x => x.UserId);
                    table.CheckConstraint("CK_PrayerConfigurations_AsrAdjustment", "[AsrAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_DhuhrAdjustment", "[DhuhrAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_FajrAdjustment", "[FajrAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_IshaAdjustment", "[IshaAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_MaghribAdjustment", "[MaghribAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_SunriseAdjustment", "[SunriseAdjustment] BETWEEN -30 AND 30");
                    table.CheckConstraint("CK_PrayerConfigurations_Version", "[Version] >= 1");
                    table.ForeignKey(
                        name: "FK_PrayerConfigurations_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrayerLogs",
                schema: "prayer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Prayer = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrayerLogs_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrayerTimes",
                schema: "prayer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FajrUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SunriseUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DhuhrUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AsrUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MaghribUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IshaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AsrMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    HighLatitudeRule = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FajrAdjustment = table.Column<int>(type: "int", nullable: false),
                    SunriseAdjustment = table.Column<int>(type: "int", nullable: false),
                    DhuhrAdjustment = table.Column<int>(type: "int", nullable: false),
                    AsrAdjustment = table.Column<int>(type: "int", nullable: false),
                    MaghribAdjustment = table.Column<int>(type: "int", nullable: false),
                    IshaAdjustment = table.Column<int>(type: "int", nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    TimeZoneId = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    ConfigurationVersion = table.Column<int>(type: "int", nullable: false),
                    Engine = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    GeneratedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerTimes", x => x.Id);
                    table.CheckConstraint("CK_PrayerTimes_Order", "[FajrUtc] < [SunriseUtc] AND [SunriseUtc] < [DhuhrUtc] AND [DhuhrUtc] < [AsrUtc] AND [AsrUtc] < [MaghribUtc] AND [MaghribUtc] < [IshaUtc]");
                    table.ForeignKey(
                        name: "FK_PrayerTimes_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrayerLogs_UserId_LocalDate_Prayer",
                schema: "prayer",
                table: "PrayerLogs",
                columns: new[] { "UserId", "LocalDate", "Prayer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrayerTimes_UserId_LocalDate",
                schema: "prayer",
                table: "PrayerTimes",
                columns: new[] { "UserId", "LocalDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrayerConfigurations",
                schema: "prayer");

            migrationBuilder.DropTable(
                name: "PrayerLogs",
                schema: "prayer");

            migrationBuilder.DropTable(
                name: "PrayerTimes",
                schema: "prayer");
        }
    }
}
