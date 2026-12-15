
# ExamSphere
### Online Examination & Monitoring System

Developed by Sudhanshu Sahu
RST DevSprint — .NET Competition
Individual Participation

[GitHub repository](https://github.com/sudhanshusahu480-create/RST_DevSprint_SudhanshuSahu)

## Project Overview

ExamSphere is a full-stack online examination and
monitoring platform designed to help educational
institutions conduct scheduled examinations,
manage question banks, evaluate student submissions,
and review browser activity during examinations.

The application provides separate portals for
Administrators, Examiners, and Students with
server-side authorization and examination control.

## Problem Statement

Educational institutions require a reliable system
to manage online examinations, enforce examination
schedules, preserve student answers, automatically
evaluate submissions, and monitor examination
activity.

ExamSphere addresses these requirements through
a centralized, database-backed examination platform
built using the .NET ecosystem.

## Key Features

### Administrator
- Manage user accounts and roles.
- Activate and deactivate users.
- Manage subjects and examiner assignments.
- Manage questions and examinations.
- Review student participation and results.
- Publish examination results.
- Review browser activity logs.
- Access system-wide dashboard statistics.

### Examiner
- Access authorized subjects.
- Manage subject-specific question banks.
- Create and schedule examinations.
- Assign eligible students.
- Review examination submissions.
- Publish authorized examination results.
- Review student browser activity.
- Access scoped dashboard statistics.

### Student
- Secure email and password authentication.
- Personalized examination dashboard.
- View assigned examinations.
- Start examinations within permitted schedules.
- Navigate between questions.
- Save, update and clear answers.
- Server-synchronized countdown.
- Resume existing attempts after re-login.
- Manual and automatic submission.
- View published examination results.

## Automatic Examination Evaluation

The backend evaluates submitted MCQ answers using
server-side question data.

The system calculates obtained marks, percentage,
and pass/fail status.

Examination deadlines are controlled by the server.

When a duration is configured:

Deadline = Minimum of scheduled examination end
and attempt start time plus duration.

A background worker processes expired attempts
and uses the shared finalization and scoring logic.

Database constraints and transactional operations
help prevent duplicate attempts and results.

## Browser Activity Monitoring

During active examinations, the application records
selected browser activities, including:

- Tab visibility changes.
- Window focus loss.
- Fullscreen exits.
- Copy and paste events.
- Context menu activity.

Activity records are available to authorized
administrators and examiners for review.

Browser monitoring is best-effort and does not
constitute definitive evidence of cheating.

The application does not capture clipboard contents,
webcam footage or microphone recordings.

## Technology Stack

| Component | Technology |
|-----------|------------|
| Language | C# and TypeScript |
| Backend | ASP.NET Core Web API |
| Framework | .NET 10 |
| Frontend | React, TypeScript, Vite |
| Database | PostgreSQL |
| ORM | Entity Framework Core |
| Authentication | JWT |
| API Documentation | Swagger / OpenAPI |
| API Testing | Postman |
| Backend Testing | xUnit |
| Browser Testing | Playwright |
| Version Control | Git and GitHub |

## System Architecture

The application follows a layered architecture.

React Frontend
    -> ASP.NET Core Controllers
    -> Application Services
    -> Entity Framework Core
    -> PostgreSQL

Controllers handle HTTP requests.
Services enforce business rules and authorization.
Entity Framework Core manages database access.

The backend also includes a background service
responsible for processing expired examination
attempts.

See [Architecture Documentation](docs/ARCHITECTURE.md).

## Prerequisites

- .NET 10 SDK
- Node.js and npm
- PostgreSQL
- Entity Framework Core CLI
- Git
- Visual Studio Code or another suitable IDE
- Postman for API testing

## Installation

Clone the repository:

```bash
git clone https://github.com/sudhanshusahu480-create/RST_DevSprint_SudhanshuSahu.git
cd RST_DevSprint_SudhanshuSahu
```

Restore backend dependencies:

```bash
dotnet restore backend
```

Install frontend dependencies:

```bash
npm --prefix frontend ci
```

Create a PostgreSQL database named examsphere.

Configure the backend database connection and JWT
settings using .NET User Secrets.

Refer to the configuration keys and initialization
instructions in docs/HOW-TO-RUN.md.

Do not commit database credentials or JWT secrets.

Apply database migrations:

```bash
dotnet ef database update --project backend
```

## Running the Application

Backend:

```bash
dotnet run --project backend --launch-profile http
```

Frontend, in a separate terminal:

```bash
cd frontend
npm run dev
```

Application URLs:

- Frontend: http://localhost:5173
- Backend: http://localhost:5000
- Swagger: http://localhost:5000/swagger
- Health: http://localhost:5000/api/health

## Demo Accounts

The development environment includes 14 demo accounts:

| Role | Email |
|------|-------|
| Administrator | administrator@examsphere.test |
| Examiner | examiner@examsphere.test |
| Student | student@examsphere.test |
| Examiner | examiner2@examsphere.test |
| Examiner | examiner3@examsphere.test |
| Students | student2@examsphere.test through student10@examsphere.test |

The development initialization script generates
passwords for any missing demo accounts and stores
them in local .NET User Secrets. It preserves secret
values that are already configured. Never put demo
passwords or JWT secrets in Git.

## Reproducible Demonstration Data

After configuring PostgreSQL and the backend User
Secrets as described in [the setup guide](docs/HOW-TO-RUN.md),
run these commands from the repository root in PowerShell:

```powershell
.\backend\Initialize-Development.ps1
dotnet ef database update --project backend
dotnet build backend --configuration Release
dotnet run --project backend --configuration Release --no-build -- --SeedDemoData=true
```

The explicit seed command is Development-only,
targets the local `examsphere` database, and can be
run repeatedly. It adds demo records without deleting
the database or changing existing demo passwords.
Do not use it against production data.

The dataset includes four demo subjects, 40 questions,
six examinations, 15 historical results and 90
synthetic monitoring events. The primary Examiner
has access to all four demo subjects and owns the
demo examinations. Synthetic monitoring entries are
clearly labeled and are not evidence of real misconduct.
See the [demonstration guide](docs/DEMO-GUIDE.md)
for exam details and role-by-role walkthroughs.

To look up the demo credentials privately on the
machine where the seed was run:

```powershell
dotnet user-secrets list --project backend
```

Use only the `Demo:*:Email` and `Demo:*:Password`
entries for the account you need. This command also
prints other local settings, including secrets, so
keep its output private and do not paste it into Git,
chat, screenshots or issue reports. Existing account
passwords are not printed in this README.

Actual credentials must be provided securely
during evaluation and must not be committed
to the public repository.

## API Overview

| Module | Endpoint |
|--------|----------|
| Authentication | POST /api/auth/login |
| Current User | GET /api/auth/me |
| Users | /api/users |
| Subjects | /api/subjects |
| Questions | /api/questions |
| Examinations | /api/exams |
| Student Dashboard | GET /api/student/dashboard |
| Administrator Dashboard | GET /api/dashboard/administrator |
| Examiner Dashboard | GET /api/dashboard/examiner |
| Student Attempts | /api/student/exams |
| Student Results | GET /api/student/results |
| Activity Submission | POST /api/attempts/{attemptId}/activity |
| Exam Activity | GET /api/exams/{examId}/activity |
| Attempt Activity | GET /api/attempts/{attemptId}/activity |

The complete endpoint contracts, request bodies,
responses, authorization requirements and error
codes are available in Swagger and the API
documentation.

Protected endpoints require:

Authorization: Bearer <access_token>

Example authentication request:

POST /api/auth/login

```json
{
  "email": "student@examsphere.test",
  "password": "<local-demo-password>"
}
```

See [API Documentation](docs/API-DOCUMENTATION.md).

The API also has runnable examples in the
[Postman collection](postman/ExamSphere.postman_collection.json)
and a blank local-only
[Postman environment template](postman/Local.postman_environment.json).
Swagger is available at [http://localhost:5000/swagger](http://localhost:5000/swagger)
when the Development backend is running.

## Database Schema

The relational database includes the following
core entities:

- Users
- Subjects
- Questions
- QuestionOptions
- Examinations
- ExamQuestions
- ExamAssignments
- ExamAttempts
- StudentAnswers
- ExamResults
- ExamActivityLogs

Additional relationships support examiner subject
assignments and application integrity.

Entity Framework Core migrations maintain the
database schema.

See [ER Diagram](docs/ER-DIAGRAM.md).

The four applied migrations are in
[backend/Migrations](backend/Migrations/). The schema guide lists
physical PostgreSQL column types, keys and foreign-key relationships.

## Application Screenshots

Screenshots below were captured from the running application at a
1440x900 desktop viewport with the populated local PostgreSQL database.
Long pages use full-page captures at the same desktop width.
Demo identities and records are fictional; no credentials or tokens
appear in the images.

### A. Authentication

#### Login
![ExamSphere login](docs/screenshots/01-login.png)

### B. Administrator Portal

#### Administrator dashboard
![Administrator dashboard with live statistics](docs/screenshots/02-admin-dashboard.png)

#### User management
![Administrator user directory](docs/screenshots/03-user-management.png)

#### Subject management
![Subjects and examiner assignments](docs/screenshots/04-subject-management.png)

#### Question bank
![Populated multiple-choice question bank](docs/screenshots/05-question-bank.png)

#### Question editor
![Question editor showing four options and the correct-answer selector](docs/screenshots/06-question-editor.png)

#### Examination management
![Examination list with lifecycle statuses](docs/screenshots/07-examination-management.png)

#### Examination editor
![Draft examination configuration, questions, schedule and assignments](docs/screenshots/08-examination-editor.png)

### C. Examiner Portal

#### Examiner dashboard
![Scoped examiner dashboard](docs/screenshots/09-examiner-dashboard.png)

### D. Student Portal

#### Student dashboard
![Student dashboard with assigned examinations and published results](docs/screenshots/10-student-dashboard.png)

#### Student examinations
![Available, upcoming and completed assigned examinations](docs/screenshots/11-student-examinations.png)

#### Student results
![Published marks and pass or fail result](docs/screenshots/16-student-results.png)

### E. Examination Workspace

#### Active examination
![Active examination workspace with questions, answer navigation and timer](docs/screenshots/12-examination-workspace.png)

### F. Monitoring and Results

#### Browser activity warning
![Actual context-menu activity warning during an active attempt](docs/screenshots/13-monitoring-warning.png)
This warning was triggered by a demonstration browser interaction.
Seeded monitoring events and scripted demonstration activity are not
evidence of real student misconduct.

#### Monitoring dashboard
![Authorized browser activity records and event summaries](docs/screenshots/14-monitoring-dashboard.png)
The displayed historical activity is synthetic demonstration data.

#### Result management
![Examiner result review and publication status](docs/screenshots/15-result-management.png)
Historical scores shown here are generated demonstration results.

## Security

- Password hashing.
- JWT-based authentication.
- Server-side role authorization.
- Resource ownership validation.
- Server-controlled examination deadlines.
- Protection against unauthorized result access.
- Server-side scoring.
- Database integrity constraints.
- Centralized error handling.
- Parameterized database queries.
- Local secret management.

Correct answers are not exposed through
student-facing examination APIs.

## Testing and Verification

Final development verification:

| Verification | Result |
|--------------|--------|
| Backend Release Build | Passed |
| Frontend Production Build | Passed |
| ESLint | Passed |
| xUnit Tests | 15 passed |
| Playwright Tests | 7 passed |
| PostgreSQL Integrity Assertions | 27 passed |
| Automatic Finalization Test | Passed |
| NuGet Vulnerability Audit | No known vulnerabilities |
| npm Vulnerability Audit | No known vulnerabilities |
| Live administrator dashboard | HTTP 200 |
| Live examiner dashboard | HTTP 200 |
| Live student dashboard and results | HTTP 200 |
| Student access to management dashboards | HTTP 403 |
| Swagger | HTTP 200 |
| Database Migrations | Four applied |
| Pending EF Model Changes | None |
| Postman JSON validation | Passed |

The final development suite reported 15 xUnit tests, 7 Playwright
tests and 27 PostgreSQL integrity assertions passing. The automatic
finalization test passed. The demonstration seed was executed twice
with stable counts: 14 users, four demonstration subjects, 40
questions, six examinations, 15 historical results and 90 labeled
synthetic monitoring events.

External Postman collection execution and
background-worker restart recovery remain
unverified.

## Documentation

- [API Documentation](docs/API-DOCUMENTATION.md)
- [Database ER Diagram](docs/ER-DIAGRAM.md)
- [System Architecture](docs/ARCHITECTURE.md)
- [Setup Guide](docs/HOW-TO-RUN.md)
- [Security](docs/SECURITY.md)
- [Demonstration Guide](docs/DEMO-GUIDE.md)
- [Viva Preparation](docs/VIVA-PREPARATION.md)
- [Backend environment example](backend/.env.example)
- [Frontend environment example](frontend/.env.example)
- [Backend environment reference](docs/backend-env-example.env)
- [Frontend environment reference](docs/frontend-env-example.env)

## Known Limitations

- Browser monitoring is best-effort.
- Refresh may require re-authentication.
- Saved examination state is restored from
  the server after successful re-authentication.
- External Postman collection execution remains
  unverified.
- Background-worker restart recovery requires
  additional verification.
- An automatic-submission screenshot was not
  captured; automatic finalization is covered
  by the existing focused test.
- The role dashboard lifecycle totals include
  published examinations; the single draft is
  visible in examination management but excluded
  from that dashboard total.
- The official problem-statement PDF was not
  present in the supplied repository workspace;
  documentation was checked against the pasted
  submission requirements.

## Future Improvements

- Secure persistent session management.
- Advanced examination analytics.
- Accessibility enhancements.
- Improved monitoring reliability.
- Distributed background job processing.
- Cloud deployment and horizontal scaling.
- Additional automated browser test coverage.

## Developer

Sudhanshu Sahu

B.Tech Computer Science and Engineering
Specialization: Cybersecurity

Developed for RST DevSprint as an individual
full-stack .NET competition project.
