using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class InitialDatabase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Subjects",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subjects", x => x.Id);
                    table.CheckConstraint("CK_Subjects_Name", "btrim(\"Name\") <> ''");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, computedColumnSql: "lower(btrim(\"Email\"))", stored: true),
                    DisplayName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.CheckConstraint("CK_Users_DisplayName", "btrim(\"DisplayName\") <> ''");
                    table.CheckConstraint("CK_Users_Email", "btrim(\"Email\") <> ''");
                    table.CheckConstraint("CK_Users_Role", "\"Role\" IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubjectId = table.Column<long>(type: "bigint", nullable: false),
                    Prompt = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Difficulty = table.Column<int>(type: "integer", nullable: false),
                    DefaultMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    IsFrozen = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.CheckConstraint("CK_Questions_DefaultMarks", "\"DefaultMarks\" > 0 AND \"DefaultMarks\" <> 'NaN'::numeric");
                    table.CheckConstraint("CK_Questions_Difficulty", "\"Difficulty\" IN (1, 2, 3)");
                    table.CheckConstraint("CK_Questions_Prompt", "btrim(\"Prompt\") <> ''");
                    table.ForeignKey(
                        name: "FK_Questions_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Examinations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubjectId = table.Column<long>(type: "bigint", nullable: false),
                    ExaminerId = table.Column<long>(type: "bigint", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Instructions = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    StartsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    PublicationStatus = table.Column<int>(type: "integer", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TotalMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PassingMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    UnansweredQuestionMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Examinations", x => x.Id);
                    table.CheckConstraint("CK_Examinations_Marks", "\"TotalMarks\" >= 0 AND \"TotalMarks\" <> 'NaN'::numeric\nAND \"PassingMarks\" BETWEEN 0 AND \"TotalMarks\"\nAND \"UnansweredQuestionMarks\" <> 'NaN'::numeric");
                    table.CheckConstraint("CK_Examinations_Publication", "(\"PublicationStatus\" = 0 AND \"PublishedAtUtc\" IS NULL)\nOR (\"PublicationStatus\" = 1 AND \"PublishedAtUtc\" IS NOT NULL AND \"PublishedAtUtc\" >= \"CreatedAtUtc\")");
                    table.CheckConstraint("CK_Examinations_Schedule", "\"EndsAtUtc\" > \"StartsAtUtc\" AND (\"DurationMinutes\" IS NULL OR \"DurationMinutes\" > 0)");
                    table.CheckConstraint("CK_Examinations_Title", "btrim(\"Title\") <> ''");
                    table.ForeignKey(
                        name: "FK_Examinations_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Examinations_Users_ExaminerId",
                        column: x => x.ExaminerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QuestionOptions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    Position = table.Column<short>(type: "smallint", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionOptions", x => x.Id);
                    table.UniqueConstraint("AK_QuestionOptions_QuestionId_Id", x => new { x.QuestionId, x.Id });
                    table.CheckConstraint("CK_QuestionOptions_Position", "\"Position\" BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_QuestionOptions_Text", "btrim(\"Text\") <> ''");
                    table.ForeignKey(
                        name: "FK_QuestionOptions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamAssignments",
                columns: table => new
                {
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamAssignments", x => new { x.ExamId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_ExamAssignments_Examinations_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Examinations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamAssignments_Users_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamQuestions",
                columns: table => new
                {
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    Marks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamQuestions", x => new { x.ExamId, x.QuestionId });
                    table.CheckConstraint("CK_ExamQuestions_PositionAndMarks", "\"Position\" > 0 AND \"Marks\" > 0 AND \"Marks\" <> 'NaN'::numeric");
                    table.ForeignKey(
                        name: "FK_ExamQuestions_Examinations_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Examinations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamQuestions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamAttempts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    StudentId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeadlineAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamAttempts", x => x.Id);
                    table.UniqueConstraint("AK_ExamAttempts_Id_ExamId", x => new { x.Id, x.ExamId });
                    table.CheckConstraint("CK_ExamAttempts_Deadline", "\"DeadlineAtUtc\" > \"StartedAtUtc\"");
                    table.CheckConstraint("CK_ExamAttempts_Submission", "(\"Status\" = 0 AND \"SubmittedAtUtc\" IS NULL)\nOR (\"Status\" IN (1, 2) AND \"SubmittedAtUtc\" IS NOT NULL AND \"SubmittedAtUtc\" >= \"StartedAtUtc\")");
                    table.ForeignKey(
                        name: "FK_ExamAttempts_ExamAssignments_ExamId_StudentId",
                        columns: x => new { x.ExamId, x.StudentId },
                        principalTable: "ExamAssignments",
                        principalColumns: new[] { "ExamId", "StudentId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamActivityLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AttemptId = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<int>(type: "integer", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    WarningMessage = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamActivityLogs", x => x.Id);
                    table.CheckConstraint("CK_ExamActivityLogs_EventType", "\"EventType\" BETWEEN 1 AND 6");
                    table.ForeignKey(
                        name: "FK_ExamActivityLogs_ExamAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "ExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamResults",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AttemptId = table.Column<long>(type: "bigint", nullable: false),
                    AwardedMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TotalMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PassingMarks = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Percentage = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Passed = table.Column<bool>(type: "boolean", nullable: false),
                    EvaluatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    PublicationStatus = table.Column<int>(type: "integer", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamResults", x => x.Id);
                    table.CheckConstraint("CK_ExamResults_Marks", "\"TotalMarks\" > 0 AND \"TotalMarks\" <> 'NaN'::numeric\nAND \"PassingMarks\" BETWEEN 0 AND \"TotalMarks\"\nAND \"AwardedMarks\" <= \"TotalMarks\" AND \"Percentage\" <= 100\nAND \"Passed\" = (\"AwardedMarks\" >= \"PassingMarks\")");
                    table.CheckConstraint("CK_ExamResults_Publication", "(\"PublicationStatus\" = 0 AND \"PublishedAtUtc\" IS NULL)\nOR (\"PublicationStatus\" = 1 AND \"PublishedAtUtc\" IS NOT NULL AND \"PublishedAtUtc\" >= \"EvaluatedAtUtc\")");
                    table.ForeignKey(
                        name: "FK_ExamResults_ExamAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "ExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentAnswers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AttemptId = table.Column<long>(type: "bigint", nullable: false),
                    ExamId = table.Column<long>(type: "bigint", nullable: false),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    SelectedOptionId = table.Column<long>(type: "bigint", nullable: true),
                    SavedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentAnswers_ExamAttempts_AttemptId_ExamId",
                        columns: x => new { x.AttemptId, x.ExamId },
                        principalTable: "ExamAttempts",
                        principalColumns: new[] { "Id", "ExamId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAnswers_ExamQuestions_ExamId_QuestionId",
                        columns: x => new { x.ExamId, x.QuestionId },
                        principalTable: "ExamQuestions",
                        principalColumns: new[] { "ExamId", "QuestionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAnswers_QuestionOptions_QuestionId_SelectedOptionId",
                        columns: x => new { x.QuestionId, x.SelectedOptionId },
                        principalTable: "QuestionOptions",
                        principalColumns: new[] { "QuestionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExamActivityLogs_AttemptId_RecordedAtUtc",
                table: "ExamActivityLogs",
                columns: new[] { "AttemptId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamAssignments_StudentId",
                table: "ExamAssignments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_ExamId_StudentId",
                table: "ExamAttempts",
                columns: new[] { "ExamId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_Status_DeadlineAtUtc",
                table: "ExamAttempts",
                columns: new[] { "Status", "DeadlineAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Examinations_ExaminerId",
                table: "Examinations",
                column: "ExaminerId");

            migrationBuilder.CreateIndex(
                name: "IX_Examinations_PublicationStatus_StartsAtUtc",
                table: "Examinations",
                columns: new[] { "PublicationStatus", "StartsAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Examinations_SubjectId",
                table: "Examinations",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestions_ExamId_Position",
                table: "ExamQuestions",
                columns: new[] { "ExamId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestions_QuestionId",
                table: "ExamQuestions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamResults_AttemptId",
                table: "ExamResults",
                column: "AttemptId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QuestionOptions_QuestionId",
                table: "QuestionOptions",
                column: "QuestionId",
                unique: true,
                filter: "\"IsCorrect\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionOptions_QuestionId_Position",
                table: "QuestionOptions",
                columns: new[] { "QuestionId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Questions_SubjectId",
                table: "Questions",
                column: "SubjectId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_AttemptId_ExamId",
                table: "StudentAnswers",
                columns: new[] { "AttemptId", "ExamId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_AttemptId_QuestionId",
                table: "StudentAnswers",
                columns: new[] { "AttemptId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_ExamId_QuestionId",
                table: "StudentAnswers",
                columns: new[] { "ExamId", "QuestionId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAnswers_QuestionId_SelectedOptionId",
                table: "StudentAnswers",
                columns: new[] { "QuestionId", "SelectedOptionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_NormalizedEmail",
                table: "Users",
                column: "NormalizedEmail",
                unique: true);

            AddPublicationGuards(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            RemovePublicationGuards(migrationBuilder);

            migrationBuilder.DropTable(
                name: "ExamActivityLogs");

            migrationBuilder.DropTable(
                name: "ExamResults");

            migrationBuilder.DropTable(
                name: "StudentAnswers");

            migrationBuilder.DropTable(
                name: "ExamAttempts");

            migrationBuilder.DropTable(
                name: "ExamQuestions");

            migrationBuilder.DropTable(
                name: "QuestionOptions");

            migrationBuilder.DropTable(
                name: "ExamAssignments");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "Examinations");

            migrationBuilder.DropTable(
                name: "Subjects");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
