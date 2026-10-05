$files = Get-ChildItem -Path "backend/tests/OticaSaas.Api.Tests" -Recurse -Filter *.cs
foreach ($file in $files) {
    $content = Get-Content $file.FullName
    $modified = $false
    
    for ($i = 0; $i -lt $content.Length; $i++) {
        if ($content[$i] -match '\bIs\s*$') {
            $content[$i] = $content[$i] -replace '\bIs\s*$', 'IsActive = true'
            $modified = $true
        }
        if ($content[$i] -match '\bIs\s*,') {
            $content[$i] = $content[$i] -replace '\bIs\s*,', 'IsActive = true,'
            $modified = $true
        }
        if ($content[$i] -match '\bIsABTest\s*,') {
            $content[$i] = $content[$i] -replace '\bIsABTest\s*,', 'IsABTestActive = true,'
            $modified = $true
        }
        if ($content[$i] -match '\bIsABTest\s*$') {
            $content[$i] = $content[$i] -replace '\bIsABTest\s*$', 'IsABTestActive = true'
            $modified = $true
        }
    }
    
    if ($modified) {
        Set-Content -Path $file.FullName -Value $content
    }
}
