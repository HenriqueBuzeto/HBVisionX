# Teste de PDV - Cancelamento de Venda
# Valida: Cancelamento de venda completed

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
    email = "admin@oticasaas.com"
    password = "Admin@123456"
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

# Test: Cancelamento de venda completed
Write-Host "`n=== Test: Cancelamento de Venda Completed ===" -ForegroundColor Cyan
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

$saleId = $draftResult.Response.id
Write-Host "Sale draft created: $saleId" -ForegroundColor Green

Write-Host "Adding item to sale..." -ForegroundColor Yellow
$addItemBody = @{
    ProductId = $productId
    Description = $productName
    Quantity = 1
    UnitPrice = $productPrice
    DiscountPercentage = 0
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleId/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

Write-Host "Adding payment..." -ForegroundColor Yellow
$paymentBody = @{
    amount = $productPrice
    method = "cash"
    notes = "Pagamento teste cancelamento"
    cashSessionId = $cashSessionId
    providerRef = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleId/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment added successfully." -ForegroundColor Green

Write-Host "Completing sale..." -ForegroundColor Yellow
$completeBody = @{
    saleNumber = $null
    idempotencyKey = "TEST-CANCEL-$([guid]::NewGuid())"
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleId/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Complete failed: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $($completeResult.Response.id)" -ForegroundColor Green

Write-Host "Attempting to cancel completed sale..." -ForegroundColor Yellow
$cancelBody = @{
    reason = "Teste de cancelamento"
}
$cancelResult = Invoke-ApiCall -Endpoint "/sales/$saleId/cancel" -Method POST -Token $token -Body $cancelBody

if ($cancelResult.Success) {
    Write-Host "✅ Test: Cancelamento de Venda Completed - PASS (Sale cancelled successfully)" -ForegroundColor Green
    Write-Host "Sale cancelled: $($cancelResult.Response.id)" -ForegroundColor Green
} else {
    Write-Host "❌ Test: Cancelamento de Venda Completed - FAIL (Cancel failed)" -ForegroundColor Red
    Write-Host "Error: $($cancelResult.Error)" -ForegroundColor Yellow
}

Write-Host "`n=== Cancel Test Summary ===" -ForegroundColor Cyan
Write-Host "Test: Cancelamento de Venda Completed" -ForegroundColor Yellow
