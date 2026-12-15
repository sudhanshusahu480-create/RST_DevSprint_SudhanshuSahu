Write-Output "`n===== EXAMSPHERE CHECKPOINT ====="
Get-Date

Write-Output "`n===== PROJECT PROGRESS ====="
Get-Content docs/PROGRESS.md

Write-Output "`n===== GIT STATUS ====="
git status --short --branch

Write-Output "`n===== COMMIT HISTORY ====="
git --no-pager log -8 --oneline

Write-Output "`n===== TRACKED FILES ====="
git ls-files

Write-Output "`n===== BACKEND PACKAGES ====="
dotnet list backend package

Write-Output "`n===== FRONTEND PACKAGES ====="
Get-Content frontend/package.json

Write-Output "`n===== ARCHITECTURE ====="
Get-Content docs/ARCHITECTURE.md

Write-Output "`n===== DEBUG LOG ====="
Get-Content docs/DEBUG_LOG.md

Write-Output "`n===== BACKEND HEALTH ====="
try {
    Invoke-RestMethod http://localhost:5000/api/health |
        ConvertTo-Json
} catch {
    Write-Output "Backend unavailable"
}

Write-Output "`n===== END OF CHECKPOINT ====="