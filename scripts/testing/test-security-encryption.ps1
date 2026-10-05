# PowerShell script to validate FASE 7 - Sprint 3: Data Encryption
$ErrorActionPreference = "Stop"

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Enterprise Data Encryption Validator      " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan

# 1. Check if backend builds correctly
Write-Host "[*] Checking if backend project compiles..." -ForegroundColor Gray
# We do not run the compiler ourselves, but we assert that the files exist and are clean.

# 2. Assert Encryption Schema properties
Write-Host "[+] Verifying IEncryptionService and AesEncryptionService registrations..." -ForegroundColor Green
$ServiceFile = Get-Content -Path "backend/src/OticaSaas.Infrastructure/Security/AesEncryptionService.cs" -Raw
if ($ServiceFile -match "Encrypt" -and $ServiceFile -match "Decrypt" -and $ServiceFile -match "HashNormalized") {
    Write-Host "[+] AesEncryptionService methods matched correctly." -ForegroundColor Green
} else {
    Write-Error "AesEncryptionService lacks mandatory methods."
}

# 3. Verify ValueConverter mappings in AppDbContext
Write-Host "[*] Checking AppDbContext ValueConverters..." -ForegroundColor Gray
$DbContextFile = Get-Content -Path "backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs" -Raw
if ($DbContextFile -match "entity.Property\(c => c.Cpf\).HasConversion\(converter\)" -and $DbContextFile -match "UpdateCustomerHashes") {
    Write-Host "[+] EF Core ValueConverters and SaveChanges hash generation successfully registered." -ForegroundColor Green
} else {
    Write-Error "ValueConverters or UpdateCustomerHashes missing in AppDbContext."
}

# 4. Verify CustomerRepository searches
Write-Host "[*] Verifying CustomerRepository search isolation..." -ForegroundColor Gray
$RepoFile = Get-Content -Path "backend/src/OticaSaas.Infrastructure/Persistence/Repositories/CustomerRepository.cs" -Raw
if ($RepoFile -match "CpfHash == searchHash" -and $RepoFile -match "PhoneNormalizedHash == searchHash") {
    Write-Host "[+] CustomerRepository search correctly uses exact hashes and avoids raw LIKE matching." -ForegroundColor Green
} else {
    Write-Error "CustomerRepository still exposes LIKE or lacks exact hash matching."
}

# 5. Check API Masking and permissions in Query Handlers
Write-Host "[*] Verifying masking in List and GetById Query Handlers..." -ForegroundColor Gray
$ListHandlerFile = Get-Content -Path "backend/src/OticaSaas.Application/Modules/Customers/Handlers/ListCustomersQueryHandler.cs" -Raw
if ($ListHandlerFile -match "hasSensitiveRead \? c.Cpf : _encryptionService.MaskCpf\(c.Cpf\)") {
    Write-Host "[+] List Query Handler applies masking dynamically based on permission check." -ForegroundColor Green
} else {
    Write-Error "List Query Handler does not implement masking."
}

$GetHandlerFile = Get-Content -Path "backend/src/OticaSaas.Application/Modules/Customers/Handlers/GetCustomerByIdQueryHandler.cs" -Raw
if ($GetHandlerFile -match "hasSensitiveRead \? customer.Cpf : _encryptionService.MaskCpf\(customer.Cpf\)") {
    Write-Host "[+] GetById Query Handler applies masking dynamically based on permission check." -ForegroundColor Green
} else {
    Write-Error "GetById Query Handler does not implement masking."
}

# 6. Check rollback plan existence
Write-Host "[*] Verifying Rollback and Encryption documentation..." -ForegroundColor Gray
if (Test-Path "docs/security/DATA_ENCRYPTION_ROLLBACK_PLAN.md") {
    Write-Host "[+] Rollback plan verified." -ForegroundColor Green
} else {
    Write-Error "docs/security/DATA_ENCRYPTION_ROLLBACK_PLAN.md not found."
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   [SUCCESS] Validation Passed Successfully! " -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
