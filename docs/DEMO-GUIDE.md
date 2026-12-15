
# ExamSphere — Demonstration Guide

## Introduction

ExamSphere is a secure online examination and
monitoring platform developed using ASP.NET Core,
React, Entity Framework Core and PostgreSQL.

It provides separate Administrator, Examiner
and Student portals.

## Demonstration Workflow

### 1. Administrator Portal

- Sign in as Administrator.
- Show the system dashboard.
- Show user and subject management.
- Show the question bank.
- Create or open a demonstration examination.
- Assign Demo Student.
- Configure the schedule and publish.

### 2. Student Portal

- Sign in as Demo Student.
- Open My Examinations.
- Start an eligible examination.
- Select and save answers.
- Demonstrate the examination countdown.
- Switch browser tabs to demonstrate monitoring.
- Submit the examination.

### 3. Examiner Portal

- Sign in as an authorized Examiner.
- Show assigned subjects and examinations.
- Review recorded browser activity.
- Review calculated examination results.
- Publish the result.

### 4. Student Results

- Return to the Student portal.
- Open My Results.
- Show obtained marks, percentage and pass/fail.

### 5. Automatic Finalization

Create a separate short-duration examination.

Start the examination and allow the deadline
to expire while the backend remains running.

Show the automatically finalized attempt
and generated result.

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
