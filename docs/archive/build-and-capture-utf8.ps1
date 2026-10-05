$ErrorActionPreference = "Continue"
Write-Host "Iniciando build para capturar o erro..."
$output = dotnet build backend/tests/OticaSaas.Api.Tests
$output | Out-File -FilePath "build-error-log.utf8.txt" -Encoding utf8
Write-Host "Build finalizado. Log salvo em build-error-log.utf8.txt"
