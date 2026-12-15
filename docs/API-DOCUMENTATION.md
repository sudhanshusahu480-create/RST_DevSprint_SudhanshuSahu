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

### Login request and response

```http
POST /api/auth/login
Content-Type: application/json
```

```json
{
  "email": "student@examsphere.test",
  "password": "<local-demo-password>"
}
```

Successful login returns HTTP 200. The token below is a placeholder;
never copy a real token into documentation or a checked-in file.

```json
{
  "accessToken": "<issued-jwt>",
  "expiresAtUtc": "2026-12-15T10:15:00Z",
  "user": {
    "id": 42,
    "email": "student@examsphere.test",
    "displayName": "Demo Student",
    "role": "Student",
    "isActive": true,
    "createdAtUtc": "2026-12-15T09:00:00Z"
  }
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

The Phase 7-8 folder is stateful and runs in sequence. Set `studentEmail`
and `studentPassword` to a secondary demo student (for example
`student10@examsphere.test`) so the primary student's fresh attempts
remain available for a demonstration. It lists exams, exercises the
upcoming-window rejection, starts an available exam, saves an answer,
submits and verifies a post-finalization answer rejection. The
management-results folder expects `managementEmail` and
`managementPassword` for an Administrator or authorized Examiner.
These requests change local demonstration records; use only the local
development database.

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

## Phase 6 examination management

All routes require an active administrator or examiner session. Administrators have global access. Examiners need both ownership of an existing exam and a current grant for its subject. Creating an exam assigns ownership to the caller. The API returns 404 for an out-of-scope exam and 403 for authenticated students. The management API includes no correct-answer flags or option content.

| Method | Route under /api/exams | Request and success |
| --- | --- | --- |
| GET | / | Search title with search and filter with subjectId and status. A 200 includes items, total, page, pageSize and serverTimeUtc. |
| GET | /{id}, /{id}/review | A 200 includes the exam summary, description, instructions, duration, marking, selected questions, students, publicationIssues and serverTimeUtc. |
| POST | / | Create a draft. Returns 201, its details and a Location header. |
| PUT | /{id} | Replace the draft details and selections. Returns 200 with the updated review. |
| DELETE | /{id} | Delete a draft and its selections. Returns 204. |
| GET | /question-choices | Required subjectId, optional search and difficulty. Returns a page of eligible question IDs, prompts, difficulty and marks. |
| GET | /eligible-students | Required subjectId and optional search over student name or email. Returns a page of active student IDs, names and emails. |
| PUT | /{id}/questions | Replace the ordered questionIds and passingMarks. An omitted ID is removed. Returns 200 with the updated review. |
| PUT | /{id}/students | Replace studentIds. An omitted ID is removed. Returns 200 with the updated review. |
| POST | /{id}/publish | Publish a valid saved draft. Returns 200 with the published review. |

Lists use the existing page and pageSize parameters. Page sizes range from 1 to 100 and default to 10. Search is at most 150 characters. Draft fields are title (required, at most 200), description (at most 2,000), instructions (at most 4,000), subjectId, startsAtUtc, endsAtUtc, optional durationMinutes, passingMarks, unansweredQuestionMarks, questionIds (up to 500) and studentIds (up to 2,000). Send UTC timestamps with a Z suffix. Marks are decimal values with up to two fractional digits. Unanswered marks default to zero, may be negative, and cannot exceed the smallest selected question value. The server calculates totalMarks. Input containing totalMarks, ownerId or publication fields is rejected.

An empty draft can be saved with no questions or students and zero passing marks. Publication requires at least one valid question, at least one assigned student, all assignments still eligible, and an end time in the future. Invalid input returns 400. Incomplete, already published or otherwise conflicting operations return 409. A successful publication is permanent. An unauthenticated call returns 401.

## Phase 7 and 8 student attempts and results

The following routes require an active signed-in Student session.

| Method and route | Success |
| --- | --- |
| GET /api/student/dashboard | Real assigned, available, upcoming, completed and published-result data |
| GET /api/student/exams | Assigned published examinations with attempt-derived status |
| POST /api/student/exams/{id}/start | Creates or resumes the single eligible attempt |
| GET /api/student/exams/{id}/attempt | Resumes the attempt and saved answers with the original deadline |
| PUT /api/student/exams/{id}/answers/{questionId} | Persists or clears a selected option |
| POST /api/student/exams/{id}/submit | Finalizes and scores the attempt |
| GET /api/student/results | Paginated published results owned by the student |
| GET /api/student/results/{id} | One published result owned by the student |

Management result routes require Administrator or Examiner authorization. Examiners receive only examinations they own and are currently authorized to manage.

| Method and route | Success |
| --- | --- |
| GET /api/results | Paginated authorized results |
| GET /api/exams/{examId}/results | Paginated authorized results for one examination |
| GET /api/results/{id} | One authorized result |
| POST /api/results/{id}/publish | Publishes one authorized result |

Answer mutations reject cross-student access, unassigned or unpublished examinations, invalid questions/options, completed attempts and mutations at or after the attempt deadline. Repeated submission is idempotent. Unpublished results are never included in student responses.

### Student attempt request and response examples

Start an assigned examination only after its scheduled start and before
its scheduled end. A successful start returns HTTP 200 and creates or
resumes the student's attempt:

```http
POST /api/student/exams/101/start
Authorization: Bearer <access_token>
```

```json
{
  "id": 501,
  "title": "Cybersecurity Assessment",
  "status": "In Progress",
  "deadlineAtUtc": "2026-12-15T10:30:00Z",
  "serverTimeUtc": "2026-12-15T10:00:00Z",
  "questions": [
    {
      "id": 301,
      "prompt": "Which property keeps information available to authorized users?",
      "marks": 3.0,
      "options": [
        { "id": 901, "text": "Availability" },
        { "id": 902, "text": "Integrity" },
        { "id": 903, "text": "Confidentiality" },
        { "id": 904, "text": "Non-repudiation" }
      ],
      "selectedOptionId": null
    }
  ],
  "publishedResultId": null
}
```

The actual response contains the examination's options but no correctness
flags or answer key. Save an answer with HTTP 204:

```http
PUT /api/student/exams/101/answers/301
Authorization: Bearer <access_token>
Content-Type: application/json
```

```json
{ "selectedOptionId": 901 }
```

Manual submission returns HTTP 204:

```http
POST /api/student/exams/101/submit
Authorization: Bearer <access_token>
```

A repeated submission is idempotent and also returns HTTP 204. An answer
write after finalization returns HTTP 409. Starting before the scheduled
window or after it closes returns HTTP 409; a missing/invalid token returns
HTTP 401, and invalid input returns HTTP 400.

### Result response example

`GET /api/student/results?page=1&pageSize=10` returns only results already
published to the authenticated student:

```json
{
  "items": [
    {
      "id": 801,
      "examId": 101,
      "examTitle": "Cybersecurity Assessment",
      "subject": "Cybersecurity Fundamentals",
      "studentId": 42,
      "studentName": "Demo Student",
      "examDate": "2026-12-15T09:00:00Z",
      "submittedAtUtc": "2026-12-15T09:25:00Z",
      "submissionReason": "Manual",
      "published": true,
      "awardedMarks": 24.00,
      "totalMarks": 30.00,
      "percentage": 80.0000,
      "passed": true,
      "totalQuestions": 10,
      "answered": 9,
      "correct": 8,
      "unanswered": 1,
      "incorrect": 1
    }
  ],
  "total": 1,
  "page": 1,
  "pageSize": 10
}
```

## Phase 9 browser activity monitoring

| Method and route | Authorization | Success |
| --- | --- | --- |
| POST /api/attempts/{attemptId}/activity | Student | Records one bounded, allowlisted event for the student's active attempt |
| GET /api/exams/{examId}/activity | Administrator or authorized Examiner | Paginated activity and summary counts for the examination |
| GET /api/attempts/{attemptId}/activity | Administrator or authorized Examiner | Paginated activity for one authorized attempt |

## Phase 10 role dashboards

| Method and route | Authorization | Success |
| --- | --- | --- |
| GET /api/dashboard/administrator | Administrator | Global database-backed role dashboard |
| GET /api/dashboard/examiner | Examiner | Dashboard scoped to owned examinations and subject grants |

Both responses include lifecycle counts, participation, attempt and result totals, pass/fail totals, monitoring totals, recent examinations and recent activity. Empty data is represented by zero counts and empty arrays.

Event values are `TabSwitch`, `WindowBlur`, `FullscreenExit`, `Copy`, `Paste`, and `ContextMenu`. Cross-student, expired and finalized writes are rejected. Repeated identical events are deduplicated inside a two-second window. Monitoring does not expose clipboard content or calculate punishment.

Lifecycle status is Draft while unpublished. For published exams, Upcoming means server time is before start, Active covers the start instant up to the end instant, and Completed starts at end.
