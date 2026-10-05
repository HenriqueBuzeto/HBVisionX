# Teste de Validação de Runtime da Sprint 1: Observabilidade Inicial

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"

Write-Host "=== INICIANDO TESTES DE OBSERVABILIDADE (SPRINT 1) ===" -ForegroundColor Cyan

# 1. Testar /health (Público)
Write-Host "`nPasso 1: Testando endpoint público /health..." -ForegroundColor Blue
try {
    $res = Invoke-RestMethod -Uri "$BaseUrl/health" -Method "GET"
    Write-Host "  Response: $($res | ConvertTo-Json -Compress)" -ForegroundColor Gray
    
    if ($res.status -eq "Healthy") {
        Write-Host "  OK: /health respondeu Healthy." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Status retornado não é Healthy." -ForegroundColor Red
        exit 1
    }

    # Verificar que não expõe detalhes sensíveis
    if ($null -ne $res.database -or $null -ne $res.system -or $null -ne $res.version) {
        Write-Host "  FALHA: Endpoint expôs dados internos sensíveis!" -ForegroundColor Red
        exit 1
    } else {
        Write-Host "  OK: Sem vazamento de dados sensíveis no /health." -ForegroundColor Green
    }
} catch {
    Write-Host "  FALHA: Erro ao conectar ao /health. $_" -ForegroundColor Red
    exit 1
}

# 2. Testar /health/database (Público no local/dev, mas estruturado)
Write-Host "`nPasso 2: Testando /health/database..." -ForegroundColor Blue
try {
    $res = Invoke-RestMethod -Uri "$BaseUrl/health/database" -Method "GET"
    Write-Host "  Response: $($res | ConvertTo-Json -Compress)" -ForegroundColor Gray
    if ($res.status -eq "Healthy" -or $res.status -eq "Degraded") {
        Write-Host "  OK: /health/database respondeu status válido." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Status inválido." -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "  FALHA: Erro ao acessar /health/database. $_" -ForegroundColor Red
    exit 1
}

# 3. Testar /api/admin/system-health sem token (Bloqueado)
Write-Host "`nPasso 3: Testando /api/admin/system-health sem autenticacao (esperado 401)..." -ForegroundColor Blue
try {
    $res = Invoke-WebRequest -Uri "$BaseUrl/api/admin/system-health" -Method "GET" -ErrorAction Stop
    Write-Host "  FALHA: Acesso não bloqueado. Status: $($res.StatusCode)" -ForegroundColor Red
    exit 1
} catch {
    if ($_.Exception.Response.StatusCode.value__ -eq 401) {
        Write-Host "  OK: Acesso bloqueado corretamente com status 401." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Esperado 401, recebido $($_.Exception.Response.StatusCode.value__)" -ForegroundColor Red
        exit 1
    }
}

# 4. Login do Admin
Write-Host "`nPasso 4: Efetuando login para obter token..." -ForegroundColor Blue
try {
    $body = @{ email = $AdminEmail; password = $AdminPassword } | ConvertTo-Json
    $res = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method "POST" -ContentType "application/json" -Body $body
    $Token = $res.data.accessToken
    if (-not $Token) {
        $Token = $res.token
    }
    
    if (-not $Token) {
        Write-Host "  FALHA: Não foi possível obter o token." -ForegroundColor Red
        exit 1
    }
    Write-Host "  OK: Token obtido com sucesso." -ForegroundColor Green
} catch {
    Write-Host "  FALHA: Erro no login. $_" -ForegroundColor Red
    exit 1
}

# 5. Testar /api/admin/system-health com token (Autorizado)
Write-Host "`nPasso 5: Testando /api/admin/system-health com token Admin..." -ForegroundColor Blue
try {
    $headers = @{ "Authorization" = "Bearer $Token" }
    $res = Invoke-RestMethod -Uri "$BaseUrl/api/admin/system-health" -Method "GET" -Headers $headers
    Write-Host "  Response: $($res | ConvertTo-Json -Depth 5)" -ForegroundColor Gray

    # Validar campos requeridos do payload
    if ($null -eq $res.api) { Write-Host "  FALHA: Objeto 'api' ausente." -ForegroundColor Red; exit 1 }
    if ($null -eq $res.database) { Write-Host "  FALHA: Objeto 'database' ausente." -ForegroundColor Red; exit 1 }
    if ($null -eq $res.system) { Write-Host "  FALHA: Objeto 'system' ausente." -ForegroundColor Red; exit 1 }
    if ($null -eq $res.integrations) { Write-Host "  FALHA: Objeto 'integrations' ausente." -ForegroundColor Red; exit 1 }

    # Verificar ausência de secrets
    $jsonString = $res | ConvertTo-Json -Depth 5
    if ($jsonString -match "password" -or $jsonString -match "key" -or $jsonString -match "secret" -or $jsonString -match "connection") {
        Write-Host "  FALHA: Encontrado potencial secret no payload!" -ForegroundColor Red
        exit 1
    }

    Write-Host "  OK: Payload estruturado validado com sucesso e sem secrets." -ForegroundColor Green
} catch {
    Write-Host "  FALHA: Erro ao acessar o endpoint com token. $_" -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DE OBSERVABILIDADE PASSARAM COM SUCESSO! ===" -ForegroundColor Green
