$ErrorActionPreference = "Continue"
Write-Host "Running dotnet build..."
dotnet build backend/tests/OticaSaas.Api.Tests > build-error-log.txt 2>&1
Write-Host "Build finished. Log saved to build-error-log.txt"
