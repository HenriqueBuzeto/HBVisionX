$BaseUrl = "http://localhost:7000"
$LoginBody = @{
    email = "admin@oticasaas.com"
    password = "Admin@123456"
} | ConvertTo-Json

$loginRes = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method POST -Body $LoginBody -ContentType "application/json"
$token = $loginRes.data.accessToken
$user = $loginRes.data.user
Write-Host "Logged in User: $($user.id) Tenant: $($user.tenantId) Role: $($user.role)"

$headers = @{
    "Authorization" = "Bearer $token"
    "X-Tenant-Id" = "$($user.tenantId)"
    "Content-Type" = "application/json"
}

Write-Host "`n1. Testing GET /api/v1/admin/enterprise-users/$($user.id)/summary"
$summary = Invoke-RestMethod -Uri "$BaseUrl/api/v1/admin/enterprise-users/$($user.id)/summary" -Method GET -Headers $headers
$summary | ConvertTo-Json -Depth 5

Write-Host "`n2. Testing POST Batch Overrides..."
$batchBody = @{
    overrides = @(
        @{
            permissionCode = "dashboard.view"
            accessMode = "allow"
            reason = "Teste senior batch allow"
        },
        @{
            permissionCode = "customers.view"
            accessMode = "allow"
            reason = "Teste senior batch allow 2"
        }
    )
} | ConvertTo-Json -Depth 5

try {
    $batchRes = Invoke-RestMethod -Uri "$BaseUrl/api/v1/admin/enterprise-users/$($user.id)/overrides/batch" -Method POST -Headers $headers -Body $batchBody
    Write-Host "Batch Result: "
    $batchRes | ConvertTo-Json
} catch {
    Write-Host "Batch Failed: $($_.Exception.Message)"
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        Write-Host "Response details: $($reader.ReadToEnd())"
    }
}

Write-Host "`n3. Testing GET Summary after Batch..."
$summary2 = Invoke-RestMethod -Uri "$BaseUrl/api/v1/admin/enterprise-users/$($user.id)/summary" -Method GET -Headers $headers
$summary2 | ConvertTo-Json -Depth 5

Write-Host "`n4. Testing GET Effective Access..."
$eff = Invoke-RestMethod -Uri "$BaseUrl/api/v1/admin/users/$($user.id)/effective-access" -Method GET -Headers $headers
$eff | ConvertTo-Json -Depth 5
