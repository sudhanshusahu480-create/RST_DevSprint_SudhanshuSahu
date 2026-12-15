using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class QuestionBankManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Subjects",
                type: "text",
                nullable: true,
                computedColumnSql: "lower(btrim(\"Name\"))",
                stored: true);

            migrationBuilder.CreateTable(
                name: "SubjectExaminers",
                columns: table => new
                {
                    SubjectId = table.Column<long>(type: "bigint", nullable: false),
                    ExaminerId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectExaminers", x => new { x.SubjectId, x.ExaminerId });
                    table.ForeignKey(
                        name: "FK_SubjectExaminers_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SubjectExaminers_Users_ExaminerId",
                        column: x => x.ExaminerId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_NormalizedName",
                table: "Subjects",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectExaminers_ExaminerId",
                table: "SubjectExaminers",
                column: "ExaminerId");

            migrationBuilder.Sql("""
                CREATE FUNCTION examsphere_check_question_options() RETURNS trigger
                LANGUAGE plpgsql AS $$
                DECLARE
                    previous_id bigint;
                    current_id bigint;
                    question_id bigint;
                BEGIN
                    IF TG_TABLE_NAME = 'Questions' THEN
                        current_id := NEW."Id";
                    ELSE
                        IF TG_OP <> 'INSERT' THEN previous_id := OLD."QuestionId"; END IF;
                        IF TG_OP <> 'DELETE' THEN current_id := NEW."QuestionId"; END IF;
                    END IF;

                    FOR question_id IN SELECT DISTINCT id
                        FROM (VALUES (previous_id), (current_id)) AS affected(id) WHERE id IS NOT NULL
                    LOOP
                        IF EXISTS (SELECT 1 FROM "Questions" WHERE "Id" = question_id) AND NOT EXISTS (
                            SELECT 1 FROM "QuestionOptions" WHERE "QuestionId" = question_id
                            HAVING count(*) = 4 AND count(*) FILTER (WHERE "IsCorrect") = 1
                                AND count(DISTINCT lower(btrim("Text"))) = 4
                        ) THEN
                            RAISE EXCEPTION 'A question requires four distinct options and one correct answer.'
                                USING ERRCODE = '23514', CONSTRAINT = 'CK_Questions_CompleteOptions';
                        END IF;
                    END LOOP;
                    RETURN NULL;
                END;
                $$;

                CREATE CONSTRAINT TRIGGER examsphere_check_new_question
                AFTER INSERT ON "Questions" DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW EXECUTE FUNCTION examsphere_check_question_options();

                CREATE CONSTRAINT TRIGGER examsphere_check_question_options
                AFTER INSERT OR UPDATE OR DELETE ON "QuestionOptions" DEFERRABLE INITIALLY DEFERRED
                FOR EACH ROW EXECUTE FUNCTION examsphere_check_question_options();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER examsphere_check_question_options ON "QuestionOptions";
                DROP TRIGGER examsphere_check_new_question ON "Questions";
                DROP FUNCTION examsphere_check_question_options();
                """);

            migrationBuilder.DropTable(
                name: "SubjectExaminers");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_NormalizedName",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Subjects");
        }
    }
}
