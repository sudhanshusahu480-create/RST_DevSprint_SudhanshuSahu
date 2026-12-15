# Phase 4 security review

## Threat model and trust boundaries

ExamSphere protects account credentials, privileges, personal information and future examination data. A visitor may automate login attempts. A student or examiner may edit a request, guess an administrator endpoint, submit unexpected fields, or reuse an old token. Concurrent administrators may attempt conflicting changes. A compromised browser or an exposed database connection could disclose account data.

The browser is untrusted. The API validates identity, permission and input on every protected request. Only the API and authorized operators should connect to PostgreSQL. The development server, application runtime, database operator and future reverse proxy are separate trust boundaries. CORS controls browser access to responses. Server authorization still applies to direct clients such as Postman.

## Implemented controls

- Login trims the email and uses PostgreSQL lowercase rules matching the computed normalized column. ASP.NET Core PasswordHasher generates salted hashes. Unknown accounts go through a dummy verification. Inactive, unknown and incorrect credentials receive the same failure. New accounts require a 15–128 character initial password. No public registration or password-return endpoint exists.
- The login endpoint allows 10 requests per remote IP per one-minute fixed window per process. It returns 429 when exhausted. The API issues HS256 bearer tokens with subject, role, security version, issuer, audience and expiry. The default lifetime is 15 minutes, configurable from 1 to 30 minutes with Jwt__Minutes. Clock skew allowance is zero. JWT_SECRET must be a Base64 encoding of 32–128 random bytes. The initializer generates 48 bytes with a cryptographic random generator. Startup rejects missing, short and trivially repetitive keys. Operators are responsible for randomness.
- The bearer handler checks the signature algorithm, signing key, issuer, audience, expiry and current user row. A change in role or activation through the service replaces the account version. Even restoring the old role or reactivating the account leaves earlier tokens invalid. The API's default policy requires authentication. Login and health opt into anonymous access. All directory operations require the Administrator policy. The current-user endpoint reads the validated identity.
- DTOs allow only expected properties. Services explicitly assign fields. PostgreSQL enforces email uniqueness. EF parameterizes user input. The fixed SQL advisory lock has no request parameters. Role and status changes acquire this lock inside a transaction before checking for another active administrator. All application writers must use this workflow. Direct database updates can bypass application rules.
- React renders text through normal JSX. Session state lives in memory. The client omits credentials cookies. Logout discards the local token, and reloading requires sign-in. The API applies no-store, nosniff, no-referrer and frame denial headers. Middleware generates structured logs with correlation IDs, method, endpoint and status. Unexpected failures expose a generic ProblemDetails response. Raw database and authentication log categories are suppressed.
- Environment settings override local User Secrets. Keep actual secrets out of source, Postman exports, browser storage, command arguments and diagnostics. User Secrets are local development storage and rely on the user's file permissions. Use a managed secret store for deployment.

## Network findings

The development API was observed on 127.0.0.1 and ::1 at port 5000. Vite listened on ::1 at 5173. The trusted development origin is http://localhost:5173. Browser tests used isolated loopback ports 5001 and 5174. Production requires an explicit HTTPS FrontendOrigin and rejects plain HTTP requests. Swagger is enabled only in Development.

**Open host issue.** Existing PostgreSQL 18 listened on 0.0.0.0 and :: at port 5432. Those wildcard bindings permit listening across interfaces. External reachability depends on the network, firewall and PostgreSQL access controls. No external probes were performed. Server configuration, administrator credentials and Windows firewall rules require separate owner approval. Before deployment, restrict PostgreSQL to loopback for a single-host installation or a private application subnet, restrict client authentication rules, and verify inbound firewall policy.

## Executed evidence on 15 December 2026

- Six xUnit integration tests passed against the isolated local PostgreSQL database. They cover successful login for all roles, failed and injection-like credentials, rate limiting, missing, malformed, expired and tampered tokens, role restrictions, inactive accounts, revocation across reactivation, account changes, field restrictions, conflict handling and simultaneous administrator removal. They also check CORS, development Swagger metadata, production HTTP rejection, health and sanitized errors.
- Four Chrome tests passed against the real API and separate database. They exercise native validation, keyboard controls, a failed network call, role landing pages, mobile logout, directory loading, search and filters, creation, editing, status changes and loss of the session after refresh.
- The 27 Phase 3 SQL assertions passed inside a rolled-back transaction in the test database. NuGet including transitive packages and npm reported zero known vulnerabilities. These are point-in-time checks. No formal penetration test or WCAG audit was performed.

## Remaining risks and deployment plan

1. Use a separate schema owner for migrations. Grant the runtime login only database CONNECT, schema USAGE, required table SELECT/INSERT/UPDATE, and required sequence USAGE. Restrict DELETE to operations justified by future features. Deny ownership, schema creation, superuser, role creation and database creation. Use a separate test identity. Verify grants, backups and encrypted database transport before deployment.
2. Terminate TLS at a trusted boundary and keep Kestrel HTTPS or configure forwarded headers for explicitly trusted proxies only. Use shared rate limits and account-aware abuse monitoring before scaling to multiple instances. Protect administrator accounts with MFA. Deliver initial passwords via a private channel and plan password rotation and recovery.
3. An already copied token can be replayed until expiry or a version change. Before examinations, implement secure session recovery with short-lived access tokens and server-controlled, rotated and revocable refresh sessions. For a refresh cookie use Secure, HttpOnly, appropriate SameSite policy, CSRF protection and reuse detection. Preserve answers on the server independently of the browser session.
4. Deploy a frontend Content Security Policy at the frontend host. Start in report-only mode with default-src 'self', script-src 'self', style-src 'self', font-src 'self', img-src 'self', object-src 'none', base-uri 'none', frame-ancestors 'none' and connect-src limited to the actual HTTPS API. Review violations before enforcing. In-memory tokens are still accessible to malicious code running on the page.
5. Review structured log retention, proxy redaction, signing-key rotation, production HTTPS behavior, standalone Postman requests, browser support and session expiry with real elapsed time before release. The tests exercise a signed expired token and simulated production hosting.

Guidance used for review includes [Microsoft JWT bearer validation](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) and [OWASP authentication guidance](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html).

## Phase 5 catalog authorization

Administrators manage all subjects and questions. Examiners read assigned subjects and manage only questions belonging to those subjects. Assignment changes are administrator-only and take effect on subsequent requests without token renewal. Student and anonymous callers are excluded from answer-bearing endpoints. For examiner requests, out-of-scope detail and mutation targets return 404. New subject grants require an active Examiner account. Account status and role checks still apply to every protected request. Correctness flags belong exclusively to the management DTOs. Future examination delivery needs a separate response contract without those flags.

The Phase 5 suite exercises assignment removal, scoped detail and mutations, student denial, database rollback and published immutability on the isolated PostgreSQL database.

## Phase 6 examination boundaries

The API checks both ownership and subject authorization for examiners. Sharing a subject grant does not expose a colleague's examination. The same scope applies to reads, review, selection, assignment, publication and deletion. Lookup endpoints require the same management role and a subject grant. Students and anonymous users cannot reach these endpoints. Student lookup returns name, ID and email to authorized managers for selection.

Only submitted draft fields are bound. The API calculates marks and controls ownership, publication and time. Validation rechecks the caller's current account version, role and activity under the shared write lock. Publication rechecks assignment eligibility, selected questions and server time in that transaction. Responses expose no answer options or keys. Draft-only writes fail after publication. Database operators can still bypass application-only assignment rules with direct database writes and should use the application workflows.

## Phase 7 and 8 attempt boundaries

Student attempt routes require the Student role and the bearer handler's active account and SecurityVersion checks. The portal verifies the student's assignment on every operation. The assignment lock prevents concurrent duplicate start, answer and finalization writes. Foreign keys prevent answers from mixing attempts, examinations, questions and options, while deadline checks prevent mutations after expiry.

Only the server creates ExamResult scores. It reads published exam-question marks and option correctness and never accepts awarded marks or pass state from the client. Result visibility filters by student ownership or examiner/administrator scope. Unpublished marks remain unavailable to students.

## Phase 9 monitoring boundaries

Students may record events only for their own active attempt before the server deadline. Event type values are allowlisted and warning text is bounded. The API does not accept student, examiner or examination ownership fields. Examiner log reads require current ownership and subject authorization; administrators are global. Browser copy/paste handling records only event metadata, never clipboard content.
