# Test: Cancelamento Duplicado
# Objetivo: Validar que não é possível cancelar uma venda que já foi cancelada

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

$ErrorActionPreference = "Stop"

Write-Host "=== Test: Cancelamento Duplicado ===" -ForegroundColor Cyan

# Step 1: Login
Write-Host "Step 1: Login..."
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

# Step 2: Seeding PDV runtime data
Write-Host "Step 2: Seeding PDV runtime data..."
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

Write-Host "Tenant ID: $tenantId"
Write-Host "Branch ID: $branchId"
Write-Host "User ID: $userId"
Write-Host "Cash Session ID: $cashSessionId"
Write-Host "Product ID: $productId"
Write-Host "Product Name: $productName"

# Step 3: Creating sale draft
Write-Host "Creating sale draft..."
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
    notes = $null
}
$draftResult = Invoke-ApiCall -Endpoint "/sales/draft" -Method POST -Token $token -Body $draftBody

if (-not $draftResult.Success) {
    Write-Host "Failed to create sale draft: $($draftResult.Error)" -ForegroundColor Red
    exit 1
}

$saleId = $draftResult.Response.id
Write-Host "Sale draft created: $saleId"

# Step 4: Adding item to sale
Write-Host "Adding item to sale..."
$addItemBody = @{
    productId = $productId
    description = $productName
    quantity = 2
    unitPrice = 199.90
    discountSource = $null
    discountRuleId = $null
    discountPercentage = 0
    discountApprovedByUserId = $null
}
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleId/items" -Method POST -Token $token -Body $addItemBody

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully."

# Step 5: Adding payment
Write-Host "Adding payment..."
$paymentBody = @{
    cashSessionId = $cashSessionId
    method = "pix"
    amount = 399.80
    providerRef = $null
    notes = $null
}
$paymentResult = Invoke-ApiCall -Endpoint "/sales/$saleId/payments" -Method POST -Token $token -Body $paymentBody

if (-not $paymentResult.Success) {
    Write-Host "Failed to add payment: $($paymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment added successfully."

# Step 6: Completing sale
Write-Host "Completing sale..."
$completeBody = @{
    saleNumber = $null
    idempotencyKey = [Guid]::NewGuid().ToString()
}
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleId/complete" -Method POST -Token $token -Body $completeBody

if (-not $completeResult.Success) {
    Write-Host "Complete failed: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $saleId"

# Step 7: First cancel
Write-Host "Attempting first cancel..."
$cancelBody = @{
    reason = "Cancelamento teste"
}
$firstCancelResult = Invoke-ApiCall -Endpoint "/sales/$saleId/cancel" -Method POST -Token $token -Body $cancelBody

if (-not $firstCancelResult.Success) {
    Write-Host "❌ First cancel failed: $($firstCancelResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "✅ First cancel successful" -ForegroundColor Green

# Step 8: Second cancel (should fail)
Write-Host "Attempting second cancel (should fail)..."
$secondCancelBody = @{
    reason = "Cancelamento teste duplicado"
}
$secondCancelResult = Invoke-ApiCall -Endpoint "/sales/$saleId/cancel" -Method POST -Token $token -Body $secondCancelBody

if ($secondCancelResult.Success) {
    Write-Host "❌ Test: Cancelamento Duplicado - FAIL (Second cancel should have failed)" -ForegroundColor Red
    exit 1
}

$errorText = $secondCancelResult.Error
if ($errorText.Contains("cancelada")) {
    Write-Host "✅ Test: Cancelamento Duplicado - PASS (Second cancel failed as expected)" -ForegroundColor Green
} else {
    Write-Host "❌ Test: Cancelamento Duplicado - FAIL (Wrong error message: $errorText)" -ForegroundColor Red
    exit 1
}

Write-Host "=== Cancel Duplicate Test Summary ===" -ForegroundColor Cyan
