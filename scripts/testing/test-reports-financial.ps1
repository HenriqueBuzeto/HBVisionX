# Financial Report Runtime Validation Test Script
# This script executes real runtime tests for the Financial Report endpoint

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"
$TenantId = "22222222-2222-2222-2222-222222222222"

# Function to make API calls
function Invoke-ApiCall {
    param(
        [string]$Endpoint,
        [string]$Method = "GET",
        [hashtable]$Body = $null,
        [string]$Token = $null
    )
    
    $headers = @{"Content-Type" = "application/json; charset=utf-8"}
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    
    $uri = "$BaseUrl$Endpoint"
    
    try {
        if ($Body) {
            $jsonBody = $Body | ConvertTo-Json -Depth 10
            Write-Host "  Request: $Method $uri" -ForegroundColor DarkGray
            $utf8Body = [System.Text.Encoding]::UTF8.GetBytes($jsonBody)
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers -Body $utf8Body
        } else {
            Write-Host "  Request: $Method $uri" -ForegroundColor DarkGray
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers
        }
        return @{ Success = $true; Response = $response }
    } catch {
        $statusCode = $null
        if ($_.Exception.Response) {
            $statusCode = $_.Exception.Response.StatusCode.value__
        }
        $errorMessage = $_.Exception.Message
        Write-Host "  Error: $errorMessage - Status: $statusCode" -ForegroundColor DarkYellow
        
        if ($_.Exception.Response) {
            $responseStream = $_.Exception.Response.GetResponseStream()
            if ($responseStream) {
                $reader = New-Object System.IO.StreamReader($responseStream)
                $responseBody = $reader.ReadToEnd()
                try {
                    $errorDetails = $responseBody | ConvertFrom-Json
                    return @{ Success = $false; Error = $errorDetails; StatusCode = $statusCode }
                } catch {
                    return @{ Success = $false; Error = @{ message = $responseBody }; StatusCode = $statusCode }
                }
            }
        }
        return @{ Success = $false; Error = @{ message = $errorMessage }; StatusCode = $statusCode }
    }
}

Write-Host "=== INICIANDO TESTES DO RELATORIO FINANCEIRO ===" -ForegroundColor Cyan

# Passo 1: Testar acesso sem Token (Bloqueado com 401)
Write-Host "`nPasso 1: Testando acesso sem autenticacao (esperado 401)..." -ForegroundColor Blue
$noAuthRes = Invoke-ApiCall -Endpoint "/api/reports/financial" -Method "GET"
if ($noAuthRes.StatusCode -eq 401) {
    Write-Host "  OK: Acesso nao autenticado foi bloqueado com status 401." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Rota aceitou chamada sem autenticacao ou retornou status $($noAuthRes.StatusCode)" -ForegroundColor Red
    exit 1
}

# Passo 2: Login para obter Token
Write-Host "`nPasso 2: Efetuando login..." -ForegroundColor Blue
$loginBody = @{
    email = $AdminEmail
    password = $AdminPassword
}
$loginRes = Invoke-ApiCall -Endpoint "/auth/login" -Method "POST" -Body $loginBody
if (-not $loginRes.Success) {
    Write-Host "  FALHA: Nao foi possivel obter o token de login." -ForegroundColor Red
    exit 1
}

$Token = $loginRes.Response.data.accessToken
if (-not $Token) {
    $Token = $loginRes.Response.token
}

if (-not $Token) {
    Write-Host "  FALHA: Token nao encontrado na resposta de login." -ForegroundColor Red
    exit 1
}

Write-Host "  Login efetuado com sucesso! Token obtido." -ForegroundColor Green

# Passo 3: Executar relatório completo sem filtros
Write-Host "`nPasso 3: Buscando relatorio financeiro completo (sem filtros)..." -ForegroundColor Blue
$reportRes = Invoke-ApiCall -Endpoint "/api/reports/financial" -Method "GET" -Token $Token
if (-not $reportRes.Success) {
    Write-Host "  FALHA: Erro ao obter o relatorio financeiro." -ForegroundColor Red
    exit 1
}

$data = $reportRes.Response
Write-Host "  Relatorio gerado com sucesso!" -ForegroundColor Green
Write-Host "  === KPIs CONSOLIDADOS ===" -ForegroundColor DarkGreen
Write-Host "  Recebido Hoje: R$ $($data.kpis.receivedToday)" -ForegroundColor Green
Write-Host "  A Receber Hoje: R$ $($data.kpis.toReceiveToday)" -ForegroundColor Green
Write-Host "  Vencido: R$ $($data.kpis.overdueAmount)" -ForegroundColor Green
Write-Host "  A Vencer: R$ $($data.kpis.upcomingAmount)" -ForegroundColor Green
Write-Host "  Contas Pagas: R$ $($data.kpis.paidPayables)" -ForegroundColor Green
Write-Host "  Contas em Aberto: R$ $($data.kpis.openPayables)" -ForegroundColor Green
Write-Host "  Saldo Realizado (CashMovement): R$ $($data.kpis.actualBalance)" -ForegroundColor Green
Write-Host "  Saldo Previsto: R$ $($data.kpis.forecastedBalance)" -ForegroundColor Green
Write-Host "  Inadimplencia: $([Math]::Round($data.kpis.delinquencyRate * 100, 2))%" -ForegroundColor Green

# Validar regras de KPIs
if ($null -eq $data.kpis.receivedToday) {
    Write-Host "  FALHA: receivedToday nao pode ser nulo." -ForegroundColor Red
    exit 1
}
if ($null -eq $data.kpis.actualBalance) {
    Write-Host "  FALHA: actualBalance nao pode ser nulo." -ForegroundColor Red
    exit 1
}
if ($null -eq $data.kpis.forecastedBalance) {
    Write-Host "  FALHA: forecastedBalance nao pode ser nulo." -ForegroundColor Red
    exit 1
}

Write-Host "`n  === SERIES TEMPORAIS (CASH FLOW) ===" -ForegroundColor DarkGreen
$flowCount = $data.cashFlow.Count
Write-Host "  Registros de fluxo de caixa retornados: $flowCount" -ForegroundColor Green
if ($flowCount -gt 0) {
    $firstFlow = $data.cashFlow[0]
    Write-Host "    - Exemplo de registro: Data: $($firstFlow.date) | Real Inflow: $($firstFlow.realInflow) | Real Outflow: $($firstFlow.realOutflow) | Forecast Inflow: $($firstFlow.forecastInflow) | Forecast Outflow: $($firstFlow.forecastOutflow)" -ForegroundColor Gray
}

Write-Host "`n  === AGRUPAMENTO METODOS DE PAGAMENTO ===" -ForegroundColor DarkGreen
foreach ($m in $data.methods) {
    Write-Host "    - Metodo: $($m.method) | Total: R$ $($m.amount)" -ForegroundColor Gray
}

# Passo 4: Filtrar por Periodo
Write-Host "`nPasso 4: Filtrando por periodo de datas..." -ForegroundColor Blue
$dateFilterRes = Invoke-ApiCall -Endpoint "/api/reports/financial?startDate=2026-06-01T00:00:00Z&endDate=2026-06-30T23:59:59Z" -Method "GET" -Token $Token
if ($dateFilterRes.Success) {
    Write-Host "  OK: Filtragem por periodo executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por periodo." -ForegroundColor Red
    exit 1
}

# Passo 5: Filtrar por Filial
Write-Host "`nPasso 5: Filtrando por filial..." -ForegroundColor Blue
# Pegar uma filial dos dados se houver
$branchIdFilter = ""
if ($data.receivables.Count -gt 0) {
    $branchIdFilter = $data.receivables[0].branchId
}
if (-not $branchIdFilter -and $data.payables.Count -gt 0) {
    $branchIdFilter = $data.payables[0].branchId
}

if ($branchIdFilter) {
    $branchRes = Invoke-ApiCall -Endpoint "/api/reports/financial?branchId=$branchIdFilter" -Method "GET" -Token $Token
    if ($branchRes.Success) {
        Write-Host "  OK: Filtragem por filial executada com sucesso." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Erro ao filtrar por filial." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "  Aviso: Nenhuma filial disponivel para teste de filtro, pulando." -ForegroundColor Yellow
}

# Passo 6: Filtrar por Cliente
Write-Host "`nPasso 6: Filtrando por cliente..." -ForegroundColor Blue
$customerIdFilter = ""
if ($data.receivables.Count -gt 0) {
    $customerIdFilter = $data.receivables[0].customerId
}

if ($customerIdFilter) {
    $custRes = Invoke-ApiCall -Endpoint "/api/reports/financial?customerId=$customerIdFilter" -Method "GET" -Token $Token
    if ($custRes.Success) {
        Write-Host "  OK: Filtragem por cliente executada com sucesso." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Erro ao filtrar por cliente." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "  Aviso: Nenhum cliente disponivel para teste de filtro, pulando." -ForegroundColor Yellow
}

# Passo 7: Filtrar por Fornecedor
Write-Host "`nPasso 7: Filtrando por fornecedor..." -ForegroundColor Blue
$supplierIdFilter = ""
if ($data.payables.Count -gt 0) {
    $supplierIdFilter = $data.payables[0].supplierId
}

if ($supplierIdFilter) {
    $suppRes = Invoke-ApiCall -Endpoint "/api/reports/financial?supplierId=$supplierIdFilter" -Method "GET" -Token $Token
    if ($suppRes.Success) {
        Write-Host "  OK: Filtragem por fornecedor executada com sucesso." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Erro ao filtrar por fornecedor." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "  Aviso: Nenhum fornecedor disponivel para teste de filtro, pulando." -ForegroundColor Yellow
}

# Passo 8: Filtrar por Metodo de Pagamento
Write-Host "`nPasso 8: Filtrando por metodo de pagamento..." -ForegroundColor Blue
$methodFilterRes = Invoke-ApiCall -Endpoint "/api/reports/financial?paymentMethod=pix" -Method "GET" -Token $Token
if ($methodFilterRes.Success) {
    Write-Host "  OK: Filtragem por metodo PIX executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por metodo de pagamento." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES FINANCEIROS DE RUNTIME CONCLUIDOS COM SUCESSO! ===" -ForegroundColor Green
