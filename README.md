
# ExamSphere
### Online Examination & Monitoring System

Developed by Sudhanshu Sahu
RST DevSprint — .NET Competition
Individual Participation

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

The development environment supports the following
demonstration accounts:

| Role | Email |
|------|-------|
| Administrator | administrator@examsphere.test |
| Examiner | examiner@examsphere.test |
| Student | student@examsphere.test |

Demo passwords are configured locally using the
development initialization process.

Refer to docs/HOW-TO-RUN.md for initialization
instructions.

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
| Swagger | HTTP 200 |
| Database Migrations | Four applied |
| Pending EF Model Changes | None |
| Postman JSON Validation | Passed |

These results reflect the final development
verification report.

External Postman collection execution and
background-worker restart recovery remain
unverified.

## Screenshots

Actual application screenshots should be placed
in docs/screenshots/ and linked here.

Recommended screens:

- Login
- Administrator dashboard
- Examiner dashboard
- Student dashboard
- Question bank
- Examination creation
- Active examination workspace
- Browser monitoring
- Published examination result

Screenshot capture remains a manual submission task.

## Documentation

- [API Documentation](docs/API-DOCUMENTATION.md)
- [Database ER Diagram](docs/ER-DIAGRAM.md)
- [System Architecture](docs/ARCHITECTURE.md)
- [Setup Guide](docs/HOW-TO-RUN.md)
- [Security](docs/SECURITY.md)
- [Demonstration Guide](docs/DEMO-GUIDE.md)
- [Viva Preparation](docs/VIVA-PREPARATION.md)

## Known Limitations

- Browser monitoring is best-effort.
- Refresh may require re-authentication.
- Saved examination state is restored from
  the server after successful re-authentication.
- External Postman collection execution remains
  unverified.
- Background-worker restart recovery requires
  additional verification.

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
