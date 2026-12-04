using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeenCompanion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuranQuiz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "QuizAttemptId",
                schema: "tasks",
                table: "TaskVerifications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QuizCorrect",
                schema: "tasks",
                table: "TaskVerifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QuizScored",
                schema: "tasks",
                table: "TaskVerifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReadingRecorded",
                schema: "tasks",
                table: "TaskVerifications",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SelfReportedReading",
                schema: "tasks",
                table: "TaskVerifications",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentReference",
                schema: "tasks",
                table: "DailyTasks",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuranQuizAttempts",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DailyTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Surah = table.Column<int>(type: "int", nullable: false),
                    AyahFrom = table.Column<int>(type: "int", nullable: false),
                    AyahTo = table.Column<int>(type: "int", nullable: false),
                    Language = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    TextVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TranslationVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeneratorVersion = table.Column<int>(type: "int", nullable: false),
                    ScoringVersionUsed = table.Column<int>(type: "int", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CorrectCount = table.Column<int>(type: "int", nullable: true),
                    ScoredCount = table.Column<int>(type: "int", nullable: true),
                    SelfReportedReading = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranQuizAttempts", x => x.Id);
                    table.CheckConstraint("CK_QuranQuizAttempts_Range", "[Surah] BETWEEN 1 AND 114 AND [AyahFrom] >= 1 AND [AyahTo] >= [AyahFrom] AND [AyahTo] - [AyahFrom] < 10");
                    table.CheckConstraint("CK_QuranQuizAttempts_Score", "[CorrectCount] IS NULL OR ([CorrectCount] >= 0 AND [CorrectCount] <= [ScoredCount])");
                    table.ForeignKey(
                        name: "FK_QuranQuizAttempts_ContentVersions_TextVersionId",
                        column: x => x.TextVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuranQuizAttempts_ContentVersions_TranslationVersionId",
                        column: x => x.TranslationVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuranQuizAttempts_DailyTasks_DailyTaskId",
                        column: x => x.DailyTaskId,
                        principalSchema: "tasks",
                        principalTable: "DailyTasks",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_QuranQuizAttempts_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuranQuizQuestions",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Provenance = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Surah = table.Column<int>(type: "int", nullable: false),
                    AyahFrom = table.Column<int>(type: "int", nullable: false),
                    AyahTo = table.Column<int>(type: "int", nullable: false),
                    TextVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TranslationVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Language = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    PromptKey = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: true),
                    PromptText = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    ReferenceAnswer = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SourceKey = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    SourceVersion = table.Column<int>(type: "int", nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranQuizQuestions", x => x.Id);
                    table.CheckConstraint("CK_QuranQuizQuestions_Approval", "NOT ([Status] = 'Approved' AND [ReviewedBy] IS NULL)");
                    table.CheckConstraint("CK_QuranQuizQuestions_Range", "[Surah] BETWEEN 1 AND 114 AND [AyahFrom] >= 1 AND [AyahTo] >= [AyahFrom]");
                    table.ForeignKey(
                        name: "FK_QuranQuizQuestions_ContentVersions_TextVersionId",
                        column: x => x.TextVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuranQuizQuestions_ContentVersions_TranslationVersionId",
                        column: x => x.TranslationVersionId,
                        principalSchema: "content",
                        principalTable: "ContentVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuranQuizAnswers",
                schema: "quran",
                columns: table => new
                {
                    AttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    SelectedOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TextAnswer = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: true),
                    SelfAssessment = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    AnsweredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranQuizAnswers", x => new { x.AttemptId, x.QuestionId });
                    table.ForeignKey(
                        name: "FK_QuranQuizAnswers_QuranQuizAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalSchema: "quran",
                        principalTable: "QuranQuizAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuranQuizAnswers_QuranQuizQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalSchema: "quran",
                        principalTable: "QuranQuizQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuranQuizOptions",
                schema: "quran",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SourceSurah = table.Column<int>(type: "int", nullable: true),
                    SourceAyah = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuranQuizOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuranQuizOptions_QuranQuizQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalSchema: "quran",
                        principalTable: "QuranQuizQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAnswers_AttemptId_Position",
                schema: "quran",
                table: "QuranQuizAnswers",
                columns: new[] { "AttemptId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAnswers_QuestionId",
                schema: "quran",
                table: "QuranQuizAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAttempts_DailyTaskId",
                schema: "quran",
                table: "QuranQuizAttempts",
                column: "DailyTaskId",
                unique: true,
                filter: "[DailyTaskId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAttempts_TextVersionId",
                schema: "quran",
                table: "QuranQuizAttempts",
                column: "TextVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAttempts_TranslationVersionId",
                schema: "quran",
                table: "QuranQuizAttempts",
                column: "TranslationVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizAttempts_UserId_CreatedAtUtc",
                schema: "quran",
                table: "QuranQuizAttempts",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizOptions_QuestionId_Position",
                schema: "quran",
                table: "QuranQuizOptions",
                columns: new[] { "QuestionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizQuestions_Provenance_Status_Surah_Language",
                schema: "quran",
                table: "QuranQuizQuestions",
                columns: new[] { "Provenance", "Status", "Surah", "Language" });

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizQuestions_TextVersionId",
                schema: "quran",
                table: "QuranQuizQuestions",
                column: "TextVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuranQuizQuestions_TranslationVersionId",
                schema: "quran",
                table: "QuranQuizQuestions",
                column: "TranslationVersionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuranQuizAnswers",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranQuizOptions",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranQuizAttempts",
                schema: "quran");

            migrationBuilder.DropTable(
                name: "QuranQuizQuestions",
                schema: "quran");

            migrationBuilder.DropColumn(
                name: "QuizAttemptId",
                schema: "tasks",
                table: "TaskVerifications");

            migrationBuilder.DropColumn(
                name: "QuizCorrect",
                schema: "tasks",
                table: "TaskVerifications");

            migrationBuilder.DropColumn(
                name: "QuizScored",
                schema: "tasks",
                table: "TaskVerifications");

            migrationBuilder.DropColumn(
                name: "ReadingRecorded",
                schema: "tasks",
                table: "TaskVerifications");

            migrationBuilder.DropColumn(
                name: "SelfReportedReading",
                schema: "tasks",
                table: "TaskVerifications");

            migrationBuilder.DropColumn(
                name: "ContentReference",
                schema: "tasks",
                table: "DailyTasks");
        }
    }
}
