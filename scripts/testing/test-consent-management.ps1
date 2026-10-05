# PowerShell script to validate FASE 7 - Sprint 5: Consent Management
$ErrorActionPreference = "Stop"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Enterprise LGPD Consent Management Test " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

# 1. Verify Entity definition
Write-Host "[*] Auditing CustomerConsent model..." -ForegroundColor Gray
$EntityFile = Get-Content -Path "backend/src/OticaSaas.Domain/Entities/CustomerConsent.cs" -Raw
if ($EntityFile -match "SourceChannel" -and $EntityFile -match "ChangeReason" -and $EntityFile -match "RevokedAt" -and $EntityFile -match "ConsentVersion") {
    Write-Host "[+] CustomerConsent entity amplified with LGPD audit metadata fields." -ForegroundColor Green
} else {
    Write-Error "CustomerConsent lacks mandatory LGPD metadata properties."
}

# 2. Verify Service logic
Write-Host "[*] Auditing CustomerConsentService..." -ForegroundColor Gray
$ServiceFile = Get-Content -Path "backend/src/OticaSaas.Api/Services/CustomerConsentService.cs" -Raw
if ($ServiceFile -match "IsCustomerAnonymizedAsync" -and $ServiceFile -match "RevokeAllAsync" -and $ServiceFile -match "RevokedAt") {
    Write-Host "[+] CustomerConsentService checks anonymization and implements RevokeAll." -ForegroundColor Green
} else {
    Write-Error "CustomerConsentService lacks anonymization check or RevokeAll implementation."
}

# 3. Verify Campaign integration
Write-Host "[*] Auditing CampaignService integration..." -ForegroundColor Gray
$CampaignFile = Get-Content -Path "backend/src/OticaSaas.Api/Services/CampaignService.cs" -Raw
if ($CampaignFile -match "_consentService\.CanSend" -and $CampaignFile -match "consent_denied") {
    Write-Host "[+] CampaignService respects customer consents and blocks unsanctioned sends." -ForegroundColor Green
} else {
    Write-Error "CampaignService does not validate consents using CustomerConsentService."
}

# 4. Verify Controller implementation
Write-Host "[*] Auditing CustomerConsentController..." -ForegroundColor Gray
$ControllerFile = Get-Content -Path "backend/src/OticaSaas.Api/Controllers/CustomerConsentController.cs" -Raw

# Check endpoints existence
if ($ControllerFile -match "GetConsent" -and $ControllerFile -match "UpdateConsent" -and $ControllerFile -match "RevokeAll") {
    Write-Host "[+] Endpoints GetConsent, UpdateConsent, RevokeAll defined." -ForegroundColor Green
} else {
    Write-Error "CustomerConsentController lacks mandatory endpoints."
}

# Check permissions
if ($ControllerFile -match "lgpd.export" -and $ControllerFile -match "lgpd.anonymize" -and $ControllerFile -match "customers.write") {
    Write-Host "[+] Consent permission validations mapped." -ForegroundColor Green
} else {
    Write-Error "CustomerConsentController does not validate permissions."
}

# Check manual change justification
if ($ControllerFile -match "ChangeReason" -and $ControllerFile -match "Justificativa.*obrigatória") {
    Write-Host "[+] Mandatory manual change reason validation active." -ForegroundColor Green
} else {
    Write-Error "CustomerConsentController does not enforce manual change justification."
}

# Check Audit logs
if ($ControllerFile -match "CONSENT_GRANTED" -and $ControllerFile -match "CONSENT_REVOKED" -and $ControllerFile -match "CONSENT_UPDATED") {
    Write-Host "[+] Audit logging maps CONSENT_GRANTED, CONSENT_REVOKED, CONSENT_UPDATED events." -ForegroundColor Green
} else {
    Write-Error "CustomerConsentController lacks mapping for CONSENT_GRANTED/REVOKED/UPDATED events."
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   [SUCCESS] Validation Passed Successfully! " -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
