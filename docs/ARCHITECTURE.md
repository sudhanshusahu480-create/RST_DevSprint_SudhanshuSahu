# Architecture

## Request flow

React uses HTTP to call ASP.NET Core controllers. The health controller checks PostgreSQL through the scoped EF Core `AppDbContext` and Npgsql. Later exam workflows will put business rules in services called by controllers. Development Swagger, centralized exception handling, and the CORS policy for `http://localhost:5173` are available.

## Database foundation

- `backend/Models` contains the eleven entities and enums. `backend/Data` contains the DbContext and model configuration. `backend/Migrations` records schema changes and includes the PostgreSQL publication guards.
- Configuration prefers a nonblank `DATABASE_CONNECTION_STRING` environment variable. Otherwise it reads `ConnectionStrings:DefaultConnection`, which can come from .NET User Secrets in Development or from `ConnectionStrings__DefaultConnection`. The backend reads process environment variables. The example files serve as configuration references.
- Apply migrations explicitly from the repository root with `dotnet ef database update --project backend -- --environment Development`. Confirm that the configured connection points to the intended local database first.
- Composite foreign keys prevent an answer from pointing to the wrong exam, question, or option. Restricted foreign keys keep deletes from silently removing related history.
- Save the draft exam, question links, and question options before setting the exam to Published. These steps can run in one transaction. The PostgreSQL triggers coordinate publication and concurrent edits by writing the same parent rows. Failed publication rolls back question freezes. Reload any tracked bank questions before reading their updated `IsFrozen` values.
- The future question service should lock the question parent before editing options, write the options in one transaction, and verify the four-option rule before committing. When changing the correct option, clear the previous correct flag before setting the new one to satisfy the immediate unique index.

## Health and local development

Run `dotnet run --project backend --launch-profile http` to match `frontend/.env.example`. The development API uses port 5000. Vite uses port 5173. PostgreSQL defaults to port 5432.

`GET /api/health` checks PostgreSQL connectivity with a three-second cancellation budget. It returns HTTP 200 with `database: connected` or HTTP 503 with `database: unavailable`. Both responses retain `status`, `application`, and a UTC `timestamp`. The response omits database exception and connection details. Verify migrations separately through EF Core.

Run database checks on the [isolated test database](HOW-TO-RUN.md). See [the database diagram and field reference](ER-DIAGRAM.md).

## Phase 4 application boundary

The application remains one deployable backend. AuthController and UsersController receive explicit request types. Data annotations validate inputs. JSON binding rejects unknown fields. IAuthService and IUserService define the workflows. Their implementations use the scoped DbContext directly. The API returns response DTOs so the password hash and internal version cannot be serialized as user data.

The JWT handler validates tokens and checks the active database account on each authenticated request. The ManageUsers policy requires Administrator. The React auth provider keeps the access token in memory and schedules expiry. The typed client sends bearer headers, handles error responses and cancels obsolete directory searches. Student and examiner accounts share the profile page. The administrator landing route is /admin/users.

An application-level transaction lock in PostgreSQL coordinates role and activation changes across API instances. Each writer acquires the lock before reading the current administrator count. PostgreSQL releases it on commit or rollback. The database unique email index handles concurrent duplicate creation. The API translates conflicts into HTTP 409. See [security](SECURITY.md) for trust boundaries and tradeoffs.

## Phase 5 catalog

SubjectsController and QuestionsController use the scoped QuestionBankService and project explicit DTOs. The service filters by assigned subjects before querying examiner-visible questions. The catalog and account services use the same transaction lock for writes so grants and account role changes have a consistent order. Question changes also lock their row before checking the published flag, coordinating with Phase 3 publication.

An immediate filtered index permits at most one correct option. Editing clears the previous correct flag before writing the replacement in the same transaction. Deferred constraint triggers verify the final set at commit. A failed write rolls back the question and all option changes together. The database also enforces subject-name uniqueness using a generated normalized value. Subject deletes rely on foreign keys to preserve referenced questions and exams.

## Phase 6 exams and scheduling

ExamsController uses ExamService. The service projects question choices without loading answer content into the response. A draft write snapshots selected question marks and computes its total on the server. Publication validates the saved total and the current option counts, checks assigned users, and freezes the examination and question content through the existing PostgreSQL guards. No migration was needed.

Exam writes share the advisory transaction lock used by account and catalog workflows. Established exam rows are also locked during mutations. This orders grant changes, eligibility changes and question edits with publication. A repeated publish encounters the published state and returns 409. Exam review uses a repeatable-read transaction for a coherent snapshot across its queries. Raw database writers remain subject to existing database triggers and must use the application workflow for student assignment eligibility and immutability.

TimeProvider supplies authoritative UTC timestamps. The browser converts schedule inputs to UTC, displays schedules in the user's timezone and renders the status returned by the server. The deadline helper returns the earlier of the scheduled end and attempt start plus duration, or scheduled end alone when duration is absent. No attempt workflow uses the helper in this phase.

## Phase 7 and 8 attempts

StudentPortal validates assignment, published status and schedule before creating an attempt. AttemptGate serializes start, answer, submit and reconciliation operations with a PostgreSQL lock on the exam assignment row. StudentAnswer uses alternate keys tying it to the same attempt, exam and question, and validates the selected option through foreign keys.

AttemptFinalizer is the shared manual and automatic scoring workflow. It creates one ExamResult per attempt inside the assignment transaction and derives correctness from immutable published question options. ExpiryWorker runs reconciliation every five seconds in a bounded scoped batch; failures are logged and retried. ResultService reconciles due attempts before result lists and exposes only published results to students.

## Phase 9 monitoring

MonitoringService derives the student and attempt from authenticated identity and server database state. Activity writes verify active ownership and the authoritative deadline inside the application workflow. Management list queries reuse examiner ownership and subject-grant scope. Existing `ExamActivityLogs` relationships and indexes support recording and retrieval; no Phase 9 schema migration is required.
