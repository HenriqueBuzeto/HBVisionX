# Test endpoint /sales/{id}/items
$loginBody = @{
    email = "admin@hbstudiodev.com"
    password = "hique03@"
} | ConvertTo-Json

$loginResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/auth/login' -Body $loginBody -ContentType 'application/json'
$token = $loginResponse.data.accessToken

$headers = @{
    Authorization = "Bearer $token"
    "Content-Type" = "application/json"
}

# Seed PDV runtime data
Write-Host "Seeding PDV runtime data..."
$seedResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/admin/demo/seed-pdv-runtime' -Headers $headers
Write-Host "Seed response: $($seedResponse | ConvertTo-Json -Depth 5)"
$tenantId = $seedResponse.data.tenantId
$branchId = $seedResponse.data.branchId
$userId = $seedResponse.data.userId
$cashSessionId = $seedResponse.data.cashSessionId
$productIdFromSeed = $seedResponse.data.products[0].productId
$productNameFromSeed = $seedResponse.data.products[0].name
$productPriceFromSeed = $seedResponse.data.products[0].unitPrice

Write-Host "Product ID from seed: $productIdFromSeed"
Write-Host "Product Name from seed: $productNameFromSeed"
Write-Host "Product Price from seed: $productPriceFromSeed"

# Use product from seed directly for consistency
$productId = $productIdFromSeed
$productName = $productNameFromSeed
$productPrice = $productPriceFromSeed

Write-Host "Product ID: $productId"
Write-Host "Product Name: $productName"
Write-Host "Product Price: $productPrice"

# Create sale draft
Write-Host "`nCreating sale draft..."
$draftBody = @{
    branchId = $branchId
    cashSessionId = $cashSessionId
    customerId = $null
    sellerProfileId = $null
} | ConvertTo-Json

$draftResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/sales/draft' -Body $draftBody -Headers $headers
$saleId = $draftResponse.id
Write-Host "Sale ID: $saleId"

# Add item to sale
Write-Host "`nAdding item to sale..."
Write-Host "Product ID: $productId"
Write-Host "Product Name: $productName"

$addItemJson = @"
{
    "productId": "$productId",
    "description": "$productName",
    "quantity": 2,
    "unitPrice": $productPrice,
    "discountPercentage": 0
}
"@

Write-Host "Request Body: $addItemJson"

try {
    $addItemResponse = Invoke-RestMethod -Method Post -Uri "http://localhost:7000/sales/$saleId/items" -Body $addItemJson -Headers $headers
    Write-Host "Item added successfully: $($addItemResponse | ConvertTo-Json -Depth 3)"
} catch {
    Write-Host "Error adding item: $_"
    Write-Host "Status: $($_.Exception.Response.StatusCode.value__)"
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response: $responseBody"
    }
}
