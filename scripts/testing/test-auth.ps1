# Test authentication with different header syntax

$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@hbstudiodev.com"
$AdminPassword = "hique03@"

# Step 1: Login
Write-Host "Step 1: Login..." -ForegroundColor Cyan
$loginBody = @{
    email = $AdminEmail
    password = $AdminPassword
} | ConvertTo-Json

try {
    $loginResponse = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method POST -ContentType "application/json" -Body $loginBody
    $token = $loginResponse.data.accessToken
    Write-Host "Login successful. Token length: $($token.Length)" -ForegroundColor Green
} catch {
    Write-Host "Login failed: $_" -ForegroundColor Red
    exit 1
}

# Step 2: Test with different header syntax
Write-Host "`nStep 2: Testing branches with different header syntax..." -ForegroundColor Cyan

# Try 1: Using Hashtable for headers
try {
    Write-Host "  Try 1: Hashtable headers" -ForegroundColor Yellow
    $headers1 = @{
        "Authorization" = "Bearer $token"
        "Content-Type" = "application/json"
    }
    $response1 = Invoke-RestMethod -Uri "$BaseUrl/branches" -Method GET -Headers $headers1
    Write-Host "  ✅ Success with Hashtable headers" -ForegroundColor Green
} catch {
    Write-Host "  ❌ Failed with Hashtable headers: $($_.Exception.Message)" -ForegroundColor Red
}

# Try 2: Using Add method
try {
    Write-Host "  Try 2: Add method headers" -ForegroundColor Yellow
    $headers2 = New-Object System.Collections.Generic.Dictionary[string,string]
    $headers2.Add("Authorization", "Bearer $token")
    $headers2.Add("Content-Type", "application/json")
    $response2 = Invoke-RestMethod -Uri "$BaseUrl/branches" -Method GET -Headers $headers2
    Write-Host "  ✅ Success with Add method headers" -ForegroundColor Green
} catch {
    Write-Host "  ❌ Failed with Add method headers: $($_.Exception.Message)" -ForegroundColor Red
}

# Try 3: Using -Headers as array
try {
    Write-Host "  Try 3: Array headers" -ForegroundColor Yellow
    $response3 = Invoke-RestMethod -Uri "$BaseUrl/branches" -Method GET -Headers @{"Authorization"="Bearer $token"}
    Write-Host "  ✅ Success with array headers" -ForegroundColor Green
} catch {
    Write-Host "  ❌ Failed with array headers: $($_.Exception.Message)" -ForegroundColor Red
}

# Try 4: Using -Headers with WebSession
try {
    Write-Host "  Try 4: WebSession headers" -ForegroundColor Yellow
    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $session.Headers.Add("Authorization", "Bearer $token")
    $response4 = Invoke-RestMethod -Uri "$BaseUrl/branches" -Method GET -WebSession $session
    Write-Host "  ✅ Success with WebSession headers" -ForegroundColor Green
} catch {
    Write-Host "  ❌ Failed with WebSession headers: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`n=== Authentication Test Complete ===" -ForegroundColor Cyan
