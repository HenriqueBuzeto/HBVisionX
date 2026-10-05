$dir = "c:\Users\HB Studio Dev\Documents\otica system\backend\src\OticaSaas.Application"
Get-ChildItem -Path $dir -Filter "*.cs" -Recurse | ForEach-Object {
    $content = Get-Content $_.FullName -Raw
    
    # 1. Substituir "ReasonCode = ..., ReasonDescription = XYZ" por "Reason = XYZ"
    $newContent = [regex]::Replace($content, 'ReasonCode\s*=\s*[^,]+,\s*ReasonDescription\s*=\s*([^,}]+)', 'Reason = $1')
    
    # 2. Se sobrar apenas ReasonDescription (como parâmetros de método ou leituras), vira Reason
    $newContent = $newContent -replace '\bReasonDescription\b', 'Reason'
    
    # 3. Remover "ReasonCode = ...," se ficar isolado
    $newContent = [regex]::Replace($newContent, 'ReasonCode\s*=\s*[^,]+,', '')
    
    # 4. Fallback: trocar ReasonCode para Reason se ainda sobrar
    $newContent = $newContent -replace '\bReasonCode\b', 'Reason'
    
    if ($content -cne $newContent) {
        Set-Content -Path $_.FullName -Value $newContent -NoNewline
        Write-Host "Updated $($_.FullName)"
    }
}
