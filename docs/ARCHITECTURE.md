# Architecture

## Request flow

React uses HTTP to call ASP.NET Core controllers. The health controller checks PostgreSQL through the scoped EF Core `AppDbContext` and Npgsql. Later exam workflows will put business rules in services called by controllers. Development Swagger, centralized exception handling, and the CORS policy for `http://localhost:5173` are available.

## Database foundation

- `backend/Models` contains the eleven entities and enums. `backend/Data` contains the DbContext and model configuration. `backend/Migrations` records schema changes and includes the PostgreSQL publication guards.
- Configuration prefers a nonblank `DATABASE_CONNECTION_STRING` environment variable. Otherwise it reads `ConnectionStrings:DefaultConnection`, which can come from .NET User Secrets in Development or from `ConnectionStrings__DefaultConnection`. The backend reads process environment variables. The example files serve as configuration references.
- Apply migrations explicitly from the repository root with `dotnet ef database update --project backend -- --environment Development`. Confirm that the configured connection points to the intended local database first.
- Composite foreign keys prevent an answer from pointing to the wrong exam, question, or option. Restricted foreign keys keep deletes from silently removing related history.
- Save the draft exam, question links, and question options before setting the exam to Published. These steps can run in one transaction. The PostgreSQL triggers coordinate publication and concurrent edits by writing the same parent rows. Failed publication rolls back question freezes. Reload any tracked bank questions before reading their updated `IsFrozen` values.
- The future question service should lock the question parent before editing options, write the options in one transaction, and verify the four-option rule before committing. When changing the correct option, clear the previous correct flag before setting the new one to satisfy the immediate unique index.

## Health and local development

Run `dotnet run --project backend --urls http://localhost:5000` to match `frontend/.env.example`. The launch profile defaults to port 5117 without an explicit URL. Vite uses port 5173. PostgreSQL defaults to port 5432.

`GET /api/health` checks PostgreSQL connectivity with a three-second cancellation budget. It returns HTTP 200 with `database: connected` or HTTP 503 with `database: unavailable`. Both responses retain `status`, `application`, and a UTC `timestamp`. The response omits database exception and connection details. Verify migrations separately through EF Core.

Run the database integrity checks with `psql -X -v ON_ERROR_STOP=1 -h localhost -d examsphere -U <local-user> -f backend/Tests/DatabaseIntegrity.sql`. Substitute the local role and use PostgreSQL's password prompt or password file. The fixture transaction rolls back and uses explicit IDs to leave identity sequences alone. See [the database diagram and field reference](ER-DIAGRAM.md).
