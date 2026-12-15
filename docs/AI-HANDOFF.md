# ExamSphere handoff

## Phase 3 status

Completed on 15 December 2026 on `feature/database`. Migration `20261215075449_InitialDatabase` is recorded in the existing local `examsphere` database on PostgreSQL 18.7. The database was empty of public tables before the migration. It now contains 11 application tables and EF Core's migrations history table. There are no seeded records. This work is in the working tree awaiting participant approval.

## Changes

- Added eleven EF Core entities, typed enums, explicit relationships, UTC timestamps, and decimal scoring. Mapped the entities in `AppDbContext` and registered Npgsql via dependency injection.
- Added a generated normalized email column and unique constraints for enrollment, attempts, answers, and results. Composite foreign keys validate that an answer's attempt, exam question, and selected option agree.
- Added PostgreSQL publication guards. Published exams use the same question content and marks throughout their lifetime. A published question can be reused, and a new bank question can carry a revision.
- The health endpoint checks actual PostgreSQL connectivity while retaining its existing fields. It reports database availability and handles timeouts without returning internal database details.
- Added backend environment templates and the [database reference](ER-DIAGRAM.md), [architecture notes](ARCHITECTURE.md), and [UI design specification](UI-DESIGN.md).

## Actual verification results

| Check | Result |
| --- | --- |
| `dotnet restore backend` | Succeeded. |
| `dotnet build backend --no-restore` | Succeeded with zero warnings and errors. |
| `dotnet list backend package --vulnerable --include-transitive` | No vulnerable packages reported by the configured source. |
| `npm audit` in `frontend` | Zero vulnerabilities reported. |
| EF Core initial migration generation and application | Both succeeded. PostgreSQL confirmed the migration ID in `__EFMigrationsHistory`. |
| EF Core pending model changes | None reported. |
| `backend/Tests/DatabaseIntegrity.sql` | All 27 assertions passed. The transaction rolled back. PostgreSQL reported zero user rows afterward. |
| Health API | HTTP 200 with the User Secrets connection, allowed frontend origin, and Swagger metadata. HTTP 503 with a generic response for both unreachable PostgreSQL and malformed environment configuration. |
| `npm run build` in `frontend` | Succeeded with TypeScript and Vite. |

## Remaining work and recommended next step

No Phase 3 requirements are outstanding. Once approved, Phase 4 can add authentication, password hashing, and role-based authorization. The question service in Phase 5 should validate the four-option and one-correct rule inside its save transaction, following the locking notes in the architecture document. Exam scheduling enforcement, finalization, grading, activity collection, and the frontend redesign belong to their later phases. When implementing grading, define the presentation of negative scores and rounding.
