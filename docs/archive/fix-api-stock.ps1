$dir = "c:\Users\HB Studio Dev\Documents\otica system\backend\src\OticaSaas.Api"
Get-ChildItem -Path $dir -Filter "*.cs" -Recurse | ForEach-Object {
    $content = Get-Content $_.FullName -Raw
    $newContent = $content -replace '\.PhysicalQty\b', '.PhysicalQuantity' `
                           -replace '\.ReservedQty\b', '.ReservedQuantity' `
                           -replace '\.InTransferQty\b', '.LegacyInTransferQuantity' `
                           -replace '\.InConditionalQty\b', '.LegacyInConditionalQuantity' `
                           -replace '\.BlockedQty\b', '.BlockedQuantity' `
                           -replace '\.ConsignedQty\b', '.LegacyConsignedQuantity' `
                           -replace '\.QuantityDelta\b', '.PhysicalDelta' `
                           -replace '\.QuantityBefore\b', '.PhysicalBefore' `
                           -replace '\.QuantityAfter\b', '.PhysicalAfter' `
                           -replace '\.Reason = (.*?);', '.ReasonCode = "system", ReasonDescription = $1;' `
                           -replace '\.Reason\b', '.ReasonDescription' `
                           -replace '_currentTenant\.Id\b', '_currentTenant.TenantId'

    if ($content -cne $newContent) {
        Set-Content -Path $_.FullName -Value $newContent -NoNewline
        Write-Host "Updated $($_.FullName)"
    }
}
