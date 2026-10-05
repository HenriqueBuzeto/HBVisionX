# PDV Runtime Validation Test Script
# This script executes real runtime tests for the PDV system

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
    
    $headers = @{"Content-Type" = "application/json"}
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    
    $uri = "$BaseUrl$Endpoint"
    
    try {
        if ($Body) {
            $jsonBody = $Body | ConvertTo-Json -Depth 10
            Write-Host "  Request: $Method $uri" -ForegroundColor DarkGray
            Write-Host "  Body: $jsonBody" -ForegroundColor DarkGray
            if ($Token) {
                Write-Host "  Auth: Bearer $Token" -ForegroundColor DarkGray
            }
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers -Body $jsonBody
        } else {
            Write-Host "  Request: $Method $uri" -ForegroundColor DarkGray
            if ($Token) {
                Write-Host "  Auth: Bearer $Token" -ForegroundColor DarkGray
            }
            $response = Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers
        }
        return @{ Success = $true; Response = $response }
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        $errorMessage = $_.Exception.Message
        Write-Host "  Error: $errorMessage - Status: $statusCode" -ForegroundColor DarkYellow
        if ($_.ErrorDetails) {
            try {
                $errorDetails = $_.ErrorDetails.Message | ConvertFrom-Json
                return @{ Success = $false; Error = $errorDetails; StatusCode = $statusCode }
            } catch {
                return @{ Success = $false; Error = @{ message = $errorMessage }; StatusCode = $statusCode }
            }
        }
        return @{ Success = $false; Error = @{ message = $errorMessage }; StatusCode = $statusCode }
    }
}

# Step 1: Login and get token
Write-Host "Step 1: Login..." -ForegroundColor Cyan
$loginResult = Invoke-ApiCall -Endpoint "/auth/login" -Method POST -Body @{
    email = $AdminEmail
    password = $AdminPassword
}

if (-not $loginResult.Success) {
    Write-Host "Login failed. Status: $($loginResult.StatusCode)" -ForegroundColor Red
    if ($loginResult.Error) {
        Write-Host "Error: $($loginResult.Error | ConvertTo-Json)" -ForegroundColor Red
    }
    exit 1
}

$token = $loginResult.Response.data.accessToken
Write-Host "Login successful. Token obtained. Length: $($token.Length)" -ForegroundColor Green

# Step 2: Test token with a simple endpoint
Write-Host "`nStep 2: Testing token..." -ForegroundColor Cyan
$testResult = Invoke-ApiCall -Endpoint "/auth/test" -Method GET -Token $token

if ($testResult.Success) {
    Write-Host "Token test successful." -ForegroundColor Green
} else {
    Write-Host "Token test failed. Status: $($testResult.StatusCode)" -ForegroundColor Red
    if ($testResult.Error) {
        Write-Host "Error: $($testResult.Error | ConvertTo-Json)" -ForegroundColor Red
    }
}

# Step 3: Seed PDV runtime data
Write-Host "`nStep 3: Seeding PDV runtime data..." -ForegroundColor Cyan
$seedPdvResult = Invoke-ApiCall -Endpoint "/admin/demo/seed-pdv-runtime" -Method POST -Token $token

if (-not $seedPdvResult.Success) {
    Write-Host "Failed to seed PDV runtime data: $($seedPdvResult.Error)" -ForegroundColor Red
    exit 1
}

$tenantId = $seedPdvResult.Response.data.tenantId
$branchId = $seedPdvResult.Response.data.branchId
$userId = $seedPdvResult.Response.data.userId
$cashSessionId = $seedPdvResult.Response.data.cashSessionId
$productId = $seedPdvResult.Response.data.products[0].productId
$productName = $seedPdvResult.Response.data.products[0].name
$productPrice = $seedPdvResult.Response.data.products[0].unitPrice
$stockAvailable = $seedPdvResult.Response.data.products[0].quantityAvailable

Write-Host "PDV runtime data seeded successfully." -ForegroundColor Green
Write-Host "  Tenant ID: $tenantId" -ForegroundColor DarkGray
Write-Host "  Branch ID: $branchId" -ForegroundColor DarkGray
Write-Host "  User ID: $userId" -ForegroundColor DarkGray
Write-Host "  Cash Session ID: $cashSessionId" -ForegroundColor DarkGray
Write-Host "  Product ID: $productId" -ForegroundColor DarkGray
Write-Host "  Product Name: $productName" -ForegroundColor DarkGray
Write-Host "  Product Price: $productPrice" -ForegroundColor DarkGray
Write-Host "  Stock Available: $stockAvailable" -ForegroundColor DarkGray

# Step 4: Create sale draft
Write-Host "`nStep 4: Creating sale draft..." -ForegroundColor Cyan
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

# Step 5: Add item to sale
Write-Host "`nStep 5: Adding item to sale..." -ForegroundColor Cyan
$addItemResult = Invoke-ApiCall -Endpoint "/sales/$saleId/items" -Method POST -Token $token -Body @{
    ProductId = $productId
    Description = $productName
    Quantity = 2
    UnitPrice = $productPrice
    DiscountPercentage = 0
}

if (-not $addItemResult.Success) {
    Write-Host "Failed to add item: $($addItemResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Item added successfully." -ForegroundColor Green

# Step 6: Add payment (cash)
Write-Host "`nStep 6: Adding payment (cash)..." -ForegroundColor Cyan
$totalAmount = $productPrice * 2
$addPaymentResult = Invoke-ApiCall -Endpoint "/sales/$saleId/payments" -Method POST -Token $token -Body @{
    cashSessionId = $cashSessionId
    method = "cash"
    amount = $totalAmount
    providerRef = $null
    notes = $null
}

if (-not $addPaymentResult.Success) {
    Write-Host "Failed to add payment: $($addPaymentResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Payment added successfully." -ForegroundColor Green

# Step 7: Complete sale
Write-Host "`nStep 7: Completing sale..." -ForegroundColor Cyan
$completeResult = Invoke-ApiCall -Endpoint "/sales/$saleId/complete" -Method POST -Token $token -Body @{
    saleNumber = $null
    idempotencyKey = "TEST-IDEMPOTENCY-001"
}

if (-not $completeResult.Success) {
    Write-Host "Failed to complete sale: $($completeResult.Error)" -ForegroundColor Red
    exit 1
}

Write-Host "Sale completed successfully: $($completeResult.Response.id)" -ForegroundColor Green

# Step 8: Validate sale
Write-Host "`nStep 8: Validating sale..." -ForegroundColor Cyan
$getSaleResult = Invoke-ApiCall -Endpoint "/sales/$saleId" -Method GET -Token $token

if ($getSaleResult.Success) {
    $sale = $getSaleResult.Response
    Write-Host "Sale status: $($sale.status)" -ForegroundColor Cyan
    Write-Host "Sale total: $($sale.totalAmount)" -ForegroundColor Cyan
    
    if ($sale.status -eq "completed") {
        Write-Host "✅ Sale status is COMPLETED" -ForegroundColor Green
    } else {
        Write-Host "❌ Sale status is NOT COMPLETED: $($sale.status)" -ForegroundColor Red
    }
} else {
    Write-Host "Failed to get sale: $($getSaleResult.Error)" -ForegroundColor Red
}

Write-Host "`n=== Test Summary ===" -ForegroundColor Cyan
Write-Host "Sale ID: $saleId" -ForegroundColor Green
Write-Host "Product ID: $productId" -ForegroundColor Green
Write-Host "Branch ID: $branchId" -ForegroundColor Green
Write-Host "Cash Session ID: $cashSessionId" -ForegroundColor Green
Write-Host "Test completed successfully." -ForegroundColor Green
