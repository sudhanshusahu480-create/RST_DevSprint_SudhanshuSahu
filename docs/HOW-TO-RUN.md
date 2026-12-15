
# ExamSphere — Installation and Execution

## Requirements

- .NET 10 SDK
- PostgreSQL
- Node.js and npm
- Git
- Entity Framework Core CLI
- Postman

## Step 1: Clone Repository

```bash
git clone https://github.com/sudhanshusahu480-create/RST_DevSprint_SudhanshuSahu.git
cd RST_DevSprint_SudhanshuSahu
```

## Step 2: Install Dependencies

```bash
dotnet restore backend
npm --prefix frontend ci
```

## Step 3: Install EF Core CLI

If not already installed:

```bash
dotnet tool install --global dotnet-ef --version 10.0.0
```

## Step 4: Create PostgreSQL Database

Connect to PostgreSQL using pgAdmin or psql.

Execute:

```sql
CREATE DATABASE examsphere;
```

Skip database creation if the database already exists.

## Step 5: Configure Database and Local Secrets

The backend project already has a User Secrets identifier. Set the
PostgreSQL connection string privately:

```powershell
dotnet user-secrets set "DATABASE_CONNECTION_STRING" "Host=localhost;Port=5432;Database=examsphere;Username=YOUR_LOCAL_ROLE;Password=YOUR_LOCAL_PASSWORD" --project backend
```

The Development initializer creates a random JWT signing key and
generates any missing demo account passwords in User Secrets. It
preserves values already configured. Never commit actual credentials.

`backend/.env.example` and `docs/backend-env-example.env` list the
backend configuration names and safe placeholders. These are examples,
not files automatically loaded by ASP.NET Core. Use .NET User Secrets
or process environment variables.

## Step 6: Apply Migrations

```powershell
dotnet ef database update --project backend
```

Verify migrations:

```powershell
dotnet ef migrations list --project backend
dotnet ef migrations has-pending-model-changes --project backend
```

## Step 7: Initialize Demo Accounts and Data

From the repository root in PowerShell, initialize credentials,
apply migrations, build Release output, and run the explicit
Development-only seed:

```powershell
.\backend\Initialize-Development.ps1
dotnet ef database update --project backend
dotnet build backend --configuration Release
dotnet run --project backend --configuration Release --no-build -- --SeedDemoData=true
```

The last line is the exact repeatable seed command. The seed is
restricted to Development and the local database named `examsphere`.
It is additive and idempotent: it does not reset the database or
overwrite existing demo passwords. Do not use it against production.

The dataset includes 14 demo accounts, four subjects, 40 questions,
six examinations, 15 historical results and 90 labeled synthetic
monitoring events. Examinations are scheduled relative to the first
seed time; re-running the seed does not move existing schedules.

Primary demo identities are:

- administrator@examsphere.test
- examiner@examsphere.test
- student@examsphere.test

To view account values on the local machine, run
`dotnet user-secrets list --project backend` in a private terminal.
Use the corresponding `Demo:*:Email` and `Demo:*:Password` entries.
The output also includes other private settings; never share it.
See [DEMO-GUIDE.md](DEMO-GUIDE.md) for all 14 account emails and
the role-by-role demo workflow.

## Step 8: Start Backend

From the project root:

```powershell
dotnet run --project backend --launch-profile http
```

Backend URL:

http://localhost:5000

Swagger:

http://localhost:5000/swagger

Health endpoint:

http://localhost:5000/api/health

## Step 9: Configure and Start Frontend

Open another terminal:

```powershell
npm.cmd --prefix frontend run dev
```

Open:

http://localhost:5173

The API base URL defaults to `http://localhost:5000`. If a local
override is needed, copy `frontend/.env.example` to the ignored
`frontend/.env` and set `VITE_API_URL`. `docs/frontend-env-example.env`
contains the same safe values.

## Step 10: API Testing

Import the Postman collection and environment
from the postman directory.

Configure the local base URL and demonstration
credentials privately.

Authenticate before accessing protected endpoints.

Protected calls use `Authorization: Bearer <access_token>`. Obtain a
token through `POST /api/auth/login`. Do not save an actual password
or access token in the checked-in Postman environment.
See [API-DOCUMENTATION.md](API-DOCUMENTATION.md) for endpoint
contracts and request/response examples.

Test successful requests, unauthorized requests,
invalid input, examination schedule restrictions
and repeated submission behavior.

## Troubleshooting

### Backend executable locked

Stop the running backend with Ctrl+C before
rebuilding the application.

### Database connection failure

Verify PostgreSQL is running and confirm
the database connection settings.

### Missing database columns

Inspect the actual database migration history.

Apply reviewed pending migrations.

Do not reset the database.

### Frontend cannot access backend

Verify backend health, frontend API configuration
and the allowed CORS origin.

### Demo initializer refuses to run

Confirm the environment is Development, the configured database is
named `examsphere`, local User Secrets contain generated demo settings,
and all four migrations are applied. The initializer intentionally
refuses other environments and database names.

### Session expired

Sign in again.

Existing examination attempts and saved answers
are recovered from server-side persistence.

### Port already in use

Identify the process occupying the port before
stopping it or changing application configuration.

## Build Verification

```powershell
dotnet build backend -c Release
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend run lint
```

Development servers are long-running processes.

They remain active until stopped manually.
