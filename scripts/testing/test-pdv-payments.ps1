# Teste de PDV - Cenários de Pagamento
# Valida: PIX, Débito, Crédito, Venda Mista

function Invoke-ApiCall {
    param(
        [string]$Endpoint,
        [string]$Method = "GET",
        [string]$Token,
        [hashtable]$Body = $null
    )
    
    $headers = @{
        Authorization = "Bearer $Token"
        "Content-Type" = "application/json"
    }
    
    $bodyJson = if ($Body) { $Body | ConvertTo-Json -Depth 5 } else { $null }
    
    try {
        if ($Method -eq "GET") {
            $response = Invoke-RestMethod -Method Get -Uri "http://localhost:7000$Endpoint" -Headers $headers
        } else {
            $response = Invoke-RestMethod -Method $Method -Uri "http://localhost:7000$Endpoint" -Body $bodyJson -Headers $headers
        }
        return @{ Success = $true; Response = $response }
    } catch {
        $errorResponse = if ($_.Exception.Response) {
            $stream = $_.Exception.Response.GetResponseStream()
            $reader = New-Object System.IO.StreamReader($stream)
            $reader.ReadToEnd()
        } else {
            $_.Exception.Message
        }
        return @{ Success = $false; Error = $errorResponse }
    }
}

# Step 1: Login
Write-Host "Step 1: Login..." -ForegroundColor Cyan
$loginBody = @{
    email = "admin@hbstudiodev.com"
    password = "hique03@"
}
$loginResult = Invoke-ApiCall -Endpoint "/auth/login" -Method POST -Body $loginBody

if (-not $loginResult.Success) {
    Write-Host "Login failed: $($loginResult.Error)" -ForegroundColor Red
    exit 1
}

$token = $loginResult.Response.data.accessToken
Write-Host "Login successful. Token obtained." -ForegroundColor Green

# Step 2: Seed PDV runtime data
Write-Host "`nStep 2: Seeding PDV runtime data..." -ForegroundColor Cyan
$seedResult = Invoke-ApiCall -Endpoint "/admin/demo/seed-pdv-runtime" -Method POST -Token $token

if (-not $seedResult.Success) {
    Write-Host "Seed failed: $($seedResult.Error)" -ForegroundColor Red
    exit 1
}

$tenantId = $seedResult.Response.data.tenantId
$branchId = $seedResult.Response.data.branchId
$userId = $seedResult.Response.data.userId
$cashSessionId = $seedResult.Response.data.cashSessionId
$productId = $seedResult.Response.data.products[0].productId
$productName = $seedResult.Response.data.products[0].name
$productPrice = $seedResult.Response.data.products[0].unitPrice

Write-Host "PDV runtime data seeded successfully" -ForegroundColor Green
Write-Host "Tenant ID: $tenantId"
Write-Host "Branch ID: $branchId"
Write-Host "User ID: $userId"
Write-Host "Cash Session ID: $cashSessionId"
Write-Host "Product ID: $productId"
Write-Host "Product Name: $productName"
Write-Host "Product Price: $productPrice"

# Test 1: Venda PIX
Write-Host "`n=== Test 1: Venda PIX ===" -ForegroundColor Cyan
Write-Host "Creating sale draft..." -ForegroundColor Yellow
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleIdPix = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdPix" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 2
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdPix/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Adding PIX payment..." -ForegroundColor Yellow
$totalAmount = $productPrice * 2
$paymentBody = @{
    amount = $totalAmount
    method = "pix"
    notes = "Pagamento PIX teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdPix/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add PIX payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "PIX payment added successfully." -ForegroundColor Green

Write-Host "Completing sale..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-PIX-001"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdPix/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $saleIdPix" -ForegroundColor Green
Write-Host "✅ Test 1: Venda PIX - PASS" -ForegroundColor Green

# Test 2: Venda Débito
Write-Host "`n=== Test 2: Venda Débito ===" -ForegroundColor Cyan
Write-Host "Creating sale draft..." -ForegroundColor Yellow
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleIdDebito = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdDebito" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 1
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdDebito/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Adding débito payment..." -ForegroundColor Yellow
$paymentBody = @{
    amount = $productPrice
    method = "card"
    notes = "Pagamento débito teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdDebito/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add débito payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Débito payment added successfully." -ForegroundColor Green

Write-Host "Completing sale..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-DEBITO-001"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdDebito/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $saleIdDebito" -ForegroundColor Green
Write-Host "✅ Test 2: Venda Débito - PASS" -ForegroundColor Green

# Test 3: Venda Crédito
Write-Host "`n=== Test 3: Venda Crédito ===" -ForegroundColor Cyan
Write-Host "Creating sale draft..." -ForegroundColor Yellow
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleIdCredito = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdCredito" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 1
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdCredito/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Adding crédito payment..." -ForegroundColor Yellow
$paymentBody = @{
    amount = $productPrice
    method = "card"
    notes = "Pagamento crédito teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdCredito/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add crédito payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Crédito payment added successfully." -ForegroundColor Green

Write-Host "Completing sale..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-CREDITO-001"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdCredito/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $saleIdCredito" -ForegroundColor Green
Write-Host "✅ Test 3: Venda Crédito - PASS" -ForegroundColor Green

# Test 4: Venda Mista
Write-Host "`n=== Test 4: Venda Mista ===" -ForegroundColor Cyan
Write-Host "Creating sale draft..." -ForegroundColor Yellow
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleIdMista = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdMista" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 3
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdMista/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

$totalAmount = $productPrice * 3

Write-Host "Adding payment 1: dinheiro..." -ForegroundColor Yellow
$paymentBody1 = @{
    amount = 100.00
    method = "cash"
    notes = "Pagamento dinheiro teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult1 = Invoke-ApiCall -Endpoint "/sales/$saleIdMista/payments" -Method POST -Token $token -Body $paymentBody1

if (-not $paymentResult1.Success) {
    Write-Host "Failed to add payment 1: $($paymentResult1.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment 1 added successfully." -ForegroundColor Green

Write-Host "Adding payment 2: PIX..." -ForegroundColor Yellow
$paymentBody2 = @{
    amount = 200.00
    method = "pix"
    notes = "Pagamento PIX teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult2 = Invoke-ApiCall -Endpoint "/sales/$saleIdMista/payments" -Method POST -Token $token -Body $paymentBody2

if (-not $paymentResult2.Success) {
    Write-Host "Failed to add payment 2: $($paymentResult2.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment 2 added successfully." -ForegroundColor Green

Write-Host "Adding payment 3: crédito..." -ForegroundColor Yellow
$remainingAmount = $totalAmount - 100.00 - 200.00
$paymentBody3 = @{
    amount = $remainingAmount
    method = "card"
    notes = "Pagamento crédito teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult3 = Invoke-ApiCall -Endpoint "/sales/$saleIdMista/payments" -Method POST -Token $token -Body $paymentBody3

if (-not $paymentResult3.Success) {
    Write-Host "Failed to add payment 3: $($paymentResult3.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment 3 added successfully." -ForegroundColor Green

Write-Host "Completing sale..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-MISTA-001"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdMista/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $saleIdMista" -ForegroundColor Green
Write-Host "✅ Test 4: Venda Mista - PASS" -ForegroundColor Green

Write-Host "`n=== All Payment Tests Passed ===" -ForegroundColor Green
Write-Host "PIX: $saleIdPix" -ForegroundColor Cyan
Write-Host "Débito: $saleIdDebito" -ForegroundColor Cyan
Write-Host "Crédito: $saleIdCredito" -ForegroundColor Cyan
Write-Host "Mista: $saleIdMista" -ForegroundColor Cyan
