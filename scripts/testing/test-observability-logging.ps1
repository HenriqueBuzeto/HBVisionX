# Teste de Validação de Runtime da Sprint 2: Logging Estruturado e Correlação

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"

Write-Host "=== INICIANDO TESTES DE LOGGING E CORRELAÇÃO (SPRINT 2) ===" -ForegroundColor Cyan

# Limpar logs anteriores para teste limpo
if (Test-Path "backend/src/OticaSaas.Api/logs") {
    Remove-Item "backend/src/OticaSaas.Api/logs/*" -Force -ErrorAction SilentlyContinue
}

# 1. Testar que Resposta contém X-Correlation-ID
Write-Host "`nPasso 1: Testando X-Correlation-ID na resposta de /health..." -ForegroundColor Blue
try {
    $res = Invoke-WebRequest -Uri "$BaseUrl/health" -Method "GET" -ErrorAction Stop
    $correlationId = $res.Headers["X-Correlation-ID"]
    
    if ($correlationId) {
        Write-Host "  OK: Header X-Correlation-ID recebido: $correlationId" -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Header X-Correlation-ID ausente na resposta." -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "  FALHA: Erro ao acessar /health. $_" -ForegroundColor Red
    exit 1
}

# 2. Testar que X-Correlation-ID enviado é reutilizado
Write-Host "`nPasso 2: Enviando X-Correlation-ID customizado e testando reuso..." -ForegroundColor Blue
try {
    $customId = "test-correlation-id-12345"
    $headers = @{ "X-Correlation-ID" = $customId }
    $res = Invoke-WebRequest -Uri "$BaseUrl/health" -Method "GET" -Headers $headers -ErrorAction Stop
    $returnedId = $res.Headers["X-Correlation-ID"]
    
    if ($returnedId -eq $customId) {
        Write-Host "  OK: Correlation ID customizado foi reutilizado e retornado: $returnedId" -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Correlation ID não reutilizado. Esperado: $customId, recebido: $returnedId" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "  FALHA: Erro ao enviar correlation ID. $_" -ForegroundColor Red
    exit 1
}

# 3. Testar validação de X-Correlation-ID inválido (excede 100 caracteres)
Write-Host "`nPasso 3: Enviando X-Correlation-ID inválido (muito longo)..." -ForegroundColor Blue
try {
    $invalidId = "a" * 105
    $headers = @{ "X-Correlation-ID" = $invalidId }
    $res = Invoke-WebRequest -Uri "$BaseUrl/health" -Method "GET" -Headers $headers -ErrorAction Stop
    $returnedId = $res.Headers["X-Correlation-ID"]
    
    if ($returnedId -ne $invalidId -and $returnedId) {
        Write-Host "  OK: Correlation ID inválido descartado. Novo ID gerado: $returnedId" -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Correlation ID inválido (muito longo) foi aceito!" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "  FALHA: Erro no teste de ID inválido. $_" -ForegroundColor Red
    exit 1
}

# 4. Trigger Slow Request
Write-Host "`nPasso 4: Disparando requisição lenta (esperado >1500ms)..." -ForegroundColor Blue
try {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $res = Invoke-WebRequest -Uri "$BaseUrl/api/admin/slow-test-dev" -Method "GET" -ErrorAction Stop
    $sw.Stop()
    Write-Host "  Tempo decorrido: $($sw.ElapsedMilliseconds)ms" -ForegroundColor Gray
    Write-Host "  OK: Chamada lenta executada." -ForegroundColor Green
} catch {
    Write-Host "  FALHA: Erro ao disparar slow request. $_" -ForegroundColor Red
    exit 1
}

# 5. Efetuar Login para gerar logs de auditoria e testar autenticação no log
Write-Host "`nPasso 5: Efetuando login de administrador para coletar claims..." -ForegroundColor Blue
try {
    $body = @{ email = $AdminEmail; password = $AdminPassword } | ConvertTo-Json
    $loginRes = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method "POST" -ContentType "application/json" -Body $body
    $Token = $loginRes.data.accessToken
    if (-not $Token) { $Token = $loginRes.token }
    
    # Fazer chamada autenticada
    $headers = @{ "Authorization" = "Bearer $Token"; "X-Tenant-Id" = "22222222-2222-2222-2222-222222222222" }
    $resSystem = Invoke-RestMethod -Uri "$BaseUrl/api/admin/system-health" -Method "GET" -Headers $headers
    Write-Host "  OK: Login e chamada autenticada concluídos." -ForegroundColor Green
} catch {
    Write-Host "  FALHA: Login ou chamada falhou. $_" -ForegroundColor Red
    exit 1
}

# 6. Aguardar os arquivos de log serem gravados em disco
Write-Host "`nPasso 6: Aguardando persistência física dos logs..." -ForegroundColor Blue
Start-Sleep -Seconds 3

# 7. Validar arquivos de log
Write-Host "`nPasso 7: Analisando arquivos de log estruturados..." -ForegroundColor Blue
$logDir = "backend/src/OticaSaas.Api/logs"
if (-not (Test-Path $logDir)) {
    Write-Host "  FALHA: Diretório de logs '$logDir' não foi criado." -ForegroundColor Red
    exit 1
}

$logFiles = Get-ChildItem -Path $logDir -Filter "*.txt"
if ($logFiles.Count -eq 0) {
    Write-Host "  FALHA: Nenhum arquivo de log criado na pasta logs." -ForegroundColor Red
    exit 1
}

$logFile = $logFiles[0].FullName
Write-Host "  Lendo arquivo de log: $($logFiles[0].Name)" -ForegroundColor Gray
$logContent = Get-Content -Path $logFile -Raw

# Validar seguranca: NUNCA deve conter tokens JWT ou senhas
if ($logContent -match "eyJ" -or $logContent -match "Authorization" -or $logContent -match "hique03") {
    Write-Host "  FALHA DE SEGURANÇA CRÍTICA: Encontrado token JWT, senha ou cabeçalho de autenticação nos logs!" -ForegroundColor Red
    exit 1
} else {
    Write-Host "  OK: Sem vazamento de credenciais ou tokens nos logs." -ForegroundColor Green
}

# Validar se gravou o CorrelationId
if ($logContent -match "CorrelationId") {
    Write-Host "  OK: Propriedade 'CorrelationId' encontrada nos logs." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Propriedade 'CorrelationId' ausente nos logs." -ForegroundColor Red
    exit 1
}

# Validar se gravou slow request
if ($logContent -match "Slow request detected") {
    Write-Host "  OK: Alerta de 'Slow request detected' encontrado nos logs." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Alerta de 'Slow request detected' ausente nos logs." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DE LOGGING E CORRELAÇÃO PASSARAM COM SUCESSO! ===" -ForegroundColor Green
