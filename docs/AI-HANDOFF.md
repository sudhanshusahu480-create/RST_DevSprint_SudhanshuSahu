# ExamSphere handoff · 15 December 2026

Phase 4 is implemented on feature/auth. Owner review is pending. No commit or push was made.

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

Phase 6 is pending owner review. See [API contracts](API-DOCUMENTATION.md), [security](SECURITY.md) and [database design](ER-DIAGRAM.md).
