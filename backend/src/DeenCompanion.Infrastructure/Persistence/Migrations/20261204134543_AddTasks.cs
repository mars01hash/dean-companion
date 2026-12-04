using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeenCompanion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tasks");

            migrationBuilder.CreateTable(
                name: "TaskTemplates",
                schema: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TaskType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CompletionMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ScheduledWindow = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ContentReference = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ContentKind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReviewedBy = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ReviewNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskTemplates", x => x.Id);
                    table.CheckConstraint("CK_TaskTemplates_Duration", "[DurationMinutes] BETWEEN 1 AND 60");
                    table.CheckConstraint("CK_TaskTemplates_ReligiousApproval", "NOT ([ContentKind] = 'Religious' AND [ReviewStatus] = 'Approved' AND [ReviewedBy] IS NULL)");
                });

            migrationBuilder.CreateTable(
                name: "DailyTasks",
                schema: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateVersion = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    CompletionMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    GentleRestart = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    GenerationSource = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyTasks_TaskTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "tasks",
                        principalTable: "TaskTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyTasks_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskTemplateTranslations",
                schema: "tasks",
                columns: table => new
                {
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskTemplateTranslations", x => new { x.TemplateId, x.Language });
                    table.ForeignKey(
                        name: "FK_TaskTemplateTranslations_TaskTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "tasks",
                        principalTable: "TaskTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskCompletions",
                schema: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DailyTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Method = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskCompletions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskCompletions_DailyTasks_DailyTaskId",
                        column: x => x.DailyTaskId,
                        principalSchema: "tasks",
                        principalTable: "DailyTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskVerifications",
                schema: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DailyTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskVerifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskVerifications_DailyTasks_DailyTaskId",
                        column: x => x.DailyTaskId,
                        principalSchema: "tasks",
                        principalTable: "DailyTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailyTasks_TemplateId",
                schema: "tasks",
                table: "DailyTasks",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyTasks_UserId_LocalDate",
                schema: "tasks",
                table: "DailyTasks",
                columns: new[] { "UserId", "LocalDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DailyTasks_UserId_LocalDate_TemplateId",
                schema: "tasks",
                table: "DailyTasks",
                columns: new[] { "UserId", "LocalDate", "TemplateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskCompletions_DailyTaskId",
                schema: "tasks",
                table: "TaskCompletions",
                column: "DailyTaskId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskTemplates_Key",
                schema: "tasks",
                table: "TaskTemplates",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskVerifications_DailyTaskId",
                schema: "tasks",
                table: "TaskVerifications",
                column: "DailyTaskId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaskCompletions",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "TaskTemplateTranslations",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "TaskVerifications",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "DailyTasks",
                schema: "tasks");

            migrationBuilder.DropTable(
                name: "TaskTemplates",
                schema: "tasks");
        }
    }
}
