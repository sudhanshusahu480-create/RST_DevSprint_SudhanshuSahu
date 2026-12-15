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
