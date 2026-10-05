# Script de Teste Controlado para Migração de Clientes
# Este script ajuda a executar os testes definidos no protocolo de validação (10 clientes).

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"
$TenantId = "22222222-2222-2222-2222-222222222222"
$BranchId = "11111111-1111-1111-1111-111111111111"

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
            $utf8Body = [System.Text.Encoding]::UTF8.GetBytes($jsonBody)
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers -Body $utf8Body
        } else {
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers
        }
        return @{ Success = $true; Response = $response }
    } catch {
        $statusCode = $null
        if ($_.Exception.Response) {
            $statusCode = $_.Exception.Response.StatusCode.value__
        }
        $errorMessage = $_.Exception.Message
        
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

Write-Host "=== INICIANDO PROTOCOLO DE TESTES CONTROLADOS ===" -ForegroundColor Cyan

# 1. Login
Write-Host "`n1. Efetuando login administrativo..." -ForegroundColor Blue
$loginRes = Invoke-ApiCall -Endpoint "/auth/login" -Method "POST" -Body @{ email = $AdminEmail; password = $AdminPassword }
if (-not $loginRes.Success) {
    Write-Host "[FALHA] Nao foi possivel obter o token de login. Verifique se o backend esta rodando." -ForegroundColor Red
    exit 1
}
$Token = $loginRes.Response.data.accessToken
if (-not $Token) { $Token = $loginRes.Response.token }
Write-Host "[OK] Autenticado com sucesso." -ForegroundColor Green

# 2. Obter ou criar Job de Migração
Write-Host "`n2. Buscando ultimo Job de migracao..." -ForegroundColor Blue
$jobsRes = Invoke-ApiCall -Endpoint "/admin/data-migrations?pageSize=1" -Method "GET" -Token $Token
$job = $null
if ($jobsRes.Success -and $jobsRes.Response.items.Count -gt 0) {
    $job = $jobsRes.Response.items[0]
}

if ($null -eq $job) {
    Write-Host "Nenhum job existente. Criando novo job..." -ForegroundColor Yellow
    $createRes = Invoke-ApiCall -Endpoint "/admin/data-migrations" -Method "POST" -Body @{
        title = "Job de Teste Controlado"
        targetTenantId = $TenantId
        targetBranchId = $BranchId
    } -Token $Token
    if (-not $createRes.Success) {
        Write-Host "[FALHA] Erro ao criar job." -ForegroundColor Red
        exit 1
    }
    $job = $createRes.Response
}
$jobId = $job.id
Write-Host "[OK] Job ID obtido: $jobId" -ForegroundColor Green

# Menu de opções
Write-Host "`nSelecione o teste que deseja disparar:" -ForegroundColor Cyan
Write-Host "1) Dry Run (Simulacao completa)"
Write-Host "2) Promocao / Importacao de Clientes"
Write-Host "3) Rollback do Lote"
Write-Host "4) Descobrir Schema & Gerar Blueprint de Produtos"
$choice = Read-Host "Opcao (1, 2, 3 ou 4)"

if ($choice -eq "1") {
    Write-Host "`nExecutando Dry Run (Simulacao)..." -ForegroundColor Blue
    $dryRes = Invoke-ApiCall -Endpoint "/admin/data-migrations/$jobId/validate" -Method "POST" -Token $Token
    if ($dryRes.Success) {
        Write-Host "[OK] Dry Run concluido!" -ForegroundColor Green
        $dryRes.Response | ConvertTo-Json -Depth 5 | Write-Host -ForegroundColor Gray
    } else {
        Write-Host "[ERRO] Falha no Dry Run: $($dryRes.Error.message)" -ForegroundColor Red
    }
}
elseif ($choice -eq "4") {
    Write-Host "`nExecutando Descoberta Global e Inferencia de Grafo..." -ForegroundColor Blue
    $discRes = Invoke-ApiCall -Endpoint "/admin/data-migrations/$jobId/discover-blueprint" -Method "POST" -Token $Token
    if ($discRes.Success) {
        Write-Host "[OK] Descoberta concluida com sucesso!" -ForegroundColor Green
        $discRes.Response | ConvertTo-Json -Depth 5 | Write-Host -ForegroundColor Gray
        Write-Host "Verifique o Blueprint gerado em: C:\Users\HB Studio Dev\.gemini\antigravity-ide\brain\c7405174-b333-48ce-882d-832906fcdf2d\PRODUCT_MIGRATION_BLUEPRINT.md" -ForegroundColor Cyan
    } else {
        Write-Host "[ERRO] Falha na descoberta: $($discRes.Error.message)" -ForegroundColor Red
    }
}
elseif ($choice -eq "2") {
    $replace = Read-Host "Deseja substituir dados existentes (ReplaceExisting)? (S/N)"
    $replaceBool = $replace -eq "S" -or $replace -eq "s"
    
    $limit = Read-Host "Quantidade de registros a promover? (Deixe em branco para 10)"
    if ([string]::IsNullOrWhiteSpace($limit)) { $limit = 10 }
    else { $limit = [int]$limit }
    
    Write-Host "`nExecutando Promocao de Clientes (Limite: $limit)..." -ForegroundColor Blue
    $importBody = @{
        selectedTables = @("customers")
        replaceExisting = $replaceBool
        limit = $limit
    }
    $importRes = Invoke-ApiCall -Endpoint "/admin/data-migrations/$jobId/import" -Method "POST" -Body $importBody -Token $Token
    if ($importRes.Success) {
        Write-Host "[OK] Promocao finalizada com sucesso!" -ForegroundColor Green
        $importRes.Response | ConvertTo-Json -Depth 5 | Write-Host -ForegroundColor Gray
    } else {
        Write-Host "[ERRO] Falha na promocao: $($importRes.Error.message)" -ForegroundColor Red
    }
}
elseif ($choice -eq "3") {
    Write-Host "`nExecutando Rollback..." -ForegroundColor Blue
    $rollRes = Invoke-ApiCall -Endpoint "/admin/data-migrations/$jobId/rollback" -Method "POST" -Token $Token
    if ($rollRes.Success) {
        Write-Host "[OK] Rollback executado com sucesso!" -ForegroundColor Green
        $rollRes.Response | ConvertTo-Json -Depth 5 | Write-Host -ForegroundColor Gray
    } else {
        Write-Host "[ERRO] Falha no rollback: $($rollRes.Error.message)" -ForegroundColor Red
    }
}
else {
    Write-Host "Opcao invalida." -ForegroundColor Red
}
