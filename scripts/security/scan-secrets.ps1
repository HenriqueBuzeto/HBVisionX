# PowerShell Script to Scan for Secrets / Hardcoded Credentials
# This script scans the codebase and exits with code 1 if any potential secret is found.

$ErrorActionPreference = "Stop"

# Define search patterns (using single quotes to prevent PowerShell parsing/escaping issues)
$Patterns = @(
    'sk-[a-zA-Z0-9]{20,}',
    '(?i)Bearer\s+[a-zA-Z0-9_\-\.]{15,}',
    # Matches standard connection strings (containing Host/Server and Database)
    '(?i)(Host|Server)\s*=\s*[^;]+;\s*(Database|Db)\s*=\s*[^;]+;',
    # Matches quoted assignments of credentials (requires quotes around the value to avoid matching variable names or method calls)
    '(?i)\b(ClientSecret|ClientId|AccessKey|SecretKey|ApiKey|JWT_SECRET|OPENAI_API_KEY|ASAAS_API_KEY|FOCUSNFE_API_KEY|SMTP_PASSWORD)\s*[:=]\s*[''"][^''"\s\$]{8,}[''"]',
    '(?i)\b(Password|Pwd)\s*[:=]\s*[''"][^''"\s\$]{4,}[''"]',
    # Private Key blocks
    '-----BEGIN (RSA\s+)?PRIVATE KEY-----'
)

# Root directory to scan (parent of scripts/)
$RootDir = Resolve-Path "$PSScriptRoot/../.."

# Folders to exclude
$ExcludeFolders = @(
    "node_modules",
    ".next",
    ".git",
    "bin",
    "obj",
    "dist",
    "out",
    ".vs",
    ".gemini",
    ".dev-agents",
    "ai-service"
)

# Files to exclude (like scan-secrets.ps1, .env.example, etc.)
$ExcludeFiles = @(
    "scan-secrets.ps1",
    ".env.example",
    "DATA_CLASSIFICATION_MATRIX.md",
    "LGPD_DATA_INVENTORY.md",
    "SECRET_MANAGEMENT_REPORT.md",
    "implementation_plan.md"
)

# Ignore patterns in content (e.g. placeholder texts, example keys, dev/test credentials)
$AllowedValues = @(
    "PLEASE_CHANGE_ME_DEV_SIGNING_KEY_32CHARS_MIN",
    "otica_dev",
    "localhost",
    "postgres",
    "otica",
    "sk-placeholder",
    "Bearer placeholder",
    "hique03@",          # Development seed password
    "Admin@123456",      # Integration test default password
    "internal-api-key"   # AI Client placeholder key
)

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "   Enterprise Secrets & Credentials Scanner  " -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "Scanning root directory: $RootDir" -ForegroundColor Gray

# Get all files recursively
$AllFiles = Get-ChildItem -Path $RootDir -Recurse -File

$FoundSecretsCount = 0

foreach ($File in $AllFiles) {
    # Check if file is in an excluded folder
    $IsExcludedFolder = $false
    foreach ($Folder in $ExcludeFolders) {
        if ($File.FullName -like "*\$Folder\*") {
            $IsExcludedFolder = $true
            break
        }
    }
    if ($IsExcludedFolder) { continue }

    # Check if file itself is excluded
    if ($ExcludeFiles -contains $File.Name) { continue }

    # Skip binary files/known extensions that shouldn't be read as text
    if ($File.Extension -in @(".png", ".jpg", ".jpeg", ".gif", ".ico", ".pdf", ".zip", ".dll", ".exe", ".pdb", ".docx", ".xlsx")) {
        continue
    }

    try {
        $Lines = Get-Content -Path $File.FullName -ErrorAction Stop
    } catch {
        continue
    }

    for ($i = 0; $i -lt $Lines.Count; $i++) {
        $Line = $Lines[$i]
        $LineNum = $i + 1

        # Skip comments or template code lines if needed, but let's be strict.
        foreach ($Pattern in $Patterns) {
            if ($Line -match $Pattern) {
                # Check if it contains an allowed/placeholder value
                $IsAllowed = $false
                foreach ($Allowed in $AllowedValues) {
                    if ($Line -contains $Allowed -or $Line.Contains($Allowed)) {
                        $IsAllowed = $true
                        break
                    }
                }

                if (-not $IsAllowed) {
                    # Print warning
                    Write-Host "[!] POTENTIAL SECRET FOUND in $($File.FullName.Substring($RootDir.Path.Length + 1)):$LineNum" -ForegroundColor Red
                    Write-Host "    Line: $($Line.Trim())" -ForegroundColor DarkRed
                    Write-Host "    Pattern Matched: $Pattern" -ForegroundColor Yellow
                    Write-Host "---------------------------------------------" -ForegroundColor Gray
                    $FoundSecretsCount++
                }
            }
        }
    }
}

if ($FoundSecretsCount -gt 0) {
    Write-Host "[-] Scan finished. FOUND $FoundSecretsCount potential secret(s)!" -ForegroundColor Red
    Write-Host "[-] Exiting with code 1 to abort build/deployment." -ForegroundColor Red
    exit 1
} else {
    Write-Host "[+] Scan finished. No secrets found. Codebase is clean!" -ForegroundColor Green
    exit 0
}
