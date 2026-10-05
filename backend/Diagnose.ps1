$ErrorActionPreference = "Stop"

Write-Host "Diagnosticando CPF no banco de dados..." -ForegroundColor Cyan
$connString = "Host=localhost;Port=5432;Database=otica_dev;Username=postgres;Password=postgres"
$query = "SELECT id, cpf, length(cpf) as len FROM customers WHERE length(cpf) > 14;"

# Usando o Npgsql ou psql se disponível. Como não sabemos, vamos usar dotnet fsi ou psql
try {
    Write-Host "Tentando usar psql..."
    & psql -U postgres -d otica_dev -c $query > cpf_diagnostic.txt
} catch {
    Write-Host "psql falhou, por favor execute o select manualmente: $query"
}

Write-Host "Construindo o projeto de testes para capturar os erros de compilação..." -ForegroundColor Cyan
$buildOutput = dotnet build tests\OticaSaas.Api.Tests\OticaSaas.Api.Tests.csproj /p:GenerateFullPaths=true /v:q 2>&1

$buildOutput | Out-File "test_build_errors.txt"

Write-Host "Tudo pronto! Por favor, envie o conteúdo de 'test_build_errors.txt' e 'cpf_diagnostic.txt' para o assistente." -ForegroundColor Green
