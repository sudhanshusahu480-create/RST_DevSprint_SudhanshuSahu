# ExamSphere Viva Preparation

## Core choices

- ASP.NET Core provides typed controllers, dependency injection and JWT middleware.
- PostgreSQL provides transactions, foreign keys and PostgreSQL constraints for integrity.
- React provides role-aware navigation and a responsive examination interface.
- EF Core maps entities and migrations without handwritten SQL for normal queries.

## Architecture questions

- **Controllers vs services:** controllers authenticate and bind requests; services enforce workflows and database rules.
- **DTOs:** DTOs expose only allowed fields and prevent password hashes, answer keys and marks from leaking.
- **Dependency injection:** scoped DbContexts and services share one request-safe unit of work.
- **Async:** database and HTTP operations use async cancellation-aware operations.

## Authentication

JWTs contain subject, role and security version. Passwords use ASP.NET Core identity hashing. The bearer handler verifies account activity and security version on each request.

## Examination rules

The deadline is the earlier of scheduled end or attempt start plus duration. Answers are validated against attempt, question and option ownership. The assignment row is locked during start/save/submission operations.

## Finalization

The background worker reconciles overdue attempts. Manual and automatic submission use the same finalizer. Result creation and attempt status changes commit in one transaction. A unique attempt-to-result foreign key and result query prevent duplicates.

## Scoring

The server reads published exam marks and option correctness. It never trusts client marks or pass state.

## Monitoring

Browser events are best-effort review signals. The API derives the attempt and student from authentication and database ownership. It stores event metadata, not clipboard content or screenshots.

## Key files

- `backend/Controllers/StudentController.cs`
- `backend/Services/StudentPortal.cs`
- `backend/Services/AttemptFinalizer.cs`
- `backend/Services/ExpiryWorker.cs`
- `backend/Services/ResultService.cs`
- `backend/Services/MonitoringService.cs`
- `backend/Services/DashboardService.cs`
- `frontend/src/pages/student/Workspace.tsx`
- `frontend/src/pages/dashboards/RoleDashboardPage.tsx`
