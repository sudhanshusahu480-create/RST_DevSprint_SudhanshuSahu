
# ExamSphere — Entity Relationship Diagram

## Logical Database Relationships

```mermaid
erDiagram
    USERS ||--o{ EXAM_ASSIGNMENTS : receives
    USERS ||--o{ EXAM_ATTEMPTS : starts
    USERS ||--o{ EXAMINATIONS : manages

    SUBJECTS ||--o{ QUESTIONS : contains
    SUBJECTS ||--o{ EXAMINATIONS : categorizes

    QUESTIONS ||--|{ QUESTION_OPTIONS : contains
    QUESTIONS ||--o{ EXAM_QUESTIONS : selected

    EXAMINATIONS ||--o{ EXAM_QUESTIONS : includes
    EXAMINATIONS ||--o{ EXAM_ASSIGNMENTS : assigns
    EXAMINATIONS ||--o{ EXAM_ATTEMPTS : permits
    EXAMINATIONS ||--o{ EXAM_ACTIVITY_LOGS : records

    EXAM_ATTEMPTS ||--o{ STUDENT_ANSWERS : stores
    EXAM_ATTEMPTS ||--o| EXAM_RESULTS : produces
    EXAM_ATTEMPTS ||--o{ EXAM_ACTIVITY_LOGS : generates

    QUESTIONS ||--o{ STUDENT_ANSWERS : answered
    QUESTION_OPTIONS ||--o{ STUDENT_ANSWERS : selected
```

## Entity Responsibilities

| Entity | Purpose |
|--------|---------|
| Users | Account identity, role and authentication |
| Subjects | Academic subject information |
| Questions | MCQ text, marks and difficulty |
| QuestionOptions | Four options and correct-answer information |
| Examinations | Examination configuration and schedule |
| ExamQuestions | Examination-to-question relationship |
| ExamAssignments | Eligible student assignments |
| ExamAttempts | Attempt state and deadline |
| StudentAnswers | Persisted student responses |
| ExamResults | Calculated scores and publication state |
| ExamActivityLogs | Recorded browser activity |

Additional examiner-subject assignment relationships
restrict examiner access to authorized subjects.

## Database Integrity

The database uses primary keys, foreign keys,
unique constraints and validation rules to
maintain relational consistency.

The application enforces:

- Unique examination assignments.
- Duplicate attempt prevention.
- One answer per attempt and question.
- One result per examination attempt.
- Valid question and option relationships.
- Published examination integrity.
- Transactional finalization and scoring.

## Schema Management

Entity Framework Core migrations provide
version-controlled database schema changes.

Four migrations were reported applied to the
development database during final verification.

The final model consistency check reported
no pending model changes.

## Physical PostgreSQL Tables

Column types below are the PostgreSQL types defined by the four EF
Core migrations. `bigint` IDs are generated identity values unless
they are part of a composite key. UTC date values use `timestamp with
time zone`; enum-like role, difficulty, lifecycle, attempt and
publication values are stored as `integer`.

| Table | Columns and PostgreSQL types |
| --- | --- |
| `Users` | `Id bigint` PK, `Email varchar(254)`, computed `NormalizedEmail varchar(254)`, `DisplayName varchar(150)`, `Role integer`, `IsActive boolean`, `CreatedAtUtc timestamptz`, nullable `PasswordHash text`, `SecurityVersion uuid` |
| `Subjects` | `Id bigint` PK, `Name varchar(120)`, nullable `Description varchar(1000)`, `CreatedAtUtc timestamptz`, computed `NormalizedName text` |
| `SubjectExaminers` | `SubjectId bigint`, `ExaminerId bigint`; composite PK |
| `Questions` | `Id bigint` PK, `SubjectId bigint`, `Prompt varchar(4000)`, `Difficulty integer`, `DefaultMarks numeric(12,2)`, `IsFrozen boolean`, `CreatedAtUtc timestamptz` |
| `QuestionOptions` | `Id bigint` PK, `QuestionId bigint`, `Position smallint`, `Text varchar(1000)`, `IsCorrect boolean` |
| `Examinations` | `Id bigint` PK, `SubjectId bigint`, `ExaminerId bigint`, `Title varchar(200)`, nullable `Description varchar(2000)`, nullable `Instructions varchar(4000)`, `CreatedAtUtc timestamptz`, `StartsAtUtc timestamptz`, `EndsAtUtc timestamptz`, nullable `DurationMinutes integer`, `PublicationStatus integer`, nullable `PublishedAtUtc timestamptz`, `TotalMarks numeric(12,2)`, `PassingMarks numeric(12,2)`, `UnansweredQuestionMarks numeric(12,2)` |
| `ExamQuestions` | `ExamId bigint`, `QuestionId bigint`, `Position integer`, `Marks numeric(12,2)`; composite PK |
| `ExamAssignments` | `ExamId bigint`, `StudentId bigint`, `AssignedAtUtc timestamptz`; composite PK |
| `ExamAttempts` | `Id bigint` PK, `ExamId bigint`, `StudentId bigint`, `Status integer`, `StartedAtUtc timestamptz`, `DeadlineAtUtc timestamptz`, nullable `SubmittedAtUtc timestamptz` |
| `StudentAnswers` | `Id bigint` PK, `AttemptId bigint`, `ExamId bigint`, `QuestionId bigint`, nullable `SelectedOptionId bigint`, `SavedAtUtc timestamptz` |
| `ExamResults` | `Id bigint` PK, `AttemptId bigint`, `AwardedMarks numeric(22,2)`, `TotalMarks numeric(12,2)`, `PassingMarks numeric(12,2)`, `Percentage numeric(18,4)`, `Passed boolean`, `EvaluatedAtUtc timestamptz`, `PublicationStatus integer`, nullable `PublishedAtUtc timestamptz`, nullable `TotalQuestions integer`, nullable `AnsweredQuestions integer`, nullable `CorrectAnswers integer` |
| `ExamActivityLogs` | `Id bigint` PK, `AttemptId bigint`, `EventType integer`, `RecordedAtUtc timestamptz`, nullable `WarningMessage varchar(500)` |

## Foreign Keys and Uniqueness

- `Questions.SubjectId` references `Subjects.Id`.
- `QuestionOptions.QuestionId` references `Questions.Id`.
- `Examinations.SubjectId` references `Subjects.Id`;
  `Examinations.ExaminerId` references `Users.Id`.
- `SubjectExaminers.SubjectId` references `Subjects.Id`;
  `SubjectExaminers.ExaminerId` references `Users.Id`.
- `ExamQuestions` references both `Examinations` and `Questions`.
- `ExamAssignments.ExamId` references `Examinations.Id`;
  `ExamAssignments.StudentId` references `Users.Id`.
- `ExamAttempts.(ExamId, StudentId)` references the matching
  `ExamAssignments` row, and is unique per student and exam.
- `StudentAnswers.(AttemptId, ExamId)` references an attempt;
  `(ExamId, QuestionId)` references an exam question; and
  `(QuestionId, SelectedOptionId)` references a question option.
- `ExamResults.AttemptId` is unique and references `ExamAttempts.Id`.
- `ExamActivityLogs.AttemptId` references `ExamAttempts.Id`.

Foreign-key deletes use restrictive behavior except the examiner
grant's subject relationship, which cascades with its subject.
Publication and question-option integrity use database checks and
triggers in addition to service validation. See
`backend/Migrations/` for the authoritative migration definitions.
