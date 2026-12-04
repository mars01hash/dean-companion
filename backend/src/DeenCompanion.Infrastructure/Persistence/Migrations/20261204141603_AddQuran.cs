using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeenCompanion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuran : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "content");

            migrationBuilder.EnsureSchema(
                name: "quran");

            migrationBuilder.CreateTable(
                name: "ContentVersions",
                schema: "content",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SourceKey = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Edition = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Version = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Language = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    License = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LicenseUrl = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Attribution = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    SourceUrl = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UpdatesUrl = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DownloadUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReferenceScheme = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Checksum = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    SourceNotice = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReviewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ApprovedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ApprovalNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsFixture = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ImportedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuranBookmarks",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurahNumber = table.Column<int>(type: "int", nullable: false),
                    AyahNumber = table.Column<int>(type: "int", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranBookmarks", x => x.Id);
                    table.CheckConstraint("CK_QuranBookmarks_Ayah", "[AyahNumber] >= 1");
                    table.CheckConstraint("CK_QuranBookmarks_Surah", "[SurahNumber] BETWEEN 1 AND 114");
                    table.ForeignKey(
                        name: "FK_QuranBookmarks_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuranAyahs",
                schema: "quran",
                columns: table => new
                {
                    TextVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurahNumber = table.Column<int>(type: "int", nullable: false),
                    AyahNumber = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Bismillah = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranAyahs", x => new { x.TextVersionId, x.SurahNumber, x.AyahNumber });
                    table.CheckConstraint("CK_QuranAyahs_Ayah", "[AyahNumber] >= 1");
                    table.CheckConstraint("CK_QuranAyahs_Surah", "[SurahNumber] BETWEEN 1 AND 114");
                    table.ForeignKey(
                        name: "FK_QuranAyahs_ContentVersions_TextVersionId",
                        column: x => x.TextVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuranReadingSessions",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TextVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartSurah = table.Column<int>(type: "int", nullable: false),
                    StartAyah = table.Column<int>(type: "int", nullable: false),
                    EndSurah = table.Column<int>(type: "int", nullable: false),
                    EndAyah = table.Column<int>(type: "int", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastActivityAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranReadingSessions", x => x.Id);
                    table.CheckConstraint("CK_QuranReadingSessions_Duration", "[DurationSeconds] BETWEEN 0 AND 21600");
                    table.ForeignKey(
                        name: "FK_QuranReadingSessions_ContentVersions_TextVersionId",
                        column: x => x.TextVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuranReadingSessions_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuranSurahs",
                schema: "quran",
                columns: table => new
                {
                    TextVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    ArabicName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    TransliteratedName = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    EnglishName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AyahCount = table.Column<int>(type: "int", nullable: false),
                    RevelationType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RevelationOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranSurahs", x => new { x.TextVersionId, x.Number });
                    table.CheckConstraint("CK_QuranSurahs_AyahCount", "[AyahCount] >= 1");
                    table.CheckConstraint("CK_QuranSurahs_Number", "[Number] BETWEEN 1 AND 114");
                    table.ForeignKey(
                        name: "FK_QuranSurahs_ContentVersions_TextVersionId",
                        column: x => x.TextVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuranTranslations",
                schema: "quran",
                columns: table => new
                {
                    TranslationVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurahNumber = table.Column<int>(type: "int", nullable: false),
                    AyahNumber = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Footnotes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranTranslations", x => new { x.TranslationVersionId, x.SurahNumber, x.AyahNumber });
                    table.CheckConstraint("CK_QuranTranslations_Ayah", "[AyahNumber] >= 1");
                    table.CheckConstraint("CK_QuranTranslations_Surah", "[SurahNumber] BETWEEN 1 AND 114");
                    table.ForeignKey(
                        name: "FK_QuranTranslations_ContentVersions_TranslationVersionId",
                        column: x => x.TranslationVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContentVersions_ContentType_Language_IsActive",
                schema: "content",
                table: "ContentVersions",
                columns: new[] { "ContentType", "Language", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ContentVersions_SourceKey_Version",
                schema: "content",
                table: "ContentVersions",
                columns: new[] { "SourceKey", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuranBookmarks_UserId_SurahNumber_AyahNumber",
                schema: "quran",
                table: "QuranBookmarks",
                columns: new[] { "UserId", "SurahNumber", "AyahNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuranReadingSessions_TextVersionId",
                schema: "quran",
                table: "QuranReadingSessions",
                column: "TextVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranReadingSessions_UserId_LastActivityAtUtc",
                schema: "quran",
                table: "QuranReadingSessions",
                columns: new[] { "UserId", "LastActivityAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_QuranReadingSessions_UserId_LocalDate",
                schema: "quran",
                table: "QuranReadingSessions",
                columns: new[] { "UserId", "LocalDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuranAyahs",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranBookmarks",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranReadingSessions",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranSurahs",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranTranslations",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "ContentVersions",
                schema: "content");
        }
    }
}
