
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

## Step 5: Configure Database Connection

Initialize local secret storage if required:

```powershell
dotnet user-secrets init --project backend
```

Configure the connection string:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=examsphere;Username=postgres;Password=YOUR_PASSWORD" --project backend
```

Configure JWT settings using the actual
configuration keys defined in the backend.

Use a strong randomly generated signing secret.

Never commit actual credentials.

## Step 6: Apply Migrations

```powershell
dotnet ef database update --project backend
```

Verify migrations:

```powershell
dotnet ef migrations list --project backend
dotnet ef migrations has-pending-model-changes --project backend
```

## Step 7: Initialize Demo Accounts

Use the existing development initialization script:

backend/Initialize-Development.ps1

Review the script's parameters and existing
initialization instructions before execution.

The supported demo identities are:

- administrator@examsphere.test
- examiner@examsphere.test
- student@examsphere.test

Keep generated passwords in local secret storage.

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

## Step 9: Start Frontend

Open another terminal:

```powershell
cd frontend
npm run dev
```

Open:

http://localhost:5173

## Step 10: API Testing

Import the Postman collection and environment
from the postman directory.

Configure the local base URL and demonstration
credentials privately.

Authenticate before accessing protected endpoints.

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
