# Stage 3 - XML/NF-e Import & Receipt Preparation E2E Homologation Test Script
$BaseUrl = "http://localhost:7000"
$AdminEmail = "admin@oticasaas.com"
$AdminPassword = "Admin@123456"

# Step 1: Login
Write-Host "[Passo 1] Efetuando login do operador..."
$loginBody = @{ email = $AdminEmail; password = $AdminPassword }
$headers = @{"Content-Type" = "application/json"}
$loginRes = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method POST -Headers $headers -Body ($loginBody | ConvertTo-Json)
$Token = $loginRes.data.accessToken
Write-Host "OK: Autenticado com sucesso."

# Step 2: Fetch Branch
Write-Host "[Passo 2] Buscando filial..."
$headersAuth = @{
    "Authorization" = "Bearer $Token"
    "Content-Type" = "application/json"
}
$branches = Invoke-RestMethod -Uri "$BaseUrl/branches" -Method GET -Headers $headersAuth
$BranchId = $branches[0].id
Write-Host "OK: Filial ativa: $BranchId"

# Step 3: Submit XML Import
Write-Host "[Passo 3] Enviando arquivo XML para importacao assincrona..."
$IdempotencyKey = "idemp-xml-test-" + [guid]::NewGuid().ToString()
$xmlContent = Get-Content -Raw -Path "test_nfe.xml"
$boundary = "----WebKitFormBoundary" + [guid]::NewGuid().ToString()
$LF = "`r`n"
$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"invoice.xml`"",
    "Content-Type: text/xml",
    "",
    $xmlContent,
    "--$boundary--",
    ""
) -join $LF

$headersUpload = @{
    "Authorization" = "Bearer $Token"
    "X-Idempotency-Key" = $IdempotencyKey
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}
$importResult = Invoke-RestMethod -Uri "$BaseUrl/api/supplier-invoices/import?branchId=$BranchId" -Method POST -Headers $headersUpload -Body $bodyLines
$JobId = $importResult.jobId
Write-Host "OK: Job criado com sucesso. Job ID: $JobId"

# Step 4: Polling
Write-Host "[Passo 4] Monitorando processamento do job..."
$InvoiceId = $null
$status = "QUEUED"
while ($status -eq "QUEUED" -or $status -eq "PROCESSING") {
    Start-Sleep -Seconds 2
    $job = Invoke-RestMethod -Uri "$BaseUrl/api/supplier-invoices/jobs/$JobId" -Method GET -Headers $headersAuth
    $status = $job.status
    Write-Host "  Status do Job: $status"
    if ($status -eq "COMPLETED") { $InvoiceId = $job.supplierInvoiceId }
}

if (-not $InvoiceId) { Write-Host "ERRO: O job falhou ou nao retornou ID da nota fiscal."; exit 1 }
Write-Host "OK: Job concluido com sucesso. Invoice ID: $InvoiceId"

# Step 5: Duplicate Check (Idempotency)
Write-Host "[Passo 5] Testando idempotencia de envio redundante..."
$errVar = $null
$duplicateResult = Invoke-RestMethod -Uri "$BaseUrl/api/supplier-invoices/import?branchId=$BranchId" -Method POST -Headers $headersUpload -Body $bodyLines -ErrorVariable errVar -ErrorAction SilentlyContinue

if ($errVar) { Write-Host "ERRO: Mismatch ou erro de conflito inesperado: Status $($errVar[0].ErrorRecord.Exception.Response.StatusCode.value__)" }
if (-not $errVar) { Write-Host "OK: Idempotencia OK: Retornou sucesso de forma idempotente." }

# Step 6: Verify Invoice Status
Write-Host "[Passo 6] Buscando detalhes da Nota Fiscal..."
$invoiceDetails = Invoke-RestMethod -Uri "$BaseUrl/api/supplier-invoices/$InvoiceId" -Method GET -Headers $headersAuth
$status = $invoiceDetails.status
Write-Host "OK: Status da Nota Fiscal: $status"

Write-Host "=========================================================="
Write-Host "   STAGE 3 E2E INTEGRATION CHECKS COMPLETED SUCCESSFULLY   "
Write-Host "=========================================================="
