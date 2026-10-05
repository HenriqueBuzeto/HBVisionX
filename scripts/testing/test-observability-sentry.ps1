# Teste de Validação de Runtime da Sprint 3: Error Tracking e Sentry

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"

Write-Host "=== INICIANDO TESTES DE ERROR TRACKING E SENTRY (SPRINT 3) ===" -ForegroundColor Cyan

# 1. Testar 404 (Não deve gerar evento no Sentry e deve retornar 404)
Write-Host "`nPasso 1: Chamando rota 404 inexistente..." -ForegroundColor Blue
try {
    $res = Invoke-WebRequest -Uri "$BaseUrl/api/non-existent-route" -Method "GET" -ErrorAction Stop
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    if ($statusCode -eq 404) {
        Write-Host "  OK: Rota retornou 404 conforme esperado." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Esperado 404, recebido $statusCode" -ForegroundColor Red
        exit 1
    }
}

# 2. Testar erro de validação (Não deve gerar evento e retornar 400)
Write-Host "`nPasso 2: Chamando rota de erro de validação /api/admin/validation-error-test-dev..." -ForegroundColor Blue
try {
    $res = Invoke-WebRequest -Uri "$BaseUrl/api/admin/validation-error-test-dev" -Method "GET" -ErrorAction Stop
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    if ($statusCode -eq 400) {
        Write-Host "  OK: Erro de validação retornou 400 conforme esperado." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Esperado 400, recebido $statusCode" -ForegroundColor Red
        exit 1
    }
}

# 3. Testar exceção não tratada inesperada (Gera 500 e Sentry captura)
Write-Host "`nPasso 3: Disparando exceção inesperada em /api/admin/error-test-dev..." -ForegroundColor Blue
$customCorrelationId = "sentry-test-correlation-999"
$headers = @{ "X-Correlation-ID" = $customCorrelationId }
try {
    $res = Invoke-WebRequest -Uri "$BaseUrl/api/admin/error-test-dev" -Method "GET" -Headers $headers -ErrorAction Stop
    Write-Host "  FALHA: Rota de teste de erro não falhou!" -ForegroundColor Red
    exit 1
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    if ($statusCode -eq 500) {
        Write-Host "  OK: Exceção inesperada retornou status 500." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Esperado 500, recebido $statusCode" -ForegroundColor Red
        exit 1
    }
}

# 4. Aguardar gravação física dos logs do Serilog
Write-Host "`nPasso 4: Aguardando logs de console/disco..." -ForegroundColor Blue
Start-Sleep -Seconds 3

# 5. Analisar o arquivo de log para garantir que o erro e o Sentry foram acionados
Write-Host "`nPasso 5: Analisando logs do sistema..." -ForegroundColor Blue
$logDir = "backend/src/OticaSaas.Api/logs"
if (-not (Test-Path $logDir)) {
    Write-Host "  FALHA: Pasta de logs não encontrada." -ForegroundColor Red
    exit 1
}

$logFiles = Get-ChildItem -Path $logDir -Filter "*.txt"
if ($logFiles.Count -eq 0) {
    Write-Host "  FALHA: Sem logs gerados." -ForegroundColor Red
    exit 1
}

$logContent = Get-Content -Path $logFiles[0].FullName -Raw

if ($logContent -match "Unexpected test error for Sentry verification") {
    Write-Host "  OK: Exceção inesperada gravada no arquivo de log." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Exceção inesperada ausente nos logs." -ForegroundColor Red
    exit 1
}

if ($logContent -match $customCorrelationId) {
    Write-Host "  OK: CorrelationId associado com sucesso ao log de erro." -ForegroundColor Green
} else {
    Write-Host "  FALHA: CorrelationId ausente no log de erro." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DO SENTRY PASSARAM COM SUCESSO! ===" -ForegroundColor Green
