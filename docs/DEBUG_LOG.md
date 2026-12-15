# Debug Log

## BUG-001 - Backend executable locked
Error: MSB3026, MSB3027, MSB3021
Cause: Existing backend process locked the executable.
Fix: Stop the process and rebuild.
Status: Resolved and verified.

## BUG-002 - NuGet dependency conflict
Error: NU1107
Cause: Conflicting Microsoft.OpenApi dependencies.
Fix: Removed Microsoft.AspNetCore.OpenApi and retained Swashbuckle.
Status: Resolved. Backend and Swagger are running.

## WARN-001 - Git line endings
LF/CRLF conversion warnings on Windows.
Status: Non-blocking.

## WARN-002 - ESLint deprecation
Status: Non-blocking. Review during final dependency checks.

## BUG-003 - Database probe timeout returned HTTP 500
An unreachable database caused Npgsql to throw a cancellation exception during the probe. The health endpoint now handles probe cancellation separately from client request cancellation. Verified HTTP 503 for an unreachable database and malformed configuration, and HTTP 200 for PostgreSQL with the local development configuration.

## VER-003 - PostgreSQL integrity test setup
PostgreSQL reported SQLSTATE `23001` when a referenced assignment was deleted. The test now checks the actual restrict violation and the specific foreign key. All 27 assertions passed. The test transaction rolled back, and the database was checked for leftover user fixtures.

## Phase 4 findings

- NuGet reported GHSA-jhxf-6qff-p2jg for transitive Microsoft.Bcl.Cryptography 10.0.2. Pinned 10.0.16 and restored both projects. The follow-up transitive audit and build were clean.
- A build during package changes reported RZ3600. A full solution restore followed by build succeeded. The original cause was not isolated.
- PostgreSQL listened on IPv4 and IPv6 wildcard addresses during inspection. Server and firewall changes require owner approval. See SECURITY.md.
- The HTTP development launch profile used port 5117 while Vite's environment example used 5000. Both now target port 5000. A local health request confirmed connectivity.

## Phase 5 findings

- An existing backend process held the Debug executable open. Migration generation, backend builds and integration tests used Release outputs.
- Changing the correct answer uses two writes inside one transaction to satisfy the immediate unique index while the deferred trigger checks the final set.
- Main database preflight found zero duplicate normalized subject names and zero questions with invalid option sets. The additive migration applied successfully.
- The existing CORS policy allowed the Phase 4 methods. Phase 5 adds DELETE to the same trusted-origin policy, with a preflight regression check.

## Phase 6 verification notes

- The existing schema and publication triggers supported Phase 6 without a migration.
- The browser test runner uses a separate disposable examsphere_browser_test database. Published browser fixtures retain their foreign keys and cannot interfere with the xUnit database cleanup.
- Shared pagination controls are explicit non-submit buttons so that paging through exam choices cannot submit the draft form.

## Phase 7 and 8 recovery verification

- The first frontend build after the interruption failed because student API methods and routes were not exposed. The missing methods, types and routes were connected to the existing backend contracts without replacing prior pages.
- The release backend build passed with zero warnings and errors. EF Core reported no pending model changes after migration 20261215102446_AttemptScoreSummary.
- The frontend release build passed. ESLint passed with one Fast Refresh warning in StudentPages.
- The dedicated isolated test runner passed 12 xUnit tests.
- NuGet and npm audits reported no known vulnerabilities.
- Student attempt end-to-end, browser timer recovery and background-worker restart tests remain pending.

## BUG-004 - Student dashboard HTTP 500

- Symptom: student login succeeded, while `/api/student/dashboard` returned HTTP 500.
- Root cause: the development `examsphere` database had not applied migration `20261215102446_AttemptScoreSummary`; `ExamResults` lacked `TotalQuestions`, `AnsweredQuestions` and `CorrectAnswers`.
- Failing operation: `ResultService.View` and dashboard result queries generated EF SQL for columns absent from the actual schema.
- Resolution: validated migration on `examsphere_phase4_test`, added an empty-dashboard regression, obtained owner approval, applied migration to `examsphere`, restarted backend and verified HTTP 200.
- Verification: 13 isolated xUnit tests passed; 7 isolated Chrome/Playwright tests passed; no Fast Refresh lint warning remained.
