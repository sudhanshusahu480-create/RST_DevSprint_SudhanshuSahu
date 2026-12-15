# ExamSphere API · Phase 4

Development base URL is `http://localhost:5000/api`. Send JSON using `Content-Type: application/json`. Protected calls require `Authorization: Bearer <accessToken>`. Send timestamps and consume response dates in UTC. All responses carry `X-Correlation-ID`. The API accepts roles Administrator, Examiner and Student. Unknown JSON properties are rejected.

## Contracts

| Method and path | Who | Request | Success |
| --- | --- | --- | --- |
| GET /health | Anonymous | None | 200 with status, application, timestamp and database. An unavailable database returns 503. |
| POST /auth/login | Anonymous | email (required, up to 254 characters), password (required, up to 128) | 200 with accessToken, expiresAtUtc and user |
| GET /auth/me | Signed in | None | 200 with current user |
| GET /users | Administrator | Optional query parameters below | 200 with items (users), total, page and pageSize |
| GET /users/{id} | Administrator | Integer user ID | 200 with user |
| POST /users | Administrator | displayName, email, role and password | 201 with active user and Location |
| PUT /users/{id} | Administrator | Complete displayName, email and role | 200 with updated user |
| PATCH /users/{id}/status | Administrator | isActive (required JSON boolean) | 200 with updated user |

A user has exactly these response fields. Example values illustrate the wire format.

```json
{
  "id": 42,
  "email": "learner@example.test",
  "displayName": "Alex Morgan",
  "role": "Student",
  "isActive": true,
  "createdAtUtc": "2026-12-15T09:00:00Z"
}
```

Profile fields are required. Use a nonblank displayName up to 150 characters, an email address up to 254 characters, and a role name. Initial passwords must be 15–128 characters. Passwords are write-only. Status changes use a separate endpoint. The directory accepts search (name or email substring up to 150 characters), role, isActive (true or false), page (1–1,000,000, default 1), pageSize (1–100, default 10). Results use ascending ID order.

## Errors

- 400 indicates invalid input or an HTTP request outside Development. Correct the request before retrying.
- 401 indicates failed sign-in or a missing, expired, revoked or invalid bearer token. 403 indicates insufficient permissions.
- 404 indicates an unknown user. 409 signals an existing normalized email or an attempt to remove the last active administrator.
- 429 indicates the login limit of 10 requests per client IP per one-minute fixed window. Wait up to one minute.
- 500 indicates an unexpected server failure. Record the correlation ID for support. Error responses use ProblemDetails with status and title. The health endpoint has its own availability response.

## Postman

Import both JSON files in `postman/`. Select the local environment. Set apiUrl, email, password, newEmail and initialPassword locally. Use a disposable test account for newEmail. Login stores token in the active environment. Create stores userId for the read, edit and status requests. Keep environment values private and clear them after testing. Run state-changing examples against an isolated test instance. Swagger UI is at `/swagger` during Development. Enter only the access token in Authorize.

## Phase 5 subject and question bank

Both resources support GET collection, GET by ID, POST, PUT by ID, and DELETE by ID at /api/subjects and /api/questions. POST returns 201 with a Location header, PUT and GET return 200, and DELETE returns 204.

| Resource | Administrator | Examiner | Student |
| --- | --- | --- | --- |
| Subjects | Global list, detail, create, update and delete | List and detail for assigned subjects | 403 |
| Questions | Global list, detail, create, update and delete | List, detail, create, update and delete within assigned subjects | 403 |

An unassigned examiner receives 404 for an individual resource outside their scope. List results omit unassigned content. Moving a question requires access to both the original and destination subjects. Questions linked to an examination cannot change subject or be deleted.

Subject bodies accept required name (1–120 characters), optional description (up to 1,000), and optional examinerIds (up to 100 distinct IDs). Omitting examinerIds preserves assignments on update. An empty array removes them all. Newly added assignees must be active examiners. Subject responses expose id, name, description and examinerIds. The last field is null for examiners.

Question bodies accept subjectId, prompt (1–4,000 characters), difficulty (Easy, Medium or Hard), marks (0.01–9999999999.99, up to two decimal places), and exactly four options with text (1–1,000 characters) and isCorrect (boolean). One option must be correct. Option order follows the request. Responses add id, subjectName and isFrozen. Only question management responses contain correctness flags.

Both lists accept search (maximum 150 characters), page (1–1,000,000), and pageSize (1–100, default 10). Subjects search by name. Questions search by prompt and accept subjectId and difficulty filters. Lists return items, total, page and pageSize. Invalid input returns 400. Duplicate subject names, references blocking deletion, frozen content and conflicting writes return 409. Missing authentication returns 401.

In Postman, sign in as an administrator and set subjectName to a unique disposable name. The Phase 5 folder captures subjectId and questionId from successful creates and includes duplicate, invalid-option, referenced deletion and anonymous requests.
