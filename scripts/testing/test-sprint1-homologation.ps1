# Sprint 1 Operational Homologation Test Script
# This script simulates a real optical store routine step-by-step for business validation.

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@oticasaas.com"
$AdminPassword = "Admin@123456"
$TenantId = "22222222-2222-2222-2222-222222222222"

# Helper for API calls
function Invoke-ApiCall {
    param(
        [string]$Endpoint,
        [string]$Method = "GET",
        [hashtable]$Body = $null,
        [string]$Token = $null,
        [hashtable]$CustomHeaders = $null
    )
    
    $headers = @{"Content-Type" = "application/json; charset=utf-8"}
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    if ($CustomHeaders) {
        foreach ($key in $CustomHeaders.Keys) {
            $headers[$key] = $CustomHeaders[$key]
        }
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
        
        $rawBody = ""
        if ($_.Exception.Response) {
            $responseStream = $_.Exception.Response.GetResponseStream()
            if ($responseStream) {
                $reader = New-Object System.IO.StreamReader($responseStream)
                $rawBody = $reader.ReadToEnd()
                try {
                    $errorDetails = $rawBody | ConvertFrom-Json
                    return @{ Success = $false; Error = $errorDetails; StatusCode = $statusCode; RawBody = $rawBody }
                } catch {
                    return @{ Success = $false; Error = @{ message = $rawBody }; StatusCode = $statusCode; RawBody = $rawBody }
                }
            }
        }
        return @{ Success = $false; Error = @{ message = $errorMessage }; StatusCode = $statusCode; RawBody = $errorMessage }
    }
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "   Fase 9.2 - HOMOLOGACAO OPERACIONAL DA SPRINT 1          " -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# Step 1: Login
Write-Host "`n[Passo 0] Efetuando login do operador..." -ForegroundColor Yellow
$loginResult = Invoke-ApiCall -Endpoint "/auth/login" -Method POST -Body @{
    email = $AdminEmail
    password = $AdminPassword
}
if (-not $loginResult.Success) {
    Write-Host "X Falha no login. Verifique se o backend esta rodando no porto 7000." -ForegroundColor Red
    exit 1
}
$token = $loginResult.Response.data.accessToken
$userId = [string]$loginResult.Response.data.user.id
Write-Host "ok Login efetuado com sucesso!" -ForegroundColor Green

# Create a clean branch for homologation to isolate tests and avoid cash closed validation errors due to active sales.
Write-Host "`n[Setup] Criando filial limpa para homologacao..." -ForegroundColor Yellow
$branchCode = "HOMOL-" + [Guid]::NewGuid().ToString().Substring(0,8).ToUpper()
$newBranchRes = Invoke-ApiCall -Endpoint "/branches" -Method POST -Token $token -Body @{
    name = "Filial Homologacao Clean"
    code = $branchCode
    address = "{}"
}

if (-not $newBranchRes.Success) {
    Write-Host "X Falha ao criar filial limpa: $($newBranchRes.RawBody)" -ForegroundColor Red
    exit 1
}

$branchId = [string]$newBranchRes.Response.id
Write-Host "ok Filial limpa criada com sucesso. ID: $branchId, Codigo: $branchCode" -ForegroundColor Green

# --- VALIDATION TEST 1: Receive installment without open cash session ---
Write-Host "`n[Teste 1] Tentando realizar baixa de recebivel SEM caixa aberto..." -ForegroundColor Yellow
$customerRes = Invoke-ApiCall -Endpoint "/api/customers" -Method POST -Token $token -Body @{
    name = "Cliente Teste Sem Caixa"
}
if (-not $customerRes.Success) {
    Write-Host "X Falha ao criar cliente: $($customerRes.RawBody)" -ForegroundColor Red
    exit 1
}
$customerId = [string]$customerRes.Response
Write-Host "  Cliente criado: $customerId" -ForegroundColor DarkGray

$receivableRes = Invoke-ApiCall -Endpoint "/api/financial/receivables" -Method POST -Token $token -Body @{
    branchId = $branchId
    customerId = $customerId
    description = "Parcela Sem Caixa"
    amount = 50.00
    dueDate = "2026-06-30"
    status = "open"
    paymentMethod = "boleto"
}
if (-not $receivableRes.Success) {
    Write-Host "X Falha ao criar recebivel: $($receivableRes.RawBody)" -ForegroundColor Red
    exit 1
}
$dummyRecId = [string]$receivableRes.Response.id
Write-Host "  Recebivel criado: $dummyRecId" -ForegroundColor DarkGray

$customHeaders = @{
    "X-Idempotency-Key" = [Guid]::NewGuid().ToString()
    "X-Tenant-Id" = $TenantId
    "X-Branch-Id" = $branchId
}
$payWithoutCashRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/pay-batch" -Method POST -Token $token -CustomHeaders $customHeaders -Body @{
    branchId = $branchId
    customerId = $customerId
    amountPaid = 50.00
    paymentMethod = "dinheiro"
    notes = "Tentativa de baixa sem caixa"
    selectedReceivableIds = @($dummyRecId)
    cashSessionId = [Guid]::NewGuid().ToString()
    allocationMode = "fifo"
    discountAmount = 0.00
    interestAmount = 0.00
}

if (-not $payWithoutCashRes.Success -and $payWithoutCashRes.StatusCode -eq 400 -and $payWithoutCashRes.RawBody -match "caixa aberto|caixa ativo") {
    Write-Host "ok TESTE PASSOU: O sistema bloqueou a baixa com erro 400: `"$($payWithoutCashRes.RawBody)`"" -ForegroundColor Green
} else {
    Write-Host "X TESTE FALHOU: O sistema deveria ter bloqueado a baixa com erro 400 por falta de caixa aberto." -ForegroundColor Red
    Write-Host "   Status recebido: $($payWithoutCashRes.StatusCode). Resposta: $($payWithoutCashRes.RawBody)" -ForegroundColor DarkRed
    exit 1
}


# --- VALIDATION TEST 2: Open cash session ---
Write-Host "`n[Teste 2] Abrindo caixa com R$ 100,00 de fundo de gaveta..." -ForegroundColor Yellow
$openSessionRes = Invoke-ApiCall -Endpoint "/finance/cash-sessions" -Method POST -Token $token -Body @{
    branchId = $branchId
    cashId = "C-HOMOL"
    cashLabel = "Caixa Homologacao"
    operatorUserId = $userId
    operatorName = "Operador Homologacao"
    shift = "morning"
    openedBy = $userId
    openingAmount = 100.00
}

if ($openSessionRes.Success) {
    $cashSessionId = [string]$openSessionRes.Response.id
    Write-Host "ok TESTE PASSOU: Caixa aberto com sucesso!" -ForegroundColor Green
    Write-Host "   CashSessionId: $cashSessionId" -ForegroundColor DarkGray
    Write-Host "   Operador: $($openSessionRes.Response.operatorName)" -ForegroundColor DarkGray
    Write-Host "   Valor de Abertura: R$ $($openSessionRes.Response.openingAmount)" -ForegroundColor DarkGray
} else {
    Write-Host "X TESTE FALHOU: Falha ao abrir o caixa. Erro: $($openSessionRes.RawBody)" -ForegroundColor Red
    exit 1
}


# --- VALIDATION TEST 3: FIFO Batch Payment ---
Write-Host "`n[Teste 3] Criando 3 parcelas de R$ 100,00 e baixando R$ 250,00 em dinheiro (FIFO)..." -ForegroundColor Yellow

$fifoCustomerRes = Invoke-ApiCall -Endpoint "/api/customers" -Method POST -Token $token -Body @{
    name = "Cliente FIFO Otica"
}
if (-not $fifoCustomerRes.Success) {
    Write-Host "X Falha ao criar cliente FIFO: $($fifoCustomerRes.RawBody)" -ForegroundColor Red
    exit 1
}
$fifoCustomerId = [string]$fifoCustomerRes.Response

$dates = @("2026-05-05", "2026-05-06", "2026-05-07")
$receivableIds = @()

for ($i = 0; $i -lt 3; $i++) {
    $rDate = $dates[$i]
    $rRes = Invoke-ApiCall -Endpoint "/api/financial/receivables" -Method POST -Token $token -Body @{
        branchId = $branchId
        customerId = $fifoCustomerId
        description = "Parcela $($i+1) - Vencimento $rDate"
        amount = 100.00
        dueDate = $rDate
        status = "open"
        paymentMethod = "boleto"
        installmentNumber = ($i+1)
        totalInstallments = 3
    }
    $receivableIds += [string]$rRes.Response.id
    Write-Host "  Parcela $($i+1) criada: ID=$($rRes.Response.id) Vencimento=$rDate" -ForegroundColor DarkGray
}

$idempotencyKey3 = [Guid]::NewGuid().ToString()
$customHeaders3 = @{
    "X-Idempotency-Key" = $idempotencyKey3
    "X-Tenant-Id" = $TenantId
    "X-Branch-Id" = $branchId
}

$payBatchRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/pay-batch" -Method POST -Token $token -CustomHeaders $customHeaders3 -Body @{
    branchId = $branchId
    customerId = $fifoCustomerId
    amountPaid = 250.00
    paymentMethod = "dinheiro"
    notes = "Recebimento FIFO Dinheiro"
    selectedReceivableIds = $receivableIds
    cashSessionId = $cashSessionId
    allocationMode = "fifo"
    discountAmount = 0.00
    interestAmount = 0.00
}

if ($payBatchRes.Success) {
    Write-Host "ok TESTE PASSOU: Baixa em lote efetuada!" -ForegroundColor Green
    $paymentId = [string]$payBatchRes.Response.paymentId
    
    $allocations = $payBatchRes.Response.allocations
    Write-Host "   PaymentId gerado: $paymentId" -ForegroundColor DarkGray
    Write-Host "   Alocacoes efetuadas:" -ForegroundColor DarkGray
    foreach ($a in $allocations) {
        Write-Host "     Parcela: $($a.receivableId) | Alocado: R$ $($a.allocatedAmount) | Restante: R$ $($a.newRemainingAmount) | Status: $($a.status)" -ForegroundColor DarkGray
    }
    
    if ($allocations[0].allocatedAmount -eq 100 -and $allocations[0].newRemainingAmount -eq 0 -and $allocations[0].status -eq "paid") {
        Write-Host "     -> Parcela 1 correta: 100% quitada (Alocado 100, Resta 0)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 1 incorreta!" -ForegroundColor Red
        exit 1
    }
    if ($allocations[1].allocatedAmount -eq 100 -and $allocations[1].newRemainingAmount -eq 0 -and $allocations[1].status -eq "paid") {
        Write-Host "     -> Parcela 2 correta: 100% quitada (Alocado 100, Resta 0)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 2 incorreta!" -ForegroundColor Red
        exit 1
    }
    if ($allocations[2].allocatedAmount -eq 50 -and $allocations[2].newRemainingAmount -eq 50 -and $allocations[2].status -eq "open") {
        Write-Host "     -> Parcela 3 correta: Parcialmente quitada (Alocado 50, Resta 50, Status open)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 3 incorreta!" -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "X TESTE FALHOU: Falha ao realizar baixa FIFO. Erro: $($payBatchRes.RawBody)" -ForegroundColor Red
    exit 1
}


# --- VALIDATION TEST 4: Pix Payment (Electronic) ---
Write-Host "`n[Teste 4] Baixando a parcela restante (R$ 50,00) via Pix..." -ForegroundColor Yellow

$idempotencyKey4 = [Guid]::NewGuid().ToString()
$customHeaders4 = @{
    "X-Idempotency-Key" = $idempotencyKey4
    "X-Tenant-Id" = $TenantId
    "X-Branch-Id" = $branchId
}

$payPixRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/pay-batch" -Method POST -Token $token -CustomHeaders $customHeaders4 -Body @{
    branchId = $branchId
    customerId = $fifoCustomerId
    amountPaid = 50.00
    paymentMethod = "pix"
    notes = "Liquidacao da Parcela 3 via Pix"
    selectedReceivableIds = @([string]$receivableIds[2])
    cashSessionId = $cashSessionId
    allocationMode = "fifo"
    discountAmount = 0.00
    interestAmount = 0.00
}

if ($payPixRes.Success) {
    $pixPaymentId = [string]$payPixRes.Response.paymentId
    Write-Host "ok TESTE PASSOU: Baixa via Pix efetuada com sucesso!" -ForegroundColor Green
    Write-Host "   PaymentId gerado: $pixPaymentId" -ForegroundColor DarkGray
    Write-Host "   Categoria do Movimento de Caixa: $($payPixRes.Response.cashMovementCategory) (Esperado: electronic)" -ForegroundColor DarkGray
    
    if ($payPixRes.Response.cashMovementCategory -eq "electronic") {
        Write-Host "     -> Categoria correta: Pix mapeado como 'electronic'!" -ForegroundColor Green
    } else {
        Write-Host "     -> X Categoria incorreta: deveria ser 'electronic'." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "X TESTE FALHOU: Falha ao pagar via Pix. Erro: $($payPixRes.RawBody)" -ForegroundColor Red
    exit 1
}


# --- VALIDATION TEST 5: Idempotency Duplication Check (Same Payload) ---
Write-Host "`n[Teste 5] Simulando duplo clique: reenviando requisicao Pix com a mesma chave..." -ForegroundColor Yellow

$payPixDuplicateRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/pay-batch" -Method POST -Token $token -CustomHeaders $customHeaders4 -Body @{
    branchId = $branchId
    customerId = $fifoCustomerId
    amountPaid = 50.00
    paymentMethod = "pix"
    notes = "Liquidacao da Parcela 3 via Pix"
    selectedReceivableIds = @([string]$receivableIds[2])
    cashSessionId = $cashSessionId
    allocationMode = "fifo"
    discountAmount = 0.00
    interestAmount = 0.00
}

if ($payPixDuplicateRes.Success -and $payPixDuplicateRes.Response.paymentId -eq $pixPaymentId) {
    Write-Host "ok TESTE PASSOU: Idempotencia bloqueou reprocessamento e retornou a resposta original (HTTP 200)!" -ForegroundColor Green
    Write-Host "   Original PaymentId: $pixPaymentId" -ForegroundColor DarkGray
    Write-Host "   Returned PaymentId: $($payPixDuplicateRes.Response.paymentId)" -ForegroundColor DarkGray
} else {
    Write-Host "X TESTE FALHOU: O sistema deveria ter retornado a resposta original." -ForegroundColor Red
    Write-Host "   Status: $($payPixDuplicateRes.StatusCode) - Erro: $($payPixDuplicateRes.RawBody)" -ForegroundColor DarkRed
    exit 1
}


# --- VALIDATION TEST 6: Idempotency Payload Alteration Check (Different Payload) ---
Write-Host "`n[Teste 6] Simulando reuso da mesma chave de idempotencia com payload diferente..." -ForegroundColor Yellow

$payPixModifiedRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/pay-batch" -Method POST -Token $token -CustomHeaders $customHeaders4 -Body @{
    branchId = $branchId
    customerId = $fifoCustomerId
    amountPaid = 60.00
    paymentMethod = "pix"
    notes = "Liquidacao da Parcela 3 via Pix"
    selectedReceivableIds = @([string]$receivableIds[2])
    cashSessionId = $cashSessionId
    allocationMode = "fifo"
    discountAmount = 0.00
    interestAmount = 0.00
}

if (-not $payPixModifiedRes.Success -and $payPixModifiedRes.StatusCode -eq 409) {
    Write-Host "ok TESTE PASSOU: O sistema rejeitou a requisicao com 409 Conflict: `"$($payPixModifiedRes.RawBody)`"" -ForegroundColor Green
} else {
    Write-Host "X TESTE FALHOU: O sistema deveria ter rejeitado com 409 Conflict. Status: $($payPixModifiedRes.StatusCode) - Erro: $($payPixModifiedRes.RawBody)" -ForegroundColor Red
    exit 1
}


# --- VALIDATION TEST 7: Reversals (Estorno Nao-Destrutivo) ---
Write-Host "`n[Teste 7] Estornando o pagamento de R$ 250,00 em dinheiro..." -ForegroundColor Yellow

$idempotencyKey7 = [Guid]::NewGuid().ToString()
$customHeaders7 = @{
    "X-Idempotency-Key" = $idempotencyKey7
    "X-Tenant-Id" = $TenantId
    "X-Branch-Id" = $branchId
}

$reverseRes = Invoke-ApiCall -Endpoint "/api/financial/receivables/payments/$paymentId/reverse" -Method POST -Token $token -CustomHeaders $customHeaders7 -Body @{
    reason = "Cliente solicitou cancelamento do lancamento manual"
    authorizedById = $userId
}

if ($reverseRes.Success) {
    Write-Host "ok TESTE PASSOU: Estorno efetuado com sucesso!" -ForegroundColor Green
    Write-Host "   ReversalId: $($reverseRes.Response.reversalId)" -ForegroundColor DarkGray
    Write-Host "   Valor Estornado: R$ $($reverseRes.Response.amountReversed)" -ForegroundColor DarkGray
    
    Write-Host "   Verificando parcelas restauradas no contas a receber..." -ForegroundColor DarkGray
    $receivablesResultFinal = Invoke-ApiCall -Endpoint "/api/financial/receivables?branchId=$branchId" -Method GET -Token $token
    
    $rec1 = $receivablesResultFinal.Response.items | Where-Object { $_.id -eq $receivableIds[0] }
    $rec2 = $receivablesResultFinal.Response.items | Where-Object { $_.id -eq $receivableIds[1] }
    $rec3 = $receivablesResultFinal.Response.items | Where-Object { $_.id -eq $receivableIds[2] }

    if ($rec1.status -eq "open" -and $rec1.remainingAmount -eq 100) {
        Write-Host "     -> Parcela 1 restaurada com sucesso! (Status: open, Saldo: 100)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 1 NAO foi restaurada! Status=$($rec1.status) Saldo=$($rec1.remainingAmount)" -ForegroundColor Red
        exit 1
    }

    if ($rec2.status -eq "open" -and $rec2.remainingAmount -eq 100) {
        Write-Host "     -> Parcela 2 restaurada com sucesso! (Status: open, Saldo: 100)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 2 NAO foi restaurada! Status=$($rec2.status) Saldo=$($rec2.remainingAmount)" -ForegroundColor Red
        exit 1
    }

    if ($rec3.status -eq "open" -and $rec3.remainingAmount -eq 50) {
        Write-Host "     -> Parcela 3 restaurada com sucesso! (Status: open, Saldo: 50)" -ForegroundColor Green
    } else {
        Write-Host "     -> X Parcela 3 NAO foi restaurada! Status=$($rec3.status) Saldo=$($rec3.remainingAmount)" -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "X TESTE FALHOU: Falha ao executar estorno. Erro: $($reverseRes.RawBody)" -ForegroundColor Red
    exit 1
}


# --- VALIDATION TEST 8: Cash Session Audit and Totals ---
Write-Host "`n[Teste 8] Conferindo extrato de movimentos de caixa e somatorios..." -ForegroundColor Yellow

$sessionDetailsRes = Invoke-ApiCall -Endpoint "/finance/cash-sessions/$cashSessionId" -Method GET -Token $token

if ($sessionDetailsRes.Success) {
    $movements = $sessionDetailsRes.Response.movements
    Write-Host "   Lista de Movimentos da Sessao de Caixa:" -ForegroundColor DarkGray
    
    $totalCash = 0.00
    $totalElectronic = 0.00
    
    foreach ($m in $movements) {
        Write-Host "     Movimento: ID=$($m.id) | Tipo=$($m.type) | Categoria=$($m.category) | Forma=$($m.paymentMethod) | Valor=R$ $($m.amount) | Motivo=$($m.description)" -ForegroundColor DarkGray
        
        if ($m.category -eq "cash") {
            $totalCash += $m.amount
        } elseif ($m.category -eq "electronic") {
            $totalElectronic += $m.amount
        }
    }
    
    Write-Host "   Totais calculados no Caixa:" -ForegroundColor DarkGray
    Write-Host "     Saldo Dinheiro (Gaveta): R$ $totalCash (Esperado: R$ 100.00)" -ForegroundColor DarkGray
    Write-Host "     Saldo Eletronico (Pix/Cartoes): R$ $totalElectronic (Esperado: R$ 50.00)" -ForegroundColor DarkGray
    
    if ($totalCash -eq 100.00 -and $totalElectronic -eq 50.00) {
        Write-Host "ok TESTE PASSOU: Relatorio e separacao de fluxos no caixa estao 100% corretos!" -ForegroundColor Green
    } else {
        Write-Host "X TESTE FALHOU: Totais de caixa divergentes." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "X TESTE FALHOU: Erro ao consultar detalhes do caixa." -ForegroundColor Red
    exit 1
}

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host "  HOMOLOGACAO DA SPRINT 1 CONCLUIDA COM SUCESSO!       " -ForegroundColor Green
Write-Host " Todos os 8 criterios operacionais de balcao passaram.  " -ForegroundColor Green
Write-Host "==========================================================" -ForegroundColor Cyan
