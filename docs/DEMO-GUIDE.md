
# ExamSphere — Demonstration Guide

## Prepare the Demonstration Database

The demo dataset is seeded explicitly in the
Development environment. From the repository root,
configure PostgreSQL and backend User Secrets using
the [setup guide](HOW-TO-RUN.md), then run:

```powershell
.\backend\Initialize-Development.ps1
dotnet ef database update --project backend
dotnet build backend --configuration Release
dotnet run --project backend --configuration Release --no-build -- --SeedDemoData=true
```

The final command is the repeatable seed command.
It only runs in Development and only against the
database named `examsphere`. It is additive and
idempotent: running it again does not duplicate its
demo records, reset the database or replace existing
demo passwords. Do not point it at production data.

To view account credentials locally, run
`dotnet user-secrets list --project backend` and
use the relevant `Demo:*:Email` and
`Demo:*:Password` entries. The command displays
private configuration in the terminal; do not share
its output or commit it.

### Demonstration Accounts

| Role | Email |
| --- | --- |
| Administrator | administrator@examsphere.test |
| Primary Examiner | examiner@examsphere.test |
| Examiner | examiner2@examsphere.test |
| Examiner | examiner3@examsphere.test |
| Primary Student | student@examsphere.test |
| Students | student2@examsphere.test through student10@examsphere.test |

### Included Data

- Four subjects: Cybersecurity Fundamentals,
  Computer Networks, Database Management Systems,
  and C# and .NET Fundamentals.
- 40 multiple-choice questions, with four options
  and one correct answer per question.
- Six examinations: Cybersecurity Assessment,
  Computer Networks Quiz, DBMS Assessment,
  C# Fundamentals, Cybersecurity Practice Test,
  and Automatic Submission Demo.
- 15 historical completed attempts and results,
  including published and unpublished results.
- 90 synthetic browser activity events linked to
  historical attempts. Their descriptions say they
  are synthetic and are not evidence of misconduct.

The primary Examiner is assigned all four demo
subjects and owns the six demo examinations.
Examiner2 and Examiner3 have access only to their
assigned subjects; they do not own the primary
Examiner's examinations.

## Introduction

ExamSphere is a secure online examination and
monitoring platform developed using ASP.NET Core,
React, Entity Framework Core and PostgreSQL.

It provides separate Administrator, Examiner
and Student portals.

## Demonstration Workflow

### 1. Administrator Portal

- Sign in as `administrator@examsphere.test`.
- Show the system dashboard.
- Show user and subject management.
- Show the question bank.
- Open the dashboard quick actions and review
  examination lifecycle, participation, results
  and synthetic monitoring summaries.
- Open the question bank to see the four demo
  subjects and their questions.

### 2. Student Portal

- Sign in as `student@examsphere.test`.
- Open My Examinations.
- Start Cybersecurity Assessment or Computer
  Networks Quiz while it is available.
- Select and save answers.
- Demonstrate the examination countdown.
- Switch browser tabs to demonstrate monitoring.
- Submit the examination.

### 3. Examiner Portal

- Sign in as `examiner@examsphere.test`.
- Show assigned subjects and examinations.
- Review the dashboard's scoped counts, recent
  examinations and monitoring activity.
- Review authorized browser activity and
  examination results.
- Publish a result when appropriate.
- Optionally sign in as Examiner2 or Examiner3
  to show that they cannot see the primary
  Examiner's examinations.

### 4. Student Results

- Return to the Student portal.
- Open My Results.
- Show the primary student's published historical
  result, obtained marks, percentage and pass/fail.
- The unpublished historical results are not
  returned by student result endpoints.

### 5. Automatic Finalization

1. Sign in as `student@examsphere.test` and open
   the available **Automatic Submission Demo**.
2. Start the exam. Its two-minute attempt timer
   begins when the attempt starts, not when the
   exam becomes available.
3. Keep the backend running and allow the attempt
   deadline to expire.
4. Refresh the student examination or results page
   to see the automatically finalized attempt and
   generated result.

The attempt deadline remains subject to the
examination's scheduled end time.

### 6. Technical Demonstration

Show:

- Swagger API documentation.
- PostgreSQL database schema.
- Entity Framework Core migrations.
- GitHub commit history.
- Architecture documentation.
- Automated test results.

## Key Technical Highlights

- Server-side examination scheduling.
- Persistent student answers.
- Role and resource-level authorization.
- Automatic examination finalization.
- Transactional scoring.
- Browser activity monitoring.
- Relational database integrity.

## Conclusion

ExamSphere demonstrates a complete examination
management workflow using a layered .NET
architecture and database-backed functionality.

Browser monitoring provides review signals,
not definitive proof of cheating.
