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
