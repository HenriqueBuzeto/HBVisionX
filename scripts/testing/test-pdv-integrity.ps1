# Test: Endpoint de Integridade da Venda
# Objetivo: Validar o endpoint GET /api/admin/runtime/sales/{id}/integrity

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

Write-Host "=== Test: Endpoint de Integridade da Venda ===" -ForegroundColor Cyan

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

# Step 7: Test integrity endpoint
Write-Host "Testing integrity endpoint..."
$integrityResult = Invoke-ApiCall -Endpoint "/admin/runtime/sales/$saleId/integrity" -Method GET -Token $token

if (-not $integrityResult.Success) {
    Write-Host "Integrity endpoint failed: $($integrityResult.Error)" -ForegroundColor Red
    exit 1
}

$integrityResponse = $integrityResult.Response
Write-Host "✅ Integrity endpoint successful" -ForegroundColor Green

# Validate sale data
if ($integrityResponse.sale.status -eq "completed") {
    Write-Host "✅ Sale status: completed" -ForegroundColor Green
} else {
    Write-Host "❌ Sale status: $($integrityResponse.sale.status) (expected: completed)" -ForegroundColor Red
    exit 1
}

# Validate items
if ($integrityResponse.items.Count -gt 0) {
    Write-Host "✅ Items found: $($integrityResponse.items.Count)" -ForegroundColor Green
} else {
    Write-Host "❌ No items found" -ForegroundColor Red
    exit 1
}

# Validate payments
if ($integrityResponse.payments.Count -gt 0) {
    Write-Host "✅ Payments found: $($integrityResponse.payments.Count)" -ForegroundColor Green
} else {
    Write-Host "❌ No payments found" -ForegroundColor Red
    exit 1
}

# Validate stock movements
if ($integrityResponse.stockMovements.Count -gt 0) {
    Write-Host "✅ Stock movements found: $($integrityResponse.stockMovements.Count)" -ForegroundColor Green
} else {
    Write-Host "❌ No stock movements found" -ForegroundColor Red
    exit 1
}

# Validate cash movements
if ($integrityResponse.cashMovements.Count -gt 0) {
    Write-Host "✅ Cash movements found: $($integrityResponse.cashMovements.Count)" -ForegroundColor Green
} else {
    Write-Host "❌ No cash movements found" -ForegroundColor Red
    exit 1
}

# Validate fiscal document
if ($integrityResponse.fiscalDocument -ne $null) {
    Write-Host "✅ Fiscal document found: $($integrityResponse.fiscalDocument.status)" -ForegroundColor Green
} else {
    Write-Host "⚠️ No fiscal document found (may be expected)" -ForegroundColor Yellow
}

# Validate fiscal jobs
if ($integrityResponse.fiscalJobs.Count -gt 0) {
    Write-Host "✅ Fiscal jobs found: $($integrityResponse.fiscalJobs.Count)" -ForegroundColor Green
} else {
    Write-Host "⚠️ No fiscal jobs found (may be expected)" -ForegroundColor Yellow
}

Write-Host "✅ Test: Endpoint de Integridade da Venda - PASS" -ForegroundColor Green

Write-Host "=== Integrity Test Summary ===" -ForegroundColor Cyan
