# ExamSphere handoff — final submission

Phases 0-11 are implemented. The final submission package is being
verified on `main`; no commit or push has been made yet. The historical
implementation notes below are retained as a development record. See
the final submission checkpoint at the end for current verification,
demo-data, screenshot and handoff status.

## What changed

- The backend now has AuthController, UsersController, request and response DTOs, authorization policies, token settings, authentication and account services, request middleware, and an explicit Development initializer. See [architecture](ARCHITECTURE.md) and [API contracts](API-DOCUMENTATION.md).
- Migration 20261215083622_UserAuthentication adds nullable PasswordHash and SecurityVersion to Users. Existing tables, relationships, indexes and publication guards remain. The local examsphere database has the new columns and three hashed demo accounts after two seed runs. Account changes in automated tests ran against examsphere_phase4_test.
- The React application now has a responsive login, protected routes, shared navigation and profile, a live administrator directory with dialogs, validation, loading and feedback, a typed API client and a shared visual theme. The written UI brief was used. The reference image was unavailable.
- Added ExamSphere.slnx, the xUnit project and PowerShell runner under tests, Playwright configuration and browser scenarios under frontend, and a collection and blank environment under postman. Environment examples contain placeholders. Run commands and private credential lookup instructions are in [HOW-TO-RUN](HOW-TO-RUN.md).

## Evidence

| Check | Outcome |
| --- | --- |
| dotnet restore and dotnet build --no-restore | Succeeded, zero warnings and errors on final build |
| EF migration generation, application and pending model check | Succeeded, no pending model changes |
| dotnet test --no-build via tests/Run-Phase4.ps1 | Six passed, zero failed or skipped |
| DatabaseIntegrity.sql via psql | 27 passed on the isolated database |
| npm run lint and npm run build | Passed |
| Chrome Playwright via tests/Run-Phase4.ps1 -Browser | Four passed |
| dotnet list package --vulnerable --include-transitive and npm audit | No known vulnerabilities reported |
| Local health and listeners | Connected on localhost:5000. API and frontend used loopback. PostgreSQL used wildcard bindings on port 5432. |
| Postman | Both files parsed as JSON. Import and execution in Postman remain unverified. |

## Owner review

The existing PostgreSQL network bindings require a separate host security review. No host changes were made. Review [security evidence and limitations](SECURITY.md) for network access, session recovery, least privilege, MFA, CSP and production deployment requirements. Browser refresh signs users out. The login limiter runs per process. No real production deployment or full accessibility audit was performed.

Use the manual verification sequence in HOW-TO-RUN for Phase 4.

## Phase 5 checkpoint

Implemented on feature/question-bank. The API provides paginated subject and question CRUD. Administrators manage all subjects and questions and assign examiners through the subject editor. Examiners can read their assigned subjects and manage questions inside them. Students have no access to catalog management. Examiners working on the same assigned subject share its bank by design.

Migration 20261215093715_QuestionBankManagement was applied to the local examsphere database. It adds a normalized unique subject name, a join table for examiner grants, and deferred checks for a complete option set. The initial grants are empty. Existing published content remains protected. To revise a frozen question, create a new question. Questions already linked to an exam cannot change subject or be deleted.

The React Subjects and Question Bank pages share the existing shell, dialog and API client. The question editor has four option inputs and a radio group for correctness. Search, filters and pagination use backend queries. The Postman Phase 5 folder includes successful and rejected requests. Postman JSON was parsed locally. Running the collection in Postman remains unverified.

### Phase 5 verification

| Check | Outcome |
| --- | --- |
| Release backend build | Zero warnings and errors |
| Migration | Applied locally and on the isolated database. EF reported no pending model changes. |
| xUnit | Nine passed, including six Phase 4 regression tests |
| Phase 3 PostgreSQL integrity script | All 27 assertions passed on the isolated database |
| Playwright on Chrome | Six passed, including subject and question CRUD, mobile width and the student route guard |
| Frontend lint and build | Passed |
| NuGet and npm vulnerability audits | Zero known vulnerabilities reported |

The last browser run verified question and subject deletion after the CORS policy gained DELETE. The previously running development backend used its original Debug build. Restart that process with the current code before manual local verification.

### Manual verification

1. Build with `dotnet build --configuration Release`. For a throwaway verification environment, use the isolated database described in [HOW-TO-RUN](HOW-TO-RUN.md). Run `powershell.exe -NoProfile -File tests/Run-Phase4.ps1 -Configuration Release -Browser` to start isolated servers and exercise both phases.
2. On an instance pointed at a disposable database, sign in as Administrator. Open Subjects, create a distinct subject, then edit it and select an active examiner under Assigned examiners.
3. Open Question Bank, create a question with four different options and select one correct radio. Filter by its subject and difficulty, edit the correct answer, and reopen the editor to verify the replacement.
4. Try deleting the subject while its question exists. Expect a conflict. Delete the question, then the unreferenced subject.
5. Sign in as the assigned examiner and verify that only assigned subjects and questions are listed. Sign in as a student and verify that neither management link appears. The API suite verifies that direct requests are denied.

Phase 5 details remain in [API contracts](API-DOCUMENTATION.md), [security](SECURITY.md) and [database design](ER-DIAGRAM.md).

## Phase 6 checkpoint

Implemented on feature/exams. The API supports draft CRUD, question and student selection, eligible lookup, review and transactional publication. The React editor groups details, questions, marking, schedule, students and review. Status badges come from the server. Times are displayed in the browser timezone. Draft writes take marks from the bank and save them with the selection. Publication validates that saved configuration and the current eligibility of assigned students before locking it.

An examiner must own the exam and hold the current subject grant. Administrators have global access. Student callers receive 403 from the management API. No exam response contains answer options or correctness flags. The existing database schema and freeze triggers are unchanged. The application enforces eligibility and protects published assignments through its write workflow. This phase adds no migration.

### Executed evidence

| Check | Result |
| --- | --- |
| `dotnet build -c Release --no-restore` | Passed with zero warnings and errors |
| xUnit, using the Release test runner | 12 passed, including ownership, invalid inputs, publication races and server-time boundaries |
| Phase 3 PostgreSQL integrity script | 27 passed in the isolated database |
| Chrome Playwright, using the Release browser runner | Seven passed, including creating and publishing an exam through the UI at mobile width |
| `npm run build` and `npm run lint` | Passed |
| Transitive NuGet audit and npm audit | Zero known vulnerabilities reported |
| Postman collection and environment | JSON parsed. Execution in Postman remains unverified. |

### Manual verification

1. Use a disposable local database for publication smoke tests. Configure its connection privately in the backend process, apply the existing migrations with `dotnet ef database update --project backend -- --environment Development`, and initialize local demo users if needed with `dotnet run --project backend -- --SeedDemo=true`.
2. Start `dotnet run --project backend --launch-profile http` and `npm.cmd --prefix frontend run dev` in separate terminals. Open `http://localhost:5173` and sign in as Administrator.
3. Create a subject and grant an examiner access. Create a question under that subject with four different options and one correct answer. Open Examinations, choose Create examination and select that subject.
4. Select the question and an active student. Enter passing marks within the calculated total, a start before a future end, and an optional positive duration. Save the draft. Review the scheduled timezone, marks and selected students.
5. Choose Publish examination and confirm. For a future start the badge reads Upcoming. Verify the published view has no edit or delete actions. Refresh after a schedule boundary to load the current server-derived status.
6. Sign in as the examiner. On the shared subject, create and open the examiner's own draft. Verify the administrator's exam is absent. Sign in as student and verify the Examinations management link is absent.

The browser runner uses examsphere_browser_test and keeps published fixtures there. The xUnit suite uses examsphere_phase4_test. The exam list and review show a status snapshot from the latest API request. Student exam delivery and attempt execution are deferred to Phase 7, pending approval.

## Phase 7 and 8 recovery checkpoint

The interrupted feature/exams work is preserved on branch feature/exams. The student portal now has dashboard, assigned-examination, workspace and published-results routes. The backend has assignment-gated attempt start/resume, server-calculated deadlines, answer persistence and manual or automatic finalization.

Answer changes require an active attempt owned by the authenticated student, a deadline before the answer is saved, and a question/option pair belonging to the examination. Attempts are serialized through the exam assignment row; repeated start calls resume the existing attempt, and answer and submission writes cannot change a finalized attempt.

Expired attempts are reconciled by a scoped ASP.NET Core BackgroundService every five seconds and after restart through the reconcile scope. Manual submission and expiry share AttemptFinalizer and create one result in the same transaction as attempt submission. Scoring uses immutable published exam-question marks and option correctness. Unanswered questions use the configured unpublished-exam unanswered mark.

The migration 20261215102446_AttemptScoreSummary adds nullable attempt score summary fields and increases AwardedMarks precision. EF Core reported no pending model changes after the migration.

Verified on 15 December 2026:

| Check | Result |
| --- | --- |
| Release backend build | Passed, zero warnings and errors |
| Frontend build | Passed |
| Frontend lint | Passed with one existing Fast Refresh warning in StudentPages |
| Dedicated isolated xUnit suite | 12 passed, zero failed |
| EF pending model check | No pending model changes |
| NuGet vulnerability audit | No vulnerable packages |
| npm audit | Zero vulnerabilities |

The direct dotnet test command requires DATABASE_CONNECTION_STRING to target the dedicated test database and fails safely otherwise. The dedicated Run-Phase4.ps1 runner supplies that isolated database and passed 12 tests. Student attempt, answer, expiry and browser recovery tests remain to be executed against disposable data.

## Dashboard root-cause recovery

Live reproduction showed `POST /api/auth/login` returning 200 and `GET /api/student/dashboard` returning 500. The development database was `examsphere`, but it contained only migrations through 20261215093715 and was missing the existing `20261215102446_AttemptScoreSummary` migration. EF model properties `TotalQuestions`, `AnsweredQuestions` and `CorrectAnswers` therefore referenced nonexistent columns.

The migration was first validated on `examsphere_phase4_test`, where the empty-dashboard regression passed. With owner approval, 20261215102446 was applied to `examsphere`. Verification confirmed migration history and all three columns. The live dashboard now returns HTTP 200 with real zero values for an empty student account.

## Phase 9 checkpoint

The existing `ExamActivityLogs` table is reused without a new migration. Student attempt events are accepted only for the authenticated active attempt before its deadline. Browser events are deduplicated within a two-second window. Management routes require administrator or authorized examiner scope. The React workspace records visibility, blur, fullscreen, copy, paste and context-menu events and removes listeners on unmount or finalization. The monitoring page shows server-side summary counts and paginated records.

## Phase 10 checkpoint

Administrator and Examiner role dashboards now use database-backed `/api/dashboard/administrator` and `/api/dashboard/examiner` endpoints. The service calculates role scope, published-exam lifecycle counts, assignments, attempts, results and monitoring totals using EF Core async queries. Examiner totals are restricted to owned examinations and current subject grants.

React login redirects Administrator to `/admin/dashboard` and Examiner to `/examiner/dashboard`. Both dashboards show lifecycle, participation, result status, recent examinations, monitoring activity and quick actions.

Verified on 15 December 2026:

| Check | Result |
| --- | --- |
| Backend Release build | Passed, zero warnings/errors |
| Frontend build | Passed |
| Frontend lint | Passed |
| Isolated dashboard and authorization tests | 14 xUnit tests passed |
| Live administrator dashboard | HTTP 200 |
| Live examiner dashboard | HTTP 200 |
| Student administrator dashboard access | HTTP 403 |

No migration or new package was required.

## Phase 11 final verification

The project was verified against the actual development database and isolated test databases. Migration history contains all four migrations, including 20261215102446_AttemptScoreSummary. EF Core reports no pending model changes.

Final release backend build, frontend production build and frontend lint passed. The isolated xUnit suite passed 15 tests, including dashboard authorization and an active-attempt automatic-finalization test. Playwright passed 7 tests after route assertions were updated for Phase 10 dashboards. The PostgreSQL integrity script passed all 27 assertions. NuGet and npm audits reported no known vulnerabilities.

Live smoke verified API health and Swagger. Postman collection and environment JSON parsed successfully, but no external Postman runner execution was available.

## Final handoff status

- The Development-only, idempotent demo seed ran twice against the
  local `examsphere` database. It added 14 demo users, four subjects,
  40 questions, six examinations, 15 historical results and 90
  synthetic monitoring events. Re-running it did not duplicate the
  seeded records or overwrite existing demo passwords.
- Live administrator, examiner and student dashboards returned HTTP
  200. The student management-dashboard request returned HTTP 403.
  The primary student retained available exams and a published result.
- Seventeen real application screenshots were captured. The
  automatic-submission screenshot was not completed before the
  handoff; automatic finalization remains covered by the existing
  focused test.
- `git diff --check` and local JSON parsing for both Postman files
  passed. The Postman CLI is not installed, so collection execution
  remains unverified. External background-worker restart recovery
  also remains unverified.
- The final build/test process was interrupted while the submission
  was being prepared. Previously recorded Phase 11 Release builds,
  lint and tests passed; the demo seeder was subsequently built and
  executed as part of the actual seed run.
- GitHub CLI authentication was unavailable. Repository visibility
  was confirmed using anonymous GitHub metadata, but collaborator
  access could not be verified. No commit or push had been made at
  the time this handoff was written.
