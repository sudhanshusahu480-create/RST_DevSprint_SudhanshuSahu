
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

## Project Structure

```text
backend/
  Controllers/   HTTP routes and authorization attributes
  Data/          EF Core context and development seeders
  DTOs/          Validated request and response contracts
  Migrations/    Versioned PostgreSQL schema changes
  Middleware/    Request-wide error and correlation handling
  Models/        Persistent entities and domain enums
  Security/      JWT and token configuration
  Services/      Authentication, authorization and business rules

frontend/
  public/        Static assets
  src/
    components/  Shared layout and UI controls
    contexts/    Authentication state
    pages/       Role, catalog, exam, result and monitoring pages
    services/    Typed HTTP API client
    types/       Frontend API contracts
```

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

## Design Patterns and Decisions

- Controllers stay thin: they bind HTTP input, apply route-level
  authorization and delegate business work to scoped services.
- Request and response DTOs keep internal EF entities out of the
  public API and prevent student endpoints from exposing answer keys.
- EF Core with PostgreSQL provides relational constraints and
  parameterized, asynchronous database access.
- The finalizer is shared by manual submission and the expiry worker,
  so scoring and result creation follow the same transactional path.
- JWT bearer authentication is short-lived and checks role, issuer,
  audience, signature, expiry and the account security version.
- React Router separates role-protected pages while the typed API
  client centralizes bearer headers and error handling.
- Lightweight CSS and SVG-based presentation avoid adding a chart
  dependency for the dashboard summaries.

## Technical Justifications

ASP.NET Core and EF Core provide typed HTTP contracts, dependency
injection, asynchronous database operations and versioned migrations.
PostgreSQL constraints protect relationships even when requests race.
React and TypeScript support a responsive, shared portal without
duplicating the API model. Browser monitoring records only a limited
set of events and remains a review signal rather than a verdict.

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
