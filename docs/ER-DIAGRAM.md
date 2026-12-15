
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

For exact physical table names, column types,
foreign keys and constraints, refer to the
detailed schema definitions in this document
and backend/Migrations/.
