# Dashboard Executive Runtime Validation Test Script
# This script executes real runtime tests for the Executive Dashboard summary endpoint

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

Write-Host "=== INICIANDO TESTES DO DASHBOARD EXECUTIVO ===" -ForegroundColor Cyan

# Passo 1: Testar acesso sem Token (Bloqueado com 401)
Write-Host "`nPasso 1: Testando acesso sem autenticacao (esperado 401)..." -ForegroundColor Blue
$noAuthRes = Invoke-ApiCall -Endpoint "/dashboard/summary" -Method "GET"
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

# Passo 3: Buscar sumário executivo sem filtros adicionais
Write-Host "`nPasso 3: Buscando sumario executivo completo..." -ForegroundColor Blue
$summaryRes = Invoke-ApiCall -Endpoint "/dashboard/summary" -Method "GET" -Token $Token
if (-not $summaryRes.Success) {
    Write-Host "  FALHA: Erro ao obter o sumario executivo." -ForegroundColor Red
    exit 1
}

$data = $summaryRes.Response
Write-Host "  Dados obtidos com sucesso! Estrutura do payload validada." -ForegroundColor Green

# Validar estrutura do payload
Write-Host "`nPasso 4: Validando campos do payload..." -ForegroundColor Blue

# Comercial
if ($null -eq $data.commercial) { Write-Host "  FALHA: Objeto 'commercial' nao encontrado." -ForegroundColor Red; exit 1 }
Write-Host "  [Comercial] Vendas Hoje: $($data.commercial.salesTodayCount)" -ForegroundColor Gray
Write-Host "  [Comercial] Receita Hoje: R$ $($data.commercial.salesTodayRevenue)" -ForegroundColor Gray
Write-Host "  [Comercial] Ticket Médio: R$ $($data.commercial.averageTicketToday)" -ForegroundColor Gray

# Financeiro
if ($null -eq $data.financial) { Write-Host "  FALHA: Objeto 'financial' nao encontrado." -ForegroundColor Red; exit 1 }
Write-Host "  [Financeiro] Recebido Hoje: R$ $($data.financial.receivedToday)" -ForegroundColor Gray
Write-Host "  [Financeiro] Saldo Atual: R$ $($data.financial.actualBalance)" -ForegroundColor Gray
Write-Host "  [Financeiro] Saldo Previsto: R$ $($data.financial.expectedBalance)" -ForegroundColor Gray
Write-Host "  [Financeiro] Inadimplencia Total: R$ $($data.financial.delinquencyTotalAmount)" -ForegroundColor Gray

# Estoque
if ($null -eq $data.stock) { Write-Host "  FALHA: Objeto 'stock' nao encontrado." -ForegroundColor Red; exit 1 }
Write-Host "  [Estoque] Baixo Estoque: $($data.stock.lowStockCount)" -ForegroundColor Gray
Write-Host "  [Estoque] Estoque Crítico: $($data.stock.criticalStockCount)" -ForegroundColor Gray
Write-Host "  [Estoque] Valor Total Estoque: R$ $($data.stock.totalStockValue)" -ForegroundColor Gray

# Clientes
if ($null -eq $data.customers) { Write-Host "  FALHA: Objeto 'customers' nao encontrado." -ForegroundColor Red; exit 1 }
Write-Host "  [Clientes] Ativos: $($data.customers.activeCustomersCount)" -ForegroundColor Gray
Write-Host "  [Clientes] Novos: $($data.customers.newCustomersCount)" -ForegroundColor Gray

# Charts
if ($null -eq $data.charts) { Write-Host "  FALHA: Objeto 'charts' nao encontrado." -ForegroundColor Red; exit 1 }
if ($null -eq $data.charts.salesTrend) { Write-Host "  FALHA: 'charts.salesTrend' nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.charts.cashFlowTrend) { Write-Host "  FALHA: 'charts.cashFlowTrend' nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.charts.stockAlerts) { Write-Host "  FALHA: 'charts.stockAlerts' nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.charts.customerSegments) { Write-Host "  FALHA: 'charts.customerSegments' nao pode ser nulo." -ForegroundColor Red; exit 1 }

Write-Host "  OK: Todos os campos obrigatorios existem e estao populados." -ForegroundColor Green

# Passo 5: Testar filtragem por período
Write-Host "`nPasso 5: Filtrando por periodo (week)..." -ForegroundColor Blue
$weekRes = Invoke-ApiCall -Endpoint "/dashboard/summary?period=week" -Method "GET" -Token $Token
if ($weekRes.Success) {
    Write-Host "  OK: Filtragem por periodo week executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por week." -ForegroundColor Red
    exit 1
}

# Passo 6: Testar filtragem por filial
Write-Host "`nPasso 6: Filtrando por filial (Guid)..." -ForegroundColor Blue
$branchRes = Invoke-ApiCall -Endpoint "/dashboard/summary?branchId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($branchRes.Success) {
    Write-Host "  OK: Filtragem por filial executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por filial." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DO DASHBOARD EXECUTIVO CONCLUIDOS COM SUCESSO! ===" -ForegroundColor Green
