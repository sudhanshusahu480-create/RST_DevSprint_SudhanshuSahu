param([switch]$Browser, [ValidateSet('Debug','Release')][string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot/.."
$project = [xml](Get-Content backend/backend.csproj -Raw)
$path = Join-Path $env:APPDATA ('Microsoft/UserSecrets/' + $project.Project.PropertyGroup.UserSecretsId + '/secrets.json')
$connection = [System.Data.Common.DbConnectionStringBuilder]::new()
[System.Data.Common.DbConnectionStringBuilder].GetProperty('ConnectionString').SetValue($connection, (Get-Content $path -Raw | ConvertFrom-Json).'ConnectionStrings:DefaultConnection')
if ($connection['Host'] -notin @('localhost','127.0.0.1','::1')) { throw 'Local PostgreSQL required.' }
$connection['Database'] = if ($Browser) { 'examsphere_browser_test' } else { 'examsphere_phase4_test' }
$env:DATABASE_CONNECTION_STRING = $connection.ToString()
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:SeedDemo = 'false'
$env:JWT_SECRET = [Convert]::ToBase64String([Guid]::NewGuid().ToByteArray() + [Guid]::NewGuid().ToByteArray())
dotnet ef database update --no-build --project backend --configuration $Configuration
if ($LASTEXITCODE) { throw 'Test database migration failed.' }
if (!$Browser) {
    dotnet test --no-build --configuration $Configuration
    exit $LASTEXITCODE
}
foreach ($role in 'Administrator','Student','Examiner') {
    [Environment]::SetEnvironmentVariable("Demo__${role}__Email", "$role-$([Guid]::NewGuid())@example.test", 'Process')
    [Environment]::SetEnvironmentVariable("Demo__${role}__Password", [Guid]::NewGuid().ToString(), 'Process')
}
dotnet run --no-build --no-launch-profile --project backend --configuration $Configuration -- --SeedDemo=true
if ($LASTEXITCODE) { throw 'Test account setup failed.' }
Set-Location frontend
$env:EXAMSPHERE_BROWSER_TEST = 'isolated'
$env:EXAMSPHERE_TEST_CONFIGURATION = $Configuration
& ./node_modules/.bin/playwright.cmd test
exit $LASTEXITCODE
