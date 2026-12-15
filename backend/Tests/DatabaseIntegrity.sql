\set ON_ERROR_STOP on
BEGIN;

CREATE TEMP TABLE phase3_checks (label text PRIMARY KEY) ON COMMIT DROP;

CREATE FUNCTION pg_temp.expect_rejection(label text, statement text, expected_state text, expected_constraint text DEFAULT NULL)
RETURNS void LANGUAGE plpgsql AS $$
DECLARE
    actual_state text;
    actual_constraint text;
BEGIN
    BEGIN
        EXECUTE statement;
    EXCEPTION WHEN OTHERS THEN
        GET STACKED DIAGNOSTICS actual_state = RETURNED_SQLSTATE, actual_constraint = CONSTRAINT_NAME;
        IF actual_state <> expected_state
            OR (expected_constraint IS NOT NULL AND actual_constraint IS DISTINCT FROM expected_constraint) THEN
            RAISE EXCEPTION 'Check % failed with SQLSTATE % and constraint %', label, actual_state, actual_constraint;
        END IF;
        INSERT INTO phase3_checks VALUES (label);
        RETURN;
    END;
    RAISE EXCEPTION 'Check % unexpectedly accepted the statement', label;
END;
$$;

-- Explicit negative fixture IDs avoid advancing the application's identity sequences.
INSERT INTO "Users" ("Id", "Email", "DisplayName", "Role") VALUES
    (-3001, ' Phase3.Examiner@example.invalid ', 'Examiner', 2),
    (-3002, 'phase3.student@example.invalid', 'Student', 3),
    (-3003, 'phase3.other@example.invalid', 'Other Student', 3);
DO $$
BEGIN
    IF (SELECT "NormalizedEmail" FROM "Users" WHERE "Id" = -3001)
        IS DISTINCT FROM 'phase3.examiner@example.invalid' THEN
        RAISE EXCEPTION 'Normalized email value is incorrect';
    END IF;
    INSERT INTO phase3_checks VALUES ('email is trimmed and lowercased');
END;
$$;
SELECT pg_temp.expect_rejection('normalized email uniqueness',
    $sql$INSERT INTO "Users" ("Id", "Email", "DisplayName", "Role") VALUES
    (-3004, 'PHASE3.EXAMINER@example.invalid', 'Duplicate', 2)$sql$, '23505', 'IX_Users_NormalizedEmail');

INSERT INTO "Subjects" ("Id", "Name") VALUES (-3001, 'Phase 3 checks');
INSERT INTO "Questions" ("Id", "SubjectId", "Prompt", "Difficulty", "DefaultMarks") VALUES
    (-3001, -3001, 'First question', 1, 2.50),
    (-3002, -3001, 'Second question', 2, 2.00);
INSERT INTO "QuestionOptions" ("Id", "QuestionId", "Position", "Text", "IsCorrect") VALUES
    (-3011, -3001, 1, 'First', true), (-3012, -3001, 2, 'Second', false),
    (-3013, -3001, 3, 'Third', false),
    (-3021, -3002, 1, 'First', true), (-3022, -3002, 2, 'Second', false),
    (-3023, -3002, 3, 'Third', false), (-3024, -3002, 4, 'Fourth', false);
SELECT pg_temp.expect_rejection('at most one correct option',
    $sql$UPDATE "QuestionOptions" SET "IsCorrect" = true WHERE "Id" = -3012$sql$,
    '23505', 'IX_QuestionOptions_QuestionId');
SELECT pg_temp.expect_rejection('no fifth option position',
    $sql$INSERT INTO "QuestionOptions" ("Id", "QuestionId", "Position", "Text", "IsCorrect")
         VALUES (-3015, -3001, 5, 'Fifth', false)$sql$, '23514', 'CK_QuestionOptions_Position');

INSERT INTO "Examinations" ("Id", "SubjectId", "ExaminerId", "Title", "StartsAtUtc", "EndsAtUtc",
    "PublicationStatus", "TotalMarks", "PassingMarks", "UnansweredQuestionMarks") VALUES
    (-3001, -3001, -3001, 'First exam', now(), now() + interval '1 hour', 0, 2.50, 1.00, -0.25),
    (-3002, -3001, -3001, 'Second exam', now(), now() + interval '1 hour', 0, 2.00, 1.00, 0);
INSERT INTO "ExamQuestions" ("ExamId", "QuestionId", "Position", "Marks") VALUES
    (-3001, -3001, 1, 2.50), (-3002, -3002, 1, 2.00);
INSERT INTO "ExamAssignments" ("ExamId", "StudentId") VALUES
    (-3001, -3002), (-3002, -3002);

SELECT pg_temp.expect_rejection('invalid schedule',
    $sql$UPDATE "Examinations" SET "EndsAtUtc" = "StartsAtUtc" WHERE "Id" = -3001$sql$,
    '23514', 'CK_Examinations_Schedule');
SELECT pg_temp.expect_rejection('duplicate assignment',
    $sql$INSERT INTO "ExamAssignments" ("ExamId", "StudentId") VALUES (-3001, -3002)$sql$,
    '23505', 'PK_ExamAssignments');
SELECT pg_temp.expect_rejection('draft cannot receive an attempt',
    $sql$INSERT INTO "ExamAttempts" ("Id", "ExamId", "StudentId", "Status", "StartedAtUtc", "DeadlineAtUtc")
         VALUES (-3001, -3001, -3002, 0, now(), now() + interval '1 hour')$sql$, '23514');
SELECT pg_temp.expect_rejection('publishing with three options',
    $sql$UPDATE "Examinations" SET "PublicationStatus" = 1, "PublishedAtUtc" = now() WHERE "Id" = -3001$sql$,
    '23514');
INSERT INTO "QuestionOptions" ("Id", "QuestionId", "Position", "Text", "IsCorrect")
    VALUES (-3014, -3001, 4, 'Fourth', false);
UPDATE "QuestionOptions" SET "IsCorrect" = false WHERE "Id" = -3011;
SELECT pg_temp.expect_rejection('publishing without a correct option',
    $sql$UPDATE "Examinations" SET "PublicationStatus" = 1, "PublishedAtUtc" = now() WHERE "Id" = -3001$sql$,
    '23514');
UPDATE "QuestionOptions" SET "IsCorrect" = true WHERE "Id" = -3011;
SELECT pg_temp.expect_rejection('publishing with a mismatched total',
    $sql$UPDATE "Examinations" SET "PublicationStatus" = 1, "PublishedAtUtc" = now(), "TotalMarks" = 3
         WHERE "Id" = -3001$sql$, '23514');

UPDATE "Examinations" SET "PublicationStatus" = 1, "PublishedAtUtc" = now()
WHERE "Id" IN (-3001, -3002);
INSERT INTO phase3_checks VALUES ('publish valid exam with decimal marks');
SELECT pg_temp.expect_rejection('published exam schedule is immutable',
    $sql$UPDATE "Examinations" SET "EndsAtUtc" = "EndsAtUtc" + interval '1 hour' WHERE "Id" = -3001$sql$, '23514');
SELECT pg_temp.expect_rejection('published exam question cannot be removed',
    $sql$DELETE FROM "ExamQuestions" WHERE "ExamId" = -3001 AND "QuestionId" = -3001$sql$, '23514');
SELECT pg_temp.expect_rejection('published question text is immutable',
    $sql$UPDATE "Questions" SET "Prompt" = 'Changed' WHERE "Id" = -3001$sql$, '23514');
SELECT pg_temp.expect_rejection('published option is immutable',
    $sql$UPDATE "QuestionOptions" SET "Text" = 'Changed' WHERE "Id" = -3011$sql$, '23514');

INSERT INTO "ExamAttempts" ("Id", "ExamId", "StudentId", "Status", "StartedAtUtc", "DeadlineAtUtc")
    VALUES (-3001, -3001, -3002, 0, now(), now() + interval '1 hour');
SELECT pg_temp.expect_rejection('one attempt per student per exam',
    $sql$INSERT INTO "ExamAttempts" ("Id", "ExamId", "StudentId", "Status", "StartedAtUtc", "DeadlineAtUtc")
         VALUES (-3002, -3001, -3002, 0, now(), now() + interval '1 hour')$sql$,
    '23505', 'IX_ExamAttempts_ExamId_StudentId');
SELECT pg_temp.expect_rejection('attempt requires assignment',
    $sql$INSERT INTO "ExamAttempts" ("Id", "ExamId", "StudentId", "Status", "StartedAtUtc", "DeadlineAtUtc")
         VALUES (-3002, -3001, -3003, 0, now(), now() + interval '1 hour')$sql$,
    '23503', 'FK_ExamAttempts_ExamAssignments_ExamId_StudentId');
SELECT pg_temp.expect_rejection('assignment with attempt cannot be removed',
    $sql$DELETE FROM "ExamAssignments" WHERE "ExamId" = -3001 AND "StudentId" = -3002$sql$,
    '23001', 'FK_ExamAttempts_ExamAssignments_ExamId_StudentId');
SELECT pg_temp.expect_rejection('submitted attempt requires a submission time',
    $sql$UPDATE "ExamAttempts" SET "Status" = 1 WHERE "Id" = -3001$sql$,
    '23514', 'CK_ExamAttempts_Submission');

SELECT pg_temp.expect_rejection('answer cannot reference an exam different from its attempt',
    $sql$INSERT INTO "StudentAnswers" ("Id", "AttemptId", "ExamId", "QuestionId", "SelectedOptionId")
         VALUES (-3001, -3001, -3002, -3002, -3021)$sql$,
    '23503', 'FK_StudentAnswers_ExamAttempts_AttemptId_ExamId');
SELECT pg_temp.expect_rejection('answer requires a question included in the exam',
    $sql$INSERT INTO "StudentAnswers" ("Id", "AttemptId", "ExamId", "QuestionId", "SelectedOptionId")
         VALUES (-3001, -3001, -3001, -3002, -3021)$sql$,
    '23503', 'FK_StudentAnswers_ExamQuestions_ExamId_QuestionId');
SELECT pg_temp.expect_rejection('selected option must belong to the answered question',
    $sql$INSERT INTO "StudentAnswers" ("Id", "AttemptId", "ExamId", "QuestionId", "SelectedOptionId")
         VALUES (-3001, -3001, -3001, -3001, -3021)$sql$,
    '23503', 'FK_StudentAnswers_QuestionOptions_QuestionId_SelectedOptionId');
INSERT INTO "StudentAnswers" ("Id", "AttemptId", "ExamId", "QuestionId", "SelectedOptionId")
    VALUES (-3001, -3001, -3001, -3001, NULL);
UPDATE "StudentAnswers" SET "SelectedOptionId" = -3011 WHERE "Id" = -3001;
INSERT INTO phase3_checks VALUES ('save unanswered row then select a valid option');
SELECT pg_temp.expect_rejection('one answer per question and attempt',
    $sql$INSERT INTO "StudentAnswers" ("Id", "AttemptId", "ExamId", "QuestionId", "SelectedOptionId")
         VALUES (-3002, -3001, -3001, -3001, -3012)$sql$,
    '23505', 'IX_StudentAnswers_AttemptId_QuestionId');

INSERT INTO "ExamActivityLogs" ("Id", "AttemptId", "EventType", "WarningMessage")
    VALUES (-3001, -3001, 1, 'Test warning');
UPDATE "ExamAttempts" SET "Status" = 1, "SubmittedAtUtc" = now() WHERE "Id" = -3001;
INSERT INTO "ExamResults" ("Id", "AttemptId", "AwardedMarks", "TotalMarks", "PassingMarks", "Percentage",
    "Passed", "PublicationStatus") VALUES (-3001, -3001, 2.50, 2.50, 1.00, 100, true, 0);
SELECT pg_temp.expect_rejection('one result per attempt',
    $sql$INSERT INTO "ExamResults" ("Id", "AttemptId", "AwardedMarks", "TotalMarks", "PassingMarks", "Percentage",
         "Passed", "PublicationStatus") VALUES (-3002, -3001, 2.50, 2.50, 1.00, 100, true, 0)$sql$,
    '23505', 'IX_ExamResults_AttemptId');
SELECT pg_temp.expect_rejection('published result requires a publication time',
    $sql$UPDATE "ExamResults" SET "PublicationStatus" = 1 WHERE "Id" = -3001$sql$,
    '23514', 'CK_ExamResults_Publication');
UPDATE "ExamResults" SET "PublicationStatus" = 1, "PublishedAtUtc" = now() WHERE "Id" = -3001;
INSERT INTO phase3_checks VALUES ('valid result publication');

TABLE phase3_checks ORDER BY label;
ROLLBACK;
