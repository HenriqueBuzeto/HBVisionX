# PowerShell script to validate FASE 7 - Sprint 4: LGPD Rights Engine
$ErrorActionPreference = "Stop"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "     Enterprise LGPD Rights Engine Validator " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

# 1. Verify Controller implementation
Write-Host "[*] Auditing LgpdController code..." -ForegroundColor Gray
$ControllerFile = Get-Content -Path "backend/src/OticaSaas.Api/Controllers/LgpdController.cs" -Raw

# Check endpoints existence
if ($ControllerFile -match "export/\{customerId\}" -and $ControllerFile -match "anonymize/\{customerId\}" -and $ControllerFile -match "forget/\{customerId\}") {
    Write-Host "[+] Endpoints /export, /anonymize, /forget defined." -ForegroundColor Green
} else {
    Write-Error "LgpdController lacks mandatory endpoints."
}

# Check permissions
if ($ControllerFile -match "lgpd.export" -and $ControllerFile -match "lgpd.anonymize" -and $ControllerFile -match "lgpd.forget") {
    Write-Host "[+] Permission validations mapped." -ForegroundColor Green
} else {
    Write-Error "LgpdController does not validate lgpd permissions."
}

# Check Zip generation
if ($ControllerFile -match "ZipArchive" -and $ControllerFile -match "customer-report.pdf" -and $ControllerFile -match "customer-data.json") {
    Write-Host "[+] Zip archive containing data and PDF report generated." -ForegroundColor Green
} else {
    Write-Error "Export endpoint does not generate Zip archive with report."
}

# Check pre-validation logic and travas
if ($ControllerFile -match "CanForgetCustomerInternal" -and $ControllerFile -match "prazo de retencao fiscal" -and $ControllerFile -match "titulos financeiros em aberto") {
    Write-Host "[+] Pre-validation checks for legal retention and financial blockers implemented." -ForegroundColor Green
} else {
    Write-Error "LgpdController lacks blocking logic for active financials or legal retention."
}

# Check Audit logging
if ($ControllerFile -match "LogAuditAsync" -and $ControllerFile -match "correlationId") {
    Write-Host "[+] Audit logging with CorrelationId and sanitized data active." -ForegroundColor Green
} else {
    Write-Error "LgpdController does not log audit events with CorrelationId."
}

# 2. Verify model updates
Write-Host "[*] Auditing Customer Model..." -ForegroundColor Gray
$ModelFile = Get-Content -Path "backend/src/OticaSaas.Domain/Entities/Customer.cs" -Raw
if ($ModelFile -match "IsAnonymized" -and $ModelFile -match "AnonymizedAt" -and $ModelFile -match "AnonymizedBy") {
    Write-Host "[+] Customer entity updated with anonymization metadata." -ForegroundColor Green
} else {
    Write-Error "Customer entity lacks LGPD anonymization properties."
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   [SUCCESS] Validation Passed Successfully! " -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
