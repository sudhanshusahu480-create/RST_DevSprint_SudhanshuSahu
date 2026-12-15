
# ExamSphere — System Architecture

## Architecture Overview

ExamSphere uses a layered client-server architecture
with a React frontend, ASP.NET Core Web API,
Entity Framework Core and PostgreSQL.

## System Diagram

```mermaid
flowchart TD
    A[Administrator] --> UI
    E[Examiner] --> UI
    S[Student] --> UI

    UI[React TypeScript Frontend]
    UI -->|HTTP REST and JWT| API

    API[ASP.NET Core Controllers]
    API --> AUTH[Authentication and Authorization]
    API --> SERVICES[Application Services]

    SERVICES --> EF[Entity Framework Core]
    EF --> DB[(PostgreSQL)]

    WORKER[Expiry Background Worker]
    WORKER --> FINAL[Attempt Finalization Service]
    FINAL --> EF

    SERVICES --> FINAL
```

## Architecture Layers

### Presentation Layer

React and TypeScript provide role-based dashboards,
forms, examination interfaces, result pages and
monitoring views.

### Controller Layer

ASP.NET Core controllers expose REST endpoints,
receive validated requests and delegate business
operations to application services.

### Service Layer

Application services enforce examination rules,
authorization, scheduling, answer persistence,
scoring and result publication.

### Data Access Layer

Entity Framework Core manages relational data,
database queries, transactions and migrations.

### Database Layer

PostgreSQL stores users, subjects, questions,
examinations, assignments, attempts, answers,
results and monitoring activity.

## Design Principles

- Separation of concerns.
- Dependency injection.
- Explicit request and response DTOs.
- Service-based business logic.
- Asynchronous database operations.
- Centralized exception handling.
- Server-side validation.
- Resource-level authorization.
- Transactional examination finalization.

## Authentication Flow

```mermaid
sequenceDiagram
    participant U as User
    participant F as React
    participant A as ASP.NET API
    participant D as PostgreSQL

    U->>F: Enter email and password
    F->>A: POST /api/auth/login
    A->>D: Retrieve account
    D-->>A: Account and password hash
    A->>A: Validate password and account status
    A-->>F: JWT authentication response
    F->>A: Protected request with JWT
    A->>A: Validate token and permissions
    A-->>F: Authorized response
```

## Examination Lifecycle

```mermaid
flowchart TD
    A[Create Draft] --> B[Select Questions]
    B --> C[Assign Students]
    C --> D[Publish Examination]
    D --> E[Scheduled Availability]
    E --> F[Student Starts Attempt]
    F --> G[Save Answers]
    G --> H{Submission or Deadline}
    H --> I[Transactional Finalization]
    I --> J[Automatic Scoring]
    J --> K[Result Review]
    K --> L[Result Publication]
    L --> M[Student Views Result]
```

## Deadline Enforcement

The server determines examination eligibility
and attempt deadlines using UTC timestamps.

The browser countdown is a display mechanism,
not the authority for examination expiry.

An expired attempt cannot accept new answers.

The background worker processes expired attempts
using shared finalization logic.

## Monitoring Architecture

Browser event listeners detect selected activity
during active examination attempts.

Validated activity events are sent to the API,
associated with the authenticated attempt and
stored in PostgreSQL.

Authorized administrators and examiners can
review recorded activity.

These events are review signals and are not
definitive evidence of cheating.

## Technology Decisions

ASP.NET Core provides typed APIs, dependency
injection and authentication infrastructure.

React supports reusable interactive components
and responsive role-based interfaces.

PostgreSQL provides relational integrity,
transactions and database constraints.

Entity Framework Core provides structured
database access and versioned schema migrations.

JWT provides authenticated access to protected
REST endpoints.

## Scalability Considerations

Future deployments may introduce distributed
background processing, centralized monitoring,
database performance optimization and secure
persistent session management.
