$ErrorActionPreference = 'Stop'
function New-LocalSecret {
    $bytes = New-Object byte[] 48
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $generator.GetBytes($bytes) } finally { $generator.Dispose() }
    [Convert]::ToBase64String($bytes)
}
$project = [xml](Get-Content "$PSScriptRoot/backend.csproj" -Raw)
$path = Join-Path $env:APPDATA ("Microsoft/UserSecrets/" + $project.Project.PropertyGroup.UserSecretsId + "/secrets.json")
$existing = @()
if (Test-Path $path) {
    $existing = (Get-Content $path -Raw | ConvertFrom-Json).PSObject.Properties.Name
}
$settings = @{ JWT_SECRET = New-LocalSecret }
foreach ($role in 'Administrator','Examiner','Student') {
    $settings["Demo:${role}:Email"] = "$($role.ToLowerInvariant())@examsphere.test"
    $settings["Demo:${role}:Password"] = New-LocalSecret
}
foreach ($role in 'Examiner2','Examiner3') {
    $settings["Demo:${role}:Email"] = "$($role.ToLowerInvariant())@examsphere.test"
    $settings["Demo:${role}:Password"] = New-LocalSecret
}
foreach ($number in 2..10) {
    $role = "Student$number"
    $settings["Demo:${role}:Email"] = "$($role.ToLowerInvariant())@examsphere.test"
    $settings["Demo:${role}:Password"] = New-LocalSecret
}
foreach ($name in $existing) { $settings.Remove($name) }
if ($settings.Count) {
    $settings | ConvertTo-Json | dotnet user-secrets set --project $PSScriptRoot | Out-Null
    if ($LASTEXITCODE) { throw 'Could not initialize local secrets.' }
}
Write-Output 'Development settings initialized. Use the local User Secrets editor to access demo credentials.'
