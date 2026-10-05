$dir = "c:\Users\HB Studio Dev\Documents\otica system\backend\src\OticaSaas.Api"
Get-ChildItem -Path $dir -Filter "*.cs" -Recurse | ForEach-Object {
    $content = Get-Content $_.FullName -Raw
    $newContent = $content -replace '\bPhysicalQty\b', 'PhysicalQuantity' `
                           -replace '\bReservedQty\b', 'ReservedQuantity' `
                           -replace '\bInTransferQty\b', 'LegacyInTransferQuantity' `
                           -replace '\bInConditionalQty\b', 'LegacyInConditionalQuantity' `
                           -replace '\bBlockedQty\b', 'BlockedQuantity' `
                           -replace '\bConsignedQty\b', 'LegacyConsignedQuantity' `
                           -replace '\bQuantityDelta\b', 'PhysicalDelta' `
                           -replace '\bQuantityBefore\b', 'PhysicalBefore' `
                           -replace '\bQuantityAfter\b', 'PhysicalAfter' `
                           -replace '\bReason\s*=\s*(.*?)([,;])', 'ReasonCode = "system", ReasonDescription = $1$2' `
                           -replace '(?<!\.)\bReason\b(?!Code|Description)', 'ReasonDescription' `
                           -replace '\bTenant\.Id\b', 'Tenant.TenantId' `
                           -replace '_currentTenant\.Id\b', '_currentTenant.TenantId'

    if ($content -cne $newContent) {
        Set-Content -Path $_.FullName -Value $newContent -NoNewline
        Write-Host "Updated $($_.FullName)"
    }
}
