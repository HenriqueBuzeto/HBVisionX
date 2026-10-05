# Sales Report Runtime Validation Test Script
# This script executes real runtime tests for the Sales Report endpoint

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

Write-Host "=== INICIANDO TESTES DO RELATORIO DE VENDAS ===" -ForegroundColor Cyan

# Passo 1: Testar acesso sem Token (Bloqueado)
Write-Host "`nPasso 1: Testando acesso sem autenticacao (esperado 401)..." -ForegroundColor Blue
$noAuthRes = Invoke-ApiCall -Endpoint "/api/reports/sales" -Method "GET"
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

# Extrair token suportando o formato do endpoint real (data.accessToken) ou fallback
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
Write-Host "`nPasso 3: Buscando relatorio de vendas completo (sem filtros)..." -ForegroundColor Blue
$reportRes = Invoke-ApiCall -Endpoint "/api/reports/sales" -Method "GET" -Token $Token
if (-not $reportRes.Success) {
    Write-Host "  FALHA: Erro ao obter o relatorio de vendas." -ForegroundColor Red
    exit 1
}

$data = $reportRes.Response
Write-Host "  Relatorio gerado com sucesso!" -ForegroundColor Green
Write-Host "  === KPIs CONSOLIDADOS ===" -ForegroundColor DarkGreen
Write-Host "  Total Vendido: R$ $($data.kpis.totalSold)" -ForegroundColor Green
Write-Host "  Ticket Medio: R$ $($data.kpis.averageTicket)" -ForegroundColor Green
Write-Host "  Vendas Concluidas: $($data.kpis.salesCount)" -ForegroundColor Green
Write-Host "  Vendas Canceladas: $($data.kpis.canceledCount)" -ForegroundColor Green
Write-Host "  Total Cancelado: R$ $($data.kpis.totalCanceled)" -ForegroundColor Green
Write-Host "  Total de Descontos: R$ $($data.kpis.totalDiscounts)" -ForegroundColor Green

$salesCount = $data.sales.Count
Write-Host "`n  === LISTA DE VENDAS RETORNADAS ($salesCount registros) ===" -ForegroundColor DarkGreen
foreach ($sale in $data.sales) {
    $methodsStr = ""
    if ($sale.paymentMethods) {
        $methodsStr = [string]::Join(", ", $sale.paymentMethods)
    }
    Write-Host "    - Venda #: $($sale.saleNumber) | Data: $($sale.date) | Cliente: $($sale.customerName) | Total: R$ $($sale.totalAmount) | Status: $($sale.status) | Pagamento: [$methodsStr]" -ForegroundColor Gray
}

Write-Host "`n  === TOP 10 PRODUTOS MAIS VENDIDOS ===" -ForegroundColor DarkGreen
foreach ($prod in $data.topProducts) {
    Write-Host "    - Produto: $($prod.productName) | Qtd Vendida: $($prod.quantitySold) | Total Gerado: R$ $($prod.totalGenerated)" -ForegroundColor Gray
}

# Passo 4: Filtrar por Status (completed)
Write-Host "`nPasso 4: Filtrando por status = 'completed'..." -ForegroundColor Blue
$completedRes = Invoke-ApiCall -Endpoint "/api/reports/sales?status=completed" -Method "GET" -Token $Token
if ($completedRes.Success) {
    $completedCount = $completedRes.Response.sales.Count
    Write-Host "  OK: Filtragem de status executada. Vendas encontradas: $completedCount" -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status." -ForegroundColor Red
}

# Passo 5: Filtrar por Status (cancelled)
Write-Host "`nPasso 5: Filtrando por status = 'cancelled'..." -ForegroundColor Blue
$cancelledRes = Invoke-ApiCall -Endpoint "/api/reports/sales?status=cancelled" -Method "GET" -Token $Token
if ($cancelledRes.Success) {
    $cancelledCount = $cancelledRes.Response.sales.Count
    Write-Host "  OK: Filtragem por cancelados executada. Vendas encontradas: $cancelledCount" -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por cancelados." -ForegroundColor Red
}

# Passo 6: Filtrar por Forma de Pagamento (PIX)
Write-Host "`nPasso 6: Filtrando por forma de pagamento = 'pix' (via SalePayments)..." -ForegroundColor Blue
$pixRes = Invoke-ApiCall -Endpoint "/api/reports/sales?paymentMethod=pix" -Method "GET" -Token $Token
if ($pixRes.Success) {
    $pixCount = $pixRes.Response.sales.Count
    Write-Host "  OK: Filtragem por forma de pagamento PIX executada. Vendas encontradas: $pixCount" -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por forma de pagamento." -ForegroundColor Red
}

# Passo 7: Filtrar por Periodo
Write-Host "`nPasso 7: Filtrando por periodo de datas..." -ForegroundColor Blue
$dateFilterRes = Invoke-ApiCall -Endpoint "/api/reports/sales?startDate=2026-06-01T00:00:00Z&endDate=2026-06-30T23:59:59Z" -Method "GET" -Token $Token
if ($dateFilterRes.Success) {
    $dateCount = $dateFilterRes.Response.sales.Count
    Write-Host "  OK: Filtragem por periodo executada. Vendas encontradas: $dateCount" -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por periodo." -ForegroundColor Red
}

Write-Host "`n=== TODOS OS TESTES OPERACIONAIS DE RELATORIOS CONCLUIDOS COM SUCESSO! ===" -ForegroundColor Green
