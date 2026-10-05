# Teste de PDV - Cenários Negativos
# Valida: Pagamento insuficiente, Venda sem caixa aberto, Estoque insuficiente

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

# Test 1: Pagamento insuficiente deve falhar
Write-Host "`n=== Test 1: Pagamento Insuficiente ===" -ForegroundColor Cyan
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

$saleIdInsufficient = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdInsufficient" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 2
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficient/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Adding insufficient payment..." -ForegroundColor Yellow
$totalAmount = $productPrice * 2
$paymentBody = @{
    amount = $totalAmount - 50.00  # Pagamento insuficiente
    method = "cash"
    notes = "Pagamento insuficiente teste"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficient/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Insufficient payment added successfully." -ForegroundColor Green

Write-Host "Attempting to complete sale with insufficient payment..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-INSUFFICIENT-$([guid]::NewGuid())"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficient/complete" -Method POST -Token $token -Body $completeBody

if ($completeResult.Success) {
    Write-Host "❌ Test 1: Pagamento Insuficiente - FAIL (Sale should not complete with insufficient payment)" -ForegroundColor Red
    Write-Host "Sale completed unexpectedly: $($completeResult.Response.id)" -ForegroundColor Red
} else {
    Write-Host "✅ Test 1: Pagamento Insuficiente - PASS (Sale correctly rejected)" -ForegroundColor Green
    Write-Host "Error: $($completeResult.Error)" -ForegroundColor Yellow
}

# Test 2: Venda sem caixa aberto deve falhar
Write-Host "`n=== Test 2: Venda sem Caixa Aberto ===" -ForegroundColor Cyan
Write-Host "Creating sale draft without cash session..." -ForegroundColor Yellow
$draftBody = @{
    branchId = $branchId
    cashSessionId = $null  # Sem caixa aberto
    customerId = $null
    sellerProfileId = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleIdNoCash = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdNoCash" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 1
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdNoCash/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Attempting to add payment without cash session..." -ForegroundColor Yellow
$paymentBody = @{
    amount = $productPrice
    method = "cash"
    notes = "Pagamento sem caixa teste"
    cashSessionId = $null  # Sem caixa
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdNoCash/payments" -Method POST -Token $token -Body $paymentBody

if ($paymentResult.Success) {
    Write-Host "❌ Test 2: Venda sem Caixa Aberto - FAIL (Payment should not be added without cash session)" -ForegroundColor Red
    Write-Host "Payment added unexpectedly: $($paymentResult.Response.id)" -ForegroundColor Red
} else {
    Write-Host "✅ Test 2: Venda sem Caixa Aberto - PASS (Payment correctly rejected)" -ForegroundColor Green
    Write-Host "Error: $($paymentResult.Error)" -ForegroundColor Yellow
}

# Test 3: Estoque insuficiente deve falhar
Write-Host "`n=== Test 3: Estoque Insuficiente ===" -ForegroundColor Cyan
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

$saleIdInsufficientStock = $draftResult.Response.id
Write-Host "Sale draft created: $saleIdInsufficientStock" -ForegroundColor Green

Write-Host "Adding item with insufficient stock..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 1000  # Quantidade muito maior que o estoque disponível
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficientStock/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    Write-Host "✅ Test 3: Estoque Insuficiente - PASS (Item correctly rejected)" -ForegroundColor Green
    Write-Host "Error: $($addItemResult.Error)" -ForegroundColor Yellow
} else {
    Write-Host "Item added successfully (unexpected)." -ForegroundColor Yellow
    
    Write-Host "Adding payment..." -ForegroundColor Yellow
    $paymentBody = @{
        amount = $productPrice * 1000
        method = "cash"
        notes = "Pagamento estoque insuficiente teste"
        cashSessionId = $cashSessionId
        providerRef = $null
    }
    $paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficientStock/payments" -Method POST -Token $token -Body $paymentBody
    
    if (-not $paymentResult.Success) {
        Write-Host "Failed to add payment: $($paymentResult.Error)" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "Payment added successfully." -ForegroundColor Green
    
    Write-Host "Attempting to complete sale with insufficient stock..." -ForegroundColor Yellow
    $completeBody = @{
        saleNumber = $null
        idempotencyKey = "TEST-INSUFFICIENT-STOCK-001"
    }
    $completeResult = Invoke-ApiCall -Endpoint "/sales/$saleIdInsufficientStock/complete" -Method POST -Token $token -Body $completeBody
    
    if ($completeResult.Success) {
        Write-Host "❌ Test 3: Estoque Insuficiente - FAIL (Sale should not complete with insufficient stock)" -ForegroundColor Red
        Write-Host "Sale completed unexpectedly: $($completeResult.Response.id)" -ForegroundColor Red
    } else {
        Write-Host "✅ Test 3: Estoque Insuficiente - PASS (Sale correctly rejected)" -ForegroundColor Green
        Write-Host "Error: $($completeResult.Error)" -ForegroundColor Yellow
    }
}

Write-Host "`n=== Negative Tests Summary ===" -ForegroundColor Cyan
Write-Host "Test 1: Pagamento Insuficiente" -ForegroundColor Yellow
Write-Host "Test 2: Venda sem Caixa Aberto" -ForegroundColor Yellow
Write-Host "Test 3: Estoque Insuficiente" -ForegroundColor Yellow
