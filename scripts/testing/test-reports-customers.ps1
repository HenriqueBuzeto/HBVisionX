# Customer Report Runtime Validation Test Script
# This script executes real runtime tests for the Customer Report endpoint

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

Write-Host "=== INICIANDO TESTES DO RELATORIO DE CLIENTES ===" -ForegroundColor Cyan

# Passo 1: Testar acesso sem Token (Bloqueado com 401)
Write-Host "`nPasso 1: Testando acesso sem autenticacao (esperado 401)..." -ForegroundColor Blue
$noAuthRes = Invoke-ApiCall -Endpoint "/api/reports/customers" -Method "GET"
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
Write-Host "`nPasso 3: Buscando relatorio de clientes completo (sem filtros)..." -ForegroundColor Blue
$reportRes = Invoke-ApiCall -Endpoint "/api/reports/customers" -Method "GET" -Token $Token
if (-not $reportRes.Success) {
    Write-Host "  FALHA: Erro ao obter o relatorio de clientes." -ForegroundColor Red
    exit 1
}

$data = $reportRes.Response
Write-Host "  Relatorio gerado com sucesso!" -ForegroundColor Green
Write-Host "  === KPIs CONSOLIDADOS ===" -ForegroundColor DarkGreen
Write-Host "  Clientes Ativos: $($data.kpis.totalActive)" -ForegroundColor Green
Write-Host "  Novos Clientes: $($data.kpis.newCustomers)" -ForegroundColor Green
Write-Host "  Ticket Medio: R$ $($data.kpis.averageTicket)" -ForegroundColor Green
Write-Host "  Clientes Inativos: $($data.kpis.totalInactive)" -ForegroundColor Green
Write-Host "  Clientes Inadimplentes: $($data.kpis.totalDelinquent)" -ForegroundColor Green
Write-Host "  Credito Utilizado: R$ $($data.kpis.totalCreditUtilized)" -ForegroundColor Green

# Validar KPIs
if ($null -eq $data.kpis.totalActive) { Write-Host "  FALHA: totalActive nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.kpis.newCustomers) { Write-Host "  FALHA: newCustomers nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.kpis.averageTicket) { Write-Host "  FALHA: averageTicket nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.kpis.totalInactive) { Write-Host "  FALHA: totalInactive nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.kpis.totalDelinquent) { Write-Host "  FALHA: totalDelinquent nao pode ser nulo." -ForegroundColor Red; exit 1 }
if ($null -eq $data.kpis.totalCreditUtilized) { Write-Host "  FALHA: totalCreditUtilized nao pode ser nulo." -ForegroundColor Red; exit 1 }

# Passo 4: Filtrar por Filial
Write-Host "`nPasso 4: Filtrando por filial..." -ForegroundColor Blue
$branchRes = Invoke-ApiCall -Endpoint "/api/reports/customers?branchId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($branchRes.Success) {
    Write-Host "  OK: Filtragem por filial executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por filial." -ForegroundColor Red
    exit 1
}

# Passo 5: Filtrar por Grupo de Clientes
Write-Host "`nPasso 5: Filtrando por grupo..." -ForegroundColor Blue
$groupRes = Invoke-ApiCall -Endpoint "/api/reports/customers?customerGroupId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($groupRes.Success) {
    Write-Host "  OK: Filtragem por grupo executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por grupo." -ForegroundColor Red
    exit 1
}

# Passo 6: Filtrar por Tag
Write-Host "`nPasso 6: Filtrando por tag..." -ForegroundColor Blue
$tagRes = Invoke-ApiCall -Endpoint "/api/reports/customers?tagId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($tagRes.Success) {
    Write-Host "  OK: Filtragem por tag executada com sucesso." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por tag." -ForegroundColor Red
    exit 1
}

# Passo 7: Filtrar por Status Ativo/Inativo/Inadimplente
Write-Host "`nPasso 7: Filtrando por status active..." -ForegroundColor Blue
$activeRes = Invoke-ApiCall -Endpoint "/api/reports/customers?status=active" -Method "GET" -Token $Token
if ($activeRes.Success) {
    Write-Host "  OK: Filtragem por status active executada." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status active." -ForegroundColor Red
    exit 1
}

Write-Host "`nPasso 7.1: Filtrando por status inactive..." -ForegroundColor Blue
$inactiveFilterRes = Invoke-ApiCall -Endpoint "/api/reports/customers?status=inactive" -Method "GET" -Token $Token
if ($inactiveFilterRes.Success) {
    Write-Host "  OK: Filtragem por status inactive executada." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status inactive." -ForegroundColor Red
    exit 1
}

Write-Host "`nPasso 7.2: Filtrando por status delinquent..." -ForegroundColor Blue
$delinquentFilterRes = Invoke-ApiCall -Endpoint "/api/reports/customers?status=delinquent" -Method "GET" -Token $Token
if ($delinquentFilterRes.Success) {
    Write-Host "  OK: Filtragem por status delinquent executada." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por status delinquent." -ForegroundColor Red
    exit 1
}

# Passo 8: Filtragem dinâmica (best-effort) por Profissão e Origem
Write-Host "`nPasso 8: Filtrando por profissao (regra temporaria)..." -ForegroundColor Blue
$profRes = Invoke-ApiCall -Endpoint "/api/reports/customers?professionId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($profRes.Success) {
    Write-Host "  OK: Filtragem por profissao concluida." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por profissao." -ForegroundColor Red
    exit 1
}

Write-Host "`nPasso 8.1: Filtrando por origem (regra temporaria)..." -ForegroundColor Blue
$originRes = Invoke-ApiCall -Endpoint "/api/reports/customers?originId=11111111-1111-1111-1111-111111111111" -Method "GET" -Token $Token
if ($originRes.Success) {
    Write-Host "  OK: Filtragem por origem concluida." -ForegroundColor Green
} else {
    Write-Host "  FALHA: Erro ao filtrar por origem." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== TODOS OS TESTES DE CLIENTES CONCLUIDOS COM SUCESSO! ===" -ForegroundColor Green
