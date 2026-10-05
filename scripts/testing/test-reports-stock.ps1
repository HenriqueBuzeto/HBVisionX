# Stock Report Runtime Validation Test Script
# This script executes real runtime tests for the Stock Report endpoint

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

Write-Host "=== INICIANDO TESTES DO RELATORIO DE ESTOQUE ===" -ForegroundColor Cyan

# Passo 1: Testar acesso sem Token (Bloqueado com 401)
Write-Host "`nPasso 1: Testando acesso sem autenticacao (esperado 401)..." -ForegroundColor Blue
$noAuthRes = Invoke-ApiCall -Endpoint "/api/reports/stock" -Method "GET"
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
Write-Host "`nPasso 3: Buscando relatorio de estoque completo (sem filtros)..." -ForegroundColor Blue
$reportRes = Invoke-ApiCall -Endpoint "/api/reports/stock" -Method "GET" -Token $Token
if (-not $reportRes.Success) {
    Write-Host "  FALHA: Erro ao obter o relatorio de estoque." -ForegroundColor Red
    exit 1
}

$data = $reportRes.Response
Write-Host "  Relatorio gerado com sucesso!" -ForegroundColor Green
Write-Host "  === KPIs CONSOLIDADOS ===" -ForegroundColor DarkGreen
Write-Host "  Quantidade Total de Itens: $($data.kpis.totalStockQty)" -ForegroundColor Green
Write-Host "  Valor Total a Custo: R$ $($data.kpis.totalStockCostValue)" -ForegroundColor Green
Write-Host "  Valor Total a Venda: R$ $($data.kpis.totalStockSaleValue)" -ForegroundColor Green
Write-Host "  Produtos com Baixo Estoque: $($data.kpis.lowStockCount)" -ForegroundColor Green
Write-Host "  Produtos com Estoque Zerado: $($data.kpis.criticalStockCount)" -ForegroundColor Green
Write-Host "  Produtos sem Giro: $($data.kpis.noTurnoverCount)" -ForegroundColor Green

# Validar regras de KPIs
if ($null -eq $data.kpis.totalStockQty) {
    Write-Host "  FALHA: totalStockQty nao pode ser nulo." -ForegroundColor Red
    exit 1
}
if ($null -eq $data.kpis.totalStockCostValue) {
    Write-Host "  FALHA: totalStockCostValue nao pode ser nulo." -ForegroundColor Red
    exit 1
}
if ($null -eq $data.kpis.totalStockSaleValue) {
    Write-Host "  FALHA: totalStockSaleValue nao pode ser nulo." -ForegroundColor Red
    exit 1
}

Write-Host "`n  === EXEMPLO CURVA ABC ===" -ForegroundColor DarkGreen
$abcCount = $data.abc.Count
Write-Host "  Total de produtos com vendas na Curva ABC: $abcCount" -ForegroundColor Green
if ($abcCount -gt 0) {
    $firstAbc = $data.abc[0]
    Write-Host "    - Primeiro colocado: $($firstAbc.productName) | SKU: $($firstAbc.sku) | Receita: R$ $($firstAbc.revenue) | Qtd: $($firstAbc.qtySold) | Acumulado: $($firstAbc.accumulatedPercentage)% | Classe: $($firstAbc.classCategory)" -ForegroundColor Gray
}

Write-Host "`n  === EXEMPLO GIRO DE ESTOQUE ===" -ForegroundColor DarkGreen
$giroCount = $data.giro.Count
Write-Host "  Total de produtos no Giro: $giroCount" -ForegroundColor Green
if ($giroCount -gt 0) {
    $firstGiro = $data.giro[0]
    Write-Host "    - Exemplo de Giro: $($firstGiro.productName) | SKU: $($firstGiro.sku) | Vendas: $($firstGiro.quantitySold) | Dias sem Venda: $($firstGiro.daysWithoutSale)" -ForegroundColor Gray
}

Write-Host "`n  === EXEMPLO ALERTA DE ESTOQUE CRITICO ===" -ForegroundColor DarkGreen
$criticalCount = $data.critical.Count
Write-Host "  Total de produtos em Alerta Crítico: $criticalCount" -ForegroundColor Green
if ($criticalCount -gt 0) {
    $firstCrit = $data.critical[0]
    Write-Host "    - Exemplo de Alerta: $($firstCrit.productName) | SKU: $($firstCrit.sku) | Estoque: $($firstCrit.currentStock) | Minimo: $($firstCrit.minimumStock) | Fonte Minimo: $($firstCrit.minimumStockSource) | Status: $($firstCrit.status)" -ForegroundColor Gray
}

# Passo 4: Filtrar por Filial
Write-Host "`nPasso 4: Filtrando por filial..." -ForegroundColor Blue
$branchIdFilter = ""
if ($data.critical.Count -gt 0) {
    $branchIdFilter = $data.critical[0].branchId
}
if ($branchIdFilter) {
    $branchRes = Invoke-ApiCall -Endpoint "/api/reports/stock?branchId=$branchIdFilter" -Method "GET" -Token $Token
    if ($branchRes.Success) {
        Write-Host "  OK: Filtragem por filial executada com sucesso." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Erro ao filtrar por filial." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "  Aviso: Sem dados de filial para filtrar, pulando." -ForegroundColor Yellow
}

# Passo 5: Filtrar por Categoria
Write-Host "`nPasso 5: Filtrando por categoria..." -ForegroundColor Blue
$categoryFilterRes = Invoke-ApiCall -Endpoint "/api/reports/stock?categoryId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($categoryFilterRes.Success) {
    Write-Host "  OK: Filtragem por categoria executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por categoria." -ForegroundColor Red
    exit 1
}

# Passo 6: Filtrar por Fornecedor (JSONB)
Write-Host "`nPasso 6: Filtrando por fornecedor via JSONB..." -ForegroundColor Blue
$supplierFilterRes = Invoke-ApiCall -Endpoint "/api/reports/stock?supplierId=33333333-3333-3333-3333-333333333333" -Method "GET" -Token $Token
if ($supplierFilterRes.Success) {
    Write-Host "  OK: Filtragem por fornecedor via JSONB executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por fornecedor." -ForegroundColor Red
    exit 1
}

# Passo 7: Filtrar por Produto Específico
Write-Host "`nPasso 7: Filtrando por produto..." -ForegroundColor Blue
if ($data.giro.Count -gt 0) {
    $prodId = $data.giro[0].productId
    $prodRes = Invoke-ApiCall -Endpoint "/api/reports/stock?productId=$prodId" -Method "GET" -Token $Token
    if ($prodRes.Success) {
        Write-Host "  OK: Filtragem por produto executada com sucesso." -ForegroundColor Green
    } else {
        Write-Host "  FALHA: Erro ao filtrar por produto." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "  Aviso: Sem produtos para testar filtro, pulando." -ForegroundColor Yellow
}

# Passo 8: Filtrar por status 'low'
Write-Host "`nPasso 8: Filtrando por status low (baixo estoque)..." -ForegroundColor Blue
$lowRes = Invoke-ApiCall -Endpoint "/api/reports/stock?stockStatus=low" -Method "GET" -Token $Token
if ($lowRes.Success) {
    Write-Host "  OK: Filtragem por status low executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status low." -ForegroundColor Red
    exit 1
}

# Passo 9: Filtrar por status 'out'
Write-Host "`nPasso 9: Filtrando por status out (estoque zerado)..." -ForegroundColor Blue
$outRes = Invoke-ApiCall -Endpoint "/api/reports/stock?stockStatus=out" -Method "GET" -Token $Token
if ($outRes.Success) {
    Write-Host "  OK: Filtragem por status out executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status out." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DE ESTOQUE CONCLUIDOS COM SUCESSO! ===" -ForegroundColor Green
