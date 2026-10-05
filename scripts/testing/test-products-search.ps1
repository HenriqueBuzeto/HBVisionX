# Test endpoint products/search
$loginBody = @{
    email = "admin@hbstudiodev.com"
    password = "hique03@"
} | ConvertTo-Json

$loginResponse = Invoke-RestMethod -Method Post -Uri 'http://localhost:7000/auth/login' -Body $loginBody -ContentType 'application/json'
$token = $loginResponse.data.accessToken

$headers = @{
    Authorization = "Bearer $token"
}

Write-Host "Testing products/search endpoint..."
$result = Invoke-RestMethod -Method Get -Uri 'http://localhost:7000/sales/products/search' -Headers $headers
$result | ConvertTo-Json -Depth 3
