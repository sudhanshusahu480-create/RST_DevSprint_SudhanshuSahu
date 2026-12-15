using Microsoft.EntityFrameworkCore.Migrations;

namespace backend.Migrations;

public partial class InitialDatabase
{
    private static void AddPublicationGuards(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE FUNCTION examsphere_guard_examination() RETURNS trigger
            LANGUAGE plpgsql AS $$
            DECLARE
                question_id bigint;
                exam_total numeric;
                lowest_question_marks numeric;
            BEGIN
                IF TG_OP = 'INSERT' THEN
                    IF NEW."PublicationStatus" <> 0 THEN
                        RAISE EXCEPTION 'Create the examination as a draft before publishing.' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END IF;

                IF OLD."PublicationStatus" = 1 THEN
                    RAISE EXCEPTION 'Published examinations are read-only.' USING ERRCODE = '23514';
                END IF;

                IF TG_OP = 'DELETE' THEN
                    RETURN OLD;
                END IF;

                IF NEW."PublicationStatus" = 1 THEN
                    SELECT sum("Marks"), min("Marks")
                    INTO exam_total, lowest_question_marks
                    FROM "ExamQuestions"
                    WHERE "ExamId" = OLD."Id";

                    IF exam_total IS NULL OR exam_total <> NEW."TotalMarks" THEN
                        RAISE EXCEPTION 'Publication requires questions and a matching total marks value.' USING ERRCODE = '23514';
                    END IF;

                    IF NEW."UnansweredQuestionMarks" > lowest_question_marks THEN
                        RAISE EXCEPTION 'Unanswered marks cannot exceed the smallest question value.' USING ERRCODE = '23514';
                    END IF;

                    -- Option edits take a write lock on the same parent row.
                    -- Freeze shared questions in ID order before reading their content.
                    FOR question_id IN
                        SELECT "QuestionId" FROM "ExamQuestions"
                        WHERE "ExamId" = OLD."Id" ORDER BY "QuestionId"
                    LOOP
                        UPDATE "Questions" SET "IsFrozen" = TRUE
                        WHERE "Id" = question_id AND NOT "IsFrozen";

                        IF NOT EXISTS (
                            SELECT 1 FROM "Questions"
                            WHERE "Id" = question_id AND "SubjectId" = NEW."SubjectId"
                        ) OR (
                            SELECT count(*) = 4 AND count(*) FILTER (WHERE "IsCorrect") = 1
                            FROM "QuestionOptions" WHERE "QuestionId" = question_id
                        ) IS NOT TRUE THEN
                            RAISE EXCEPTION 'Each published question must match the exam subject and have four options with one correct answer.' USING ERRCODE = '23514';
                        END IF;
                    END LOOP;
                END IF;

                RETURN NEW;
            END;
            $$;

            CREATE TRIGGER examsphere_guard_examination
            BEFORE INSERT OR UPDATE OR DELETE ON "Examinations"
            FOR EACH ROW EXECUTE FUNCTION examsphere_guard_examination();

            CREATE FUNCTION examsphere_guard_exam_question() RETURNS trigger
            LANGUAGE plpgsql AS $$
            DECLARE
                old_exam_id bigint;
                new_exam_id bigint;
                exam_id bigint;
            BEGIN
                IF TG_OP <> 'INSERT' THEN
                    old_exam_id := OLD."ExamId";
                END IF;
                IF TG_OP <> 'DELETE' THEN
                    new_exam_id := NEW."ExamId";
                END IF;

                FOR exam_id IN
                    SELECT DISTINCT id FROM (VALUES (old_exam_id), (new_exam_id)) AS exams(id)
                    WHERE id IS NOT NULL ORDER BY id
                LOOP
                    -- Write the parent row to serialize editing and publishing the same draft.
                    UPDATE "Examinations" SET "PublicationStatus" = 0
                    WHERE "Id" = exam_id AND "PublicationStatus" = 0;
                    IF NOT FOUND THEN
                        RAISE EXCEPTION 'Exam questions can only be changed in an existing draft.' USING ERRCODE = '23514';
                    END IF;
                END LOOP;

                IF TG_OP = 'DELETE' THEN
                    RETURN OLD;
                END IF;
                RETURN NEW;
            END;
            $$;

            CREATE TRIGGER examsphere_guard_exam_question
            BEFORE INSERT OR UPDATE OR DELETE ON "ExamQuestions"
            FOR EACH ROW EXECUTE FUNCTION examsphere_guard_exam_question();

            CREATE FUNCTION examsphere_guard_frozen_question() RETURNS trigger
            LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'Questions used in published examinations are read-only.' USING ERRCODE = '23514';
            END;
            $$;

            CREATE TRIGGER examsphere_guard_frozen_question
            BEFORE UPDATE OR DELETE ON "Questions"
            FOR EACH ROW WHEN (OLD."IsFrozen")
            EXECUTE FUNCTION examsphere_guard_frozen_question();

            CREATE FUNCTION examsphere_guard_question_option() RETURNS trigger
            LANGUAGE plpgsql AS $$
            DECLARE
                old_question_id bigint;
                new_question_id bigint;
                question_id bigint;
            BEGIN
                IF TG_OP <> 'INSERT' THEN
                    old_question_id := OLD."QuestionId";
                END IF;
                IF TG_OP <> 'DELETE' THEN
                    new_question_id := NEW."QuestionId";
                END IF;

                FOR question_id IN
                    SELECT DISTINCT id FROM (VALUES (old_question_id), (new_question_id)) AS questions(id)
                    WHERE id IS NOT NULL ORDER BY id
                LOOP
                    UPDATE "Questions" SET "IsFrozen" = FALSE
                    WHERE "Id" = question_id AND NOT "IsFrozen";
                    IF NOT FOUND THEN
                        RAISE EXCEPTION 'Options can only be changed on an existing unfrozen question.' USING ERRCODE = '23514';
                    END IF;
                END LOOP;

                IF TG_OP = 'DELETE' THEN
                    RETURN OLD;
                END IF;
                RETURN NEW;
            END;
            $$;

            CREATE TRIGGER examsphere_guard_question_option
            BEFORE INSERT OR UPDATE OR DELETE ON "QuestionOptions"
            FOR EACH ROW EXECUTE FUNCTION examsphere_guard_question_option();

            CREATE FUNCTION examsphere_require_published_exam() RETURNS trigger
            LANGUAGE plpgsql AS $$
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM "Examinations"
                    WHERE "Id" = NEW."ExamId" AND "PublicationStatus" = 1
                ) THEN
                    RAISE EXCEPTION 'An exam must be published before an attempt can reference it.' USING ERRCODE = '23514';
                END IF;
                RETURN NEW;
            END;
            $$;

            CREATE TRIGGER examsphere_require_published_exam
            BEFORE INSERT OR UPDATE OF "ExamId" ON "ExamAttempts"
            FOR EACH ROW EXECUTE FUNCTION examsphere_require_published_exam();
            """);
    }

    private static void RemovePublicationGuards(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER examsphere_require_published_exam ON "ExamAttempts";
            DROP TRIGGER examsphere_guard_question_option ON "QuestionOptions";
            DROP TRIGGER examsphere_guard_frozen_question ON "Questions";
            DROP TRIGGER examsphere_guard_exam_question ON "ExamQuestions";
            DROP TRIGGER examsphere_guard_examination ON "Examinations";

            DROP FUNCTION examsphere_require_published_exam();
            DROP FUNCTION examsphere_guard_question_option();
            DROP FUNCTION examsphere_guard_frozen_question();
            DROP FUNCTION examsphere_guard_exam_question();
            DROP FUNCTION examsphere_guard_examination();
            """);
    }
}
