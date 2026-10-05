# Test endpoint to check if product exists
$loginBody = @{
    email = "admin@hbstudiodev.com"
    password = "hique03@"
} | ConvertTo-Json

$loginResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/auth/login' -Body $loginBody -ContentType 'application/json'
$token = $loginResponse.data.accessToken

$headers = @{
    Authorization = "Bearer $token"
}

# Seed PDV runtime data
Write-Host "Seeding PDV runtime data..."
$seedResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/admin/demo/seed-pdv-runtime' -Headers $headers
$productId = $seedResponse.data.products[0].productId
$tenantIdFromSeed = $seedResponse.data.tenantId

Write-Host "Product ID from seed: $productId"
Write-Host "Tenant ID from seed: $tenantIdFromSeed"

# Get products from search endpoint
Write-Host "`nGetting products from search endpoint..."
$searchResponse = Invoke-RestMethod -Method Get -Uri 'http://localhost:7000/sales/products/search' -Headers $headers
$productInSearch = $searchResponse | Where-Object { $_.productId -eq $productId }

if ($productInSearch) {
    Write-Host "Product found in search endpoint!"
    Write-Host "Product: $($productInSearch | ConvertTo-Json -Depth 2)"
} else {
    Write-Host "Product NOT found in search endpoint!"
    Write-Host "Total products in search: $($searchResponse.Count)"
}
