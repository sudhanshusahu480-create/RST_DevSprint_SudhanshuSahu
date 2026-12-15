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
