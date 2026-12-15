# ExamSphere database

```mermaid
erDiagram
    USERS ||--o{ EXAMINATIONS : owns
    USERS ||--o{ EXAM_ASSIGNMENTS : receives
    SUBJECTS ||--o{ QUESTIONS : groups
    SUBJECTS ||--o{ EXAMINATIONS : categorizes
    SUBJECTS ||--o{ SUBJECT_EXAMINERS : grants
    USERS ||--o{ SUBJECT_EXAMINERS : receives
    QUESTIONS ||--o{ QUESTION_OPTIONS : has
    QUESTIONS ||--o{ EXAM_QUESTIONS : appears_in
    EXAMINATIONS ||--o{ EXAM_QUESTIONS : contains
    EXAMINATIONS ||--o{ EXAM_ASSIGNMENTS : has
    EXAM_ASSIGNMENTS ||--o| EXAM_ATTEMPTS : permits
    EXAM_ATTEMPTS ||--o{ STUDENT_ANSWERS : records
    EXAM_QUESTIONS ||--o{ STUDENT_ANSWERS : receives
    QUESTION_OPTIONS o|--o{ STUDENT_ANSWERS : selected_in
    EXAM_ATTEMPTS ||--o| EXAM_RESULTS : produces
    EXAM_ATTEMPTS ||--o{ EXAM_ACTIVITY_LOGS : records
```

## Fields and types

The table names match PostgreSQL. IDs are `bigint`. An `Id` primary key uses generated identity values. Fields are required unless marked optional. Text lengths are in characters. UTC timestamps use `timestamp with time zone`. Marks use `numeric(12,2)`, and percentages use `numeric(18,4)`.

| Table | Keys and fields |
| --- | --- |
| `Users` | PK `Id`. `Email` and generated `NormalizedEmail` (254 each), `DisplayName` (150), `Role`, `IsActive` (default true), `CreatedAtUtc`, optional `PasswordHash` (text), `SecurityVersion` (UUID). Legacy accounts without a hash cannot sign in. Changes to role or status through the API replace the UUID. |
| `Subjects` | PK `Id`. `Name` (120), optional `Description` (1,000), `CreatedAtUtc`. |
| `Questions` | PK `Id`, FK `SubjectId`. `Prompt` (4,000), `Difficulty`, `DefaultMarks`, `IsFrozen` (default false), `CreatedAtUtc`. |
| `QuestionOptions` | PK `Id`, alternate key `(QuestionId, Id)`, FK `QuestionId`. `Position` (smallint), `Text` (1,000), `IsCorrect`. |
| `Examinations` | PK `Id`, FKs `SubjectId` and `ExaminerId`. `Title` (200), optional `Description` (2,000), optional `Instructions` (4,000), `CreatedAtUtc`, `StartsAtUtc`, `EndsAtUtc`, optional `DurationMinutes` (integer), `PublicationStatus`, optional `PublishedAtUtc`, `TotalMarks`, `PassingMarks`, `UnansweredQuestionMarks` (default zero). |
| `ExamQuestions` | PK `(ExamId, QuestionId)`. Its fields also reference the examination and bank question. `Position` (integer), `Marks` (the value used in this exam). |
| `ExamAssignments` | PK `(ExamId, StudentId)`. Its fields also reference the examination and user. `AssignedAtUtc`. |
| `ExamAttempts` | PK `Id`, alternate key `(Id, ExamId)`, unique FK `(ExamId, StudentId)` to the assignment. `Status`, `StartedAtUtc`, `DeadlineAtUtc`, optional `SubmittedAtUtc`. |
| `StudentAnswers` | PK `Id`. FK `(AttemptId, ExamId)` to the attempt, FK `(ExamId, QuestionId)` to the exam question, optional FK `(QuestionId, SelectedOptionId)` to the selected option. `SavedAtUtc`. |
| `ExamResults` | PK `Id`, unique FK `AttemptId`. `AwardedMarks`, `TotalMarks`, `PassingMarks`, `Percentage`, `Passed`, `EvaluatedAtUtc`, `PublicationStatus`, optional `PublishedAtUtc`. |
| `ExamActivityLogs` | PK `Id`, FK `AttemptId`. `EventType`, `RecordedAtUtc`, optional `WarningMessage` (500). The attempt identifies the student and exam. |

## Integrity rules

- PostgreSQL generates `NormalizedEmail` with `lower(btrim("Email"))`. The unique index rejects addresses differing only by case or surrounding spaces.
- An exam has unique question positions and assignments. Unique indexes allow one attempt per assignment, one answer per question and attempt, and one result per attempt.
- An answer must share its attempt's exam, reference a question on that exam, and select an option from that question. A null selection or an absent answer row represents an unanswered question.
- A question has unique positions 1 through 4. A filtered unique index permits at most one correct option. The later question service should validate four options and one correct option before committing a question transaction. PostgreSQL checks the full set when publishing an exam.
- Exam end follows start, duration is positive when supplied, and passing marks are within total marks. Publication requires a nonempty question set with the same subject and a matching total. Unanswered marks can be a deduction or credit and cannot exceed the smallest question value in that published exam.
- Publishing freezes the exam, its question list, and the underlying bank questions and options. Later exams can reuse frozen questions. Edits to frozen content require a new question and its own options.
- Attempts require a published exam and assignment. The deadline follows start. A submitted attempt requires a submission timestamp at or after start. A published result requires a publication timestamp at or after evaluation.
- Foreign keys restrict deletion of referenced rows. Authorization, active roles, deadlines, submission, and grading belong to later services. Indexes support lookups by exam status and start, attempt status and deadline, activity by attempt and time, and foreign key.

## Enum values

| Enum | Values |
| --- | --- |
| `UserRole` | 1 Administrator, 2 Examiner, 3 Student |
| `QuestionDifficulty` | 1 Easy, 2 Medium, 3 Hard |
| `ExamPublicationStatus` | 0 Draft, 1 Published |
| `AttemptStatus` | 0 InProgress, 1 Submitted, 2 AutomaticallySubmitted |
| `ResultPublicationStatus` | 0 Unpublished, 1 Published |
| `ExamActivityType` | 1 TabSwitch, 2 WindowBlur, 3 FullscreenExit, 4 Copy, 5 Paste, 6 ContextMenu |

## Phase 5 additions

Subjects gains a generated NormalizedName using PostgreSQL `lower(btrim("Name"))`, with a unique index. SubjectExaminers joins Subjects and Users by composite primary key (SubjectId, ExaminerId). Subject deletion cascades only its access grants. The examiner foreign key restricts user deletion. Existing assignments are never inferred from exams.

Deferred triggers on new questions and option writes require four distinct options and one correct option at transaction commit. Existing option-position, one-correct and publication constraints continue to apply. The migration does not rewrite legacy questions. They are checked when their options are changed.

## Phase 9 monitoring

`ExamActivityLogs` links to `ExamAttempts`. It stores only event type, server UTC timestamp and bounded warning text. Student, exam and other ownership data is derived from the attempt relationship. No Phase 9 migration was required.
