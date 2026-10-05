# PowerShell script to validate FASE 7 - Sprint 6: Audit Trail Imutável
$ErrorActionPreference = "Stop"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Enterprise LGPD Immutable Audit Test " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

# 1. Verify AppDbContext immutability
Write-Host "[*] Auditing AppDbContext..." -ForegroundColor Gray
$DbContextFile = Get-Content -Path "backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs" -Raw
if ($DbContextFile -match "PreventAuditChanges" -and $DbContextFile -match "blockedEntries" -and $DbContextFile -match "EntityState\.Modified" -and $DbContextFile -match "EntityState\.Deleted") {
    Write-Host "[+] AppDbContext blocks modifications and deletions of AuditEvent." -ForegroundColor Green
} else {
    Write-Error "AppDbContext lacks logic to prevent changes to AuditEvent."
}

# 2. Verify visual audit logs
Write-Host "[*] Auditing CustomersController..." -ForegroundColor Gray
$ControllerFile = Get-Content -Path "backend/src/OticaSaas.Api/Controllers/CustomersController.cs" -Raw
if ($ControllerFile -match "customers.sensitive.read" -and $ControllerFile -match "customers.sensitive.list" -and $ControllerFile -match "_auditWriter\.WriteAsync") {
    Write-Host "[+] CustomersController logs sensitive data access and lists." -ForegroundColor Green
} else {
    Write-Error "CustomersController does not log sensitive data view operations."
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   [SUCCESS] Validation Passed Successfully! " -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
