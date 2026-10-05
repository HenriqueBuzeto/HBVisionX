param(
    [switch]$dryRun
)

$apply = if ($dryRun) { "false" } else { "true" }
$cmd = "dotnet run --project src/OticaSaas.Api/OticaSaas.Api.csproj --migrate-stock-gate $apply"
Write-Host "Executando MigrationGate (Apply: $apply)..." -ForegroundColor Cyan
Invoke-Expression $cmd
