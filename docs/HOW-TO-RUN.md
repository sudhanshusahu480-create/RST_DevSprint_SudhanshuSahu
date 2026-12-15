# Running ExamSphere on Windows

Use .NET SDK 10, dotnet-ef 10, local PostgreSQL 18, Node 22 and npm. Run commands in PowerShell at the repository root. Start with the existing local examsphere database and a Development connection in the backend's .NET User Secrets under `ConnectionStrings:DefaultConnection`. If setting up another machine, create the empty database and use Visual Studio's Manage User Secrets to enter that value. The examples in backend and docs show the Npgsql format.

## Initialize development

```powershell
dotnet restore
dotnet build --no-restore
powershell.exe -NoProfile -File backend/Initialize-Development.ps1
dotnet ef database update --project backend -- --environment Development
dotnet run --no-build --project backend -- --SeedDemo=true
npm.cmd ci --prefix frontend
```

The initializer fills missing flat User Secrets entries for JWT_SECRET and each demo email and password using fresh random values. The script assumes the standard Windows .NET User Secrets location. Use the local secrets editor to retrieve credentials privately. In Visual Studio right-click the backend project and select Manage User Secrets. In another editor open `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` using the ID in backend.csproj. Avoid printing this file in the terminal.

Default addresses are administrator@examsphere.test, examiner@examsphere.test and student@examsphere.test. The key pattern is `Demo:Administrator:Password` or `Demo:Administrator:Email`, replacing Administrator with the exact role. Environment overrides use double underscores. Choose credentials before the first seed. Seeding is explicit, Development-only and transactional. It exits after inserting missing accounts. Repeated runs preserve existing passwords and activation states. Changing a configured password after seeding does not rotate a stored hash.

## Run

In separate terminals at the root run the following commands.

```powershell
dotnet run --project backend --launch-profile http
npm.cmd --prefix frontend run dev
```

Open http://localhost:5173 and http://localhost:5000/swagger. Verify http://localhost:5000/api/health reports connected. Restart the backend after changing settings. Development reads process environment variables and User Secrets. Set VITE_API_URL in frontend/.env before starting Vite. REACT_APP_API_URL is a compatibility fallback. Only public values belong in frontend variables.

## Verify

Use disposable local databases named `examsphere_phase4_test` for backend tests and `examsphere_browser_test` for Chrome tests. The runner derives the connection from the backend's local secret and overrides the database name. Create these databases first with your PostgreSQL management tool if the migration role lacks database creation rights. The backend suite clears its test users before lifecycle tests. The browser suite uses installed Chrome and starts isolated servers on ports 5001 and 5174.

```powershell
dotnet build
powershell.exe -NoProfile -File tests/Run-Phase4.ps1
powershell.exe -NoProfile -File tests/Run-Phase4.ps1 -Browser
psql -X -h localhost -U <local-role> -d examsphere_phase4_test -v ON_ERROR_STOP=1 -f backend/Tests/DatabaseIntegrity.sql
dotnet list package --vulnerable --include-transitive
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend audit
```

Substitute the PostgreSQL role in the psql command. Use the psql prompt for credentials. The PowerShell runner invokes dotnet test with the isolated connection in the child environment. Browser tests create disposable accounts and leave them in the test database.

For a manual check, sign in with each role. Confirm the administrator reaches Users and the other roles reach My profile. Try opening /admin/users as a student. Check sign-out, refresh, keyboard focus, narrow viewport navigation and password visibility. On a test instance, create a student, filter by email, edit the name, deactivate and reactivate the account. Try changing the only administrator's role and confirm the conflict message. See [the API guide](API-DOCUMENTATION.md) for Postman instructions.

## Manual student and monitoring check

1. Start the backend and frontend. Sign in as a student. Confirm `/student/dashboard` opens and shows real zero or assigned-examination data.
2. Open My Examinations and start an assigned active published examination. Confirm the workspace retains the original deadline after refresh or re-login.
3. Select answers, clear an answer and submit. Confirm saved answers, submission acknowledgement and hidden unpublished result behavior.
4. In an active workspace, allow a tab switch, window blur, fullscreen exit, copy, paste or context-menu event. Confirm a non-blocking warning appears and submission remains available.
5. Sign in as the owner examiner or administrator and open Monitoring. Select an examination and review actual event counts and timestamps. Treat every event as requiring human review.
