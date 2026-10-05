# Financial Flow Runtime Validation Test Script
# This script executes real runtime tests for the financial integration and endpoints

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@oticasaas.com"
$AdminPassword = "Admin@123456"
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

# Step 1: Login
Write-Host "Step 1: Login..." -ForegroundColor Cyan
$loginResult = Invoke-ApiCall -Endpoint "/auth/login" -Method POST -Body @{
    email = $AdminEmail
    password = $AdminPassword
}

if (-not $loginResult.Success) {
    Write-Host "Login failed. Status: $($loginResult.StatusCode)" -ForegroundColor Red
    exit 1
}

$token = $loginResult.Response.data.accessToken
Write-Host "Login successful. Token obtained." -ForegroundColor Green

# Step 1.5: Ensure basic data is seeded
Write-Host "`nStep 1.5: Ensuring base admin and products are seeded..." -ForegroundColor Cyan
$seedAdmin = Invoke-ApiCall -Endpoint "/admin/demo/seed-admin-only" -Method POST -Token $token
$seedProducts = Invoke-ApiCall -Endpoint "/admin/demo/seed-optical-products" -Method POST -Token $token

# Step 2: Seed PDV runtime data
Write-Host "`nStep 2: Seeding PDV runtime data..." -ForegroundColor Cyan
$seedPdvResult = Invoke-ApiCall -Endpoint "/admin/demo/seed-pdv-runtime" -Method POST -Token $token

if (-not $seedPdvResult.Success) {
    Write-Host "Failed to seed PDV runtime data: $($seedPdvResult.Error)" -ForegroundColor Red
    exit 1
}

$branchId = $seedPdvResult.Response.data.branchId
$cashSessionId = $seedPdvResult.Response.data.cashSessionId
$productId = $seedPdvResult.Response.data.products[0].productId
$productName = $seedPdvResult.Response.data.products[0].name
$productPrice = $seedPdvResult.Response.data.products[0].unitPrice

Write-Host "PDV runtime data seeded successfully." -ForegroundColor Green
Write-Host "  Branch ID: $branchId" -ForegroundColor DarkGray
Write-Host "  Cash Session ID: $cashSessionId" -ForegroundColor DarkGray
Write-Host "  Product ID: $productId" -ForegroundColor DarkGray
Write-Host "  Product Name: $productName" -ForegroundColor DarkGray
Write-Host "  Product Price: $productPrice" -ForegroundColor DarkGray

# Step 3: Create sale draft
Write-Host "`nStep 3: Creating sale draft..." -ForegroundColor Cyan
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
}

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleId = $draftResult.Response.id
Write-Host "Sale draft created: $saleId" -ForegroundColor Green

# Step 4: Add item to sale
Write-Host "`nStep 4: Adding item to sale..." -ForegroundColor Cyan
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleId/items" -Method POST -Token $token -Body @{
    productId = $productId
    description = $productName
    quantity = 1
    unitPrice = $productPrice
    discountSource = $null
    discountRuleId = $null
    discountPercentage = 0
    discountApprovedByUserId = $null
}

if (-not $addItemResult.Success) {
    $errJson = $addItemResult.Error | ConvertTo-Json -Depth 5
    Write-Host "Failed to add item: $errJson" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

# Step 5: Add payment (cash)
Write-Host "`nStep 5: Adding payment (cash)..." -ForegroundColor Cyan
$addPaymentResult = Invoke-ApiCall -Endpoint "/sales/$saleId/payments" -Method POST -Token $token -Body @{
    cashSessionId = $cashSessionId
    method = "cash"
    amount = $productPrice
    providerRef = $null
    notes = $null
}

if (-not $addPaymentResult.Success) {
    Write-Host "Failed to add payment: $($addPaymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment added successfully." -ForegroundColor Green

# Step 6: Complete sale
Write-Host "`nStep 6: Completing sale..." -ForegroundColor Cyan
$idempotencyKey = "TEST-FINANCIAL-IDEMPOTENCY-" + [Guid]::NewGuid().ToString()
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleId/complete" -Method POST -Token $token -Body @{
    saleNumber = $null
    idempotencyKey = $idempotencyKey
}

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully." -ForegroundColor Green

# Step 7: Verify automatically created Financial Receivable
Write-Host "`nStep 7: Verifying automatically created Financial Receivable..." -ForegroundColor Cyan
$receivablesResult = Invoke-ApiCall -Endpoint "/financial/receivables" -Method GET -Token $token

if (-not $receivablesResult.Success) {
    Write-Host "Failed to list receivables: $($receivablesResult.Error)" -ForegroundColor Red
    exit 1
}

$saleReceivable = $null
foreach ($r in $receivablesResult.Response.items) {
    if ($r.saleId -eq $saleId) {
        $saleReceivable = $r
        break
    }
}

if ($null -eq $saleReceivable) {
    Write-Host "❌ Financial Receivable for Sale ID $saleId NOT found." -ForegroundColor Red
    exit 1
}

Write-Host "✅ Financial Receivable for Sale ID $saleId successfully created!" -ForegroundColor Green
Write-Host "  Receivable ID: $($saleReceivable.id)" -ForegroundColor DarkGray
Write-Host "  Amount: $($saleReceivable.amount) (Expected: $productPrice)" -ForegroundColor DarkGray
Write-Host "  Status: $($saleReceivable.status) (Expected: paid)" -ForegroundColor DarkGray
Write-Host "  Payment Method: $($saleReceivable.paymentMethod) (Expected: cash)" -ForegroundColor DarkGray
Write-Host "  Origin Type: $($saleReceivable.originType) (Expected: Sale)" -ForegroundColor DarkGray

# Step 8: Cancel sale
Write-Host "`nStep 8: Cancelling sale..." -ForegroundColor Cyan
$cancelResult = Invoke-ApiCall -Endpoint "/sales/$saleId/cancel" -Method POST -Token $token -Body @{
    reason = "Test cancel to check financial reversal"
}

if (-not $cancelResult.Success) {
    Write-Host "Failed to cancel sale: $($cancelResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale cancelled successfully." -ForegroundColor Green

# Step 9: Verify Financial Receivable status is canceled
Write-Host "`nStep 9: Verifying Financial Receivable status..." -ForegroundColor Cyan
$receivablesResult2 = Invoke-ApiCall -Endpoint "/financial/receivables" -Method GET -Token $token
$saleReceivable2 = $null
foreach ($r in $receivablesResult2.Response.items) {
    if ($r.saleId -eq $saleId) {
        $saleReceivable2 = $r
        break
    }
}

if ($saleReceivable2.status -eq "canceled") {
    Write-Host "✅ Financial Receivable correctly marked as CANCELED!" -ForegroundColor Green
} else {
    Write-Host "❌ Financial Receivable NOT marked as CANCELED: $($saleReceivable2.status)" -ForegroundColor Red
    exit 1
}

# Step 10: Create manual Financial Receivable & Liquidate/Pay it
Write-Host "`nStep 10: Creating manual Financial Receivable & Liquidating..." -ForegroundColor Cyan
$createReceivableResult = Invoke-ApiCall -Endpoint "/financial/receivables" -Method POST -Token $token -Body @{
    branchId = $branchId
    customerId = $null
    description = "Recebível Manual de Teste"
    amount = 150.00
    dueDate = (Get-Date).AddDays(15).ToString("yyyy-MM-dd")
    status = "open"
    paymentMethod = "boleto"
}

if (-not $createReceivableResult.Success) {
    Write-Host "Failed to create manual receivable: $($createReceivableResult.Error)" -ForegroundColor Red
    exit 1
}

$manualRecId = $createReceivableResult.Response.id
Write-Host "Manual Receivable created: $manualRecId" -ForegroundColor Green

$payReceivableResult = Invoke-ApiCall -Endpoint "/financial/receivables/$manualRecId/pay" -Method POST -Token $token -Body @{
    paidDate = (Get-Date).ToString("yyyy-MM-dd")
    paymentMethod = "pix"
}

if (-not $payReceivableResult.Success) {
    Write-Host "Failed to pay manual receivable: $($payReceivableResult.Error)" -ForegroundColor Red
    exit 1
}

if ($payReceivableResult.Response.status -eq "paid" -and $payReceivableResult.Response.paidAmount -eq 150.00) {
    Write-Host "✅ Manual Receivable paid and liquidated successfully!" -ForegroundColor Green
} else {
    Write-Host "❌ Manual Receivable liquidation failed." -ForegroundColor Red
    exit 1
}

# Step 11: Create manual Financial Payable & Pay it
Write-Host "`nStep 11: Creating manual Financial Payable & Liquidating..." -ForegroundColor Cyan
$createPayableResult = Invoke-ApiCall -Endpoint "/financial/payables" -Method POST -Token $token -Body @{
    branchId = $branchId
    supplierId = $null
    description = "Conta a Pagar de Teste"
    amount = 89.90
    dueDate = (Get-Date).AddDays(5).ToString("yyyy-MM-dd")
    status = "open"
}

if (-not $createPayableResult.Success) {
    Write-Host "Failed to create manual payable: $($createPayableResult.Error)" -ForegroundColor Red
    exit 1
}

$payableId = $createPayableResult.Response.id
Write-Host "Manual Payable created: $payableId" -ForegroundColor Green

$payPayableResult = Invoke-ApiCall -Endpoint "/financial/payables/$payableId/pay" -Method POST -Token $token -Body @{
    paidDate = (Get-Date).ToString("yyyy-MM-dd")
}

if (-not $payPayableResult.Success) {
    Write-Host "Failed to pay manual payable: $($payPayableResult.Error)" -ForegroundColor Red
    exit 1
}

if ($payPayableResult.Response.status -eq "paid") {
    Write-Host "✅ Manual Payable paid and liquidated successfully!" -ForegroundColor Green
} else {
    Write-Host "❌ Manual Payable liquidation failed." -ForegroundColor Red
    exit 1
}

# Step 12: Supplier CRUD
Write-Host "`nStep 12: Supplier CRUD..." -ForegroundColor Cyan
$createSupplierResult = Invoke-ApiCall -Endpoint "/financial/suppliers" -Method POST -Token $token -Body @{
    name = "Fornecedor de Lentes Teste Ltda"
    document = "12.345.678/0001-90"
    contact = '{"email":"contato@lentes.com"}'
    address = '{"street":"Av Principal","number":"100","city":"Sao Paulo","state":"SP"}'
    notes = "Observacoes do fornecedor"
}

if (-not $createSupplierResult.Success) {
    Write-Host "Failed to create supplier: $($createSupplierResult.Error)" -ForegroundColor Red
    exit 1
}

$supplierId = $createSupplierResult.Response.id
Write-Host "Supplier created: $supplierId" -ForegroundColor Green

$suppliersListResult = Invoke-ApiCall -Endpoint "/financial/suppliers" -Method GET -Token $token
$foundSupplier = $false
foreach ($s in $suppliersListResult.Response.items) {
    if ($s.id -eq $supplierId) {
        $foundSupplier = $true
        break
    }
}

if ($foundSupplier) {
    Write-Host "✅ Supplier successfully listed in GET /financial/suppliers!" -ForegroundColor Green
} else {
    Write-Host "❌ Supplier NOT found in list." -ForegroundColor Red
    exit 1
}

# Step 13: Cash Flow and Dashboard KPIs check
Write-Host "`nStep 13: Checking Cash Flow & Dashboard KPIs..." -ForegroundColor Cyan
$cashFlowResult = Invoke-ApiCall -Endpoint "/financial/cash-flow" -Method GET -Token $token
$kpisResult = Invoke-ApiCall -Endpoint "/financial/dashboard/kpis" -Method GET -Token $token

if ($cashFlowResult.Success -and $kpisResult.Success) {
    Write-Host "✅ Cash Flow and KPIs endpoints are working!" -ForegroundColor Green
    Write-Host "  Dashboard receivedToday: $($kpisResult.Response.receivedToday)" -ForegroundColor DarkGray
    Write-Host "  Dashboard delinquencyRate: $($kpisResult.Response.delinquencyRate)" -ForegroundColor DarkGray
    Write-Host "  Dashboard activeCashSessionBalance: $($kpisResult.Response.activeCashSessionBalance)" -ForegroundColor DarkGray
} else {
    Write-Host "❌ Failed to query Cash Flow or KPIs." -ForegroundColor Red
    exit 1
}

Write-Host "`n===============================================" -ForegroundColor Cyan
Write-Host "🎉 ALL OPERATIONAL FINANCIAL TESTS PASSED GREEN!" -ForegroundColor Green
Write-Host "===============================================" -ForegroundColor Cyan
