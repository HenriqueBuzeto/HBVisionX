# SCRIPT DE VALIDACAO OPERACIONAL SPRINT 3.1
# Este script autentica como o administrador master e dispara o validation controller local.

$email = "master@oticasaas.com"
$password = "admin123"

Write-Host "1. Efetuando login administrativo para obter token JWT..." -ForegroundColor Cyan
$loginBody = @{
    email = $email
    password = $password
} | ConvertTo-Json

try {
    $loginRes = Invoke-RestMethod -Uri "http://localhost:7000/admin-saas/auth/login" -Method Post -Body $loginBody -ContentType "application/json"
    $token = $loginRes.data.accessToken
    Write-Host "[OK] Autenticado com sucesso! Token JWT obtido." -ForegroundColor Green
} catch {
    Write-Host "[ERRO] Falha ao autenticar. Verifique se o servidor backend esta rodando em http://localhost:7000." -ForegroundColor Red
    Write-Host "Lembre-se de rodar: dotnet run --project backend/src/OticaSaas.Api/OticaSaas.Api.csproj" -ForegroundColor Yellow
    exit 1
}

Write-Host "2. Disparando validacao financeira..." -ForegroundColor Cyan
$validationBody = @{
    confirm = $true
} | ConvertTo-Json

$headers = @{
    Authorization = "Bearer $token"
}

try {
    $valRes = Invoke-RestMethod -Uri "http://localhost:7000/admin-saas/billing/validation/run" -Method Post -Body $validationBody -ContentType "application/json" -Headers $headers
    Write-Host "[OK] Validacao finalizada com exito!" -ForegroundColor Green
    Write-Host "--------------------------------------------------" -ForegroundColor Gray
    Write-Host "Score Operacional: $($valRes.score)/100" -ForegroundColor Green
    Write-Host "Cenarios executados: $($valRes.scenariosRun)" -ForegroundColor Gray
    Write-Host "Cenarios com sucesso: $($valRes.scenariosPassed)" -ForegroundColor Gray
    Write-Host "--------------------------------------------------" -ForegroundColor Gray
    Write-Host "Relatorio gerado em SPRINT_3_1_FINANCIAL_OPERATIONAL_VALIDATION_REPORT.md" -ForegroundColor Cyan
} catch {
    Write-Host "[ERRO] Erro ao executar validacao no Controller:" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response Body: $responseBody" -ForegroundColor Yellow
    } else {
        Write-Error $_
    }
}
