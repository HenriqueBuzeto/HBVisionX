$ErrorActionPreference = "Stop"

$file = "c:\Users\HB Studio Dev\Documents\otica system\backend\src\OticaSaas.Infrastructure\Migrations\20260804180540_AddPurchaseReconciliationPhase4_1.cs"

if (-Not (Test-Path $file)) {
    Write-Host "Migration file not found at $file!"
    exit
}

$text = [IO.File]::ReadAllText($file)
$upStart = $text.IndexOf("protected override void Up(MigrationBuilder migrationBuilder)")
$downStart = $text.IndexOf("protected override void Down(MigrationBuilder migrationBuilder)")

if ($upStart -eq -1 -or $downStart -eq -1) {
    Write-Host "Could not find Up or Down methods!"
    exit
}

$upMethod = $text.Substring($upStart, $downStart - $upStart)

$tables = @(
    "purchase_cost_allocations",
    "purchase_reconciliation_divergences",
    "purchase_reconciliation_history",
    "purchase_reconciliation_item_receipts",
    "purchase_reconciliation_items",
    "purchase_reconciliation_purchase_orders",
    "purchase_reconciliation_receipts",
    "purchase_reconciliations"
)

$newUp = ""

foreach ($table in $tables) {
    # Extract CreateTable
    $regex = "migrationBuilder\.CreateTable\(\s*name:\s*`"$table`"[\s\S]*?\n\s*\}\);"
    $match = [regex]::Match($upMethod, $regex)
    if ($match.Success) {
        $newUp += "            " + $match.Value + "`n`n"
    }

    # Extract CreateIndex
    $idxRegex = "migrationBuilder\.CreateIndex\(\s*name:\s*`"[^`"]+`",\s*table:\s*`"$table`"[\s\S]*?\);\r?\n"
    $idxMatches = [regex]::Matches($upMethod, $idxRegex)
    foreach ($m in $idxMatches) {
        $newUp += "            " + $m.Value
    }
}

$newText = $text.Substring(0, $upStart) + 
"        protected override void Up(MigrationBuilder migrationBuilder)`n        {`n" + $newUp + "        }`n`n" +
"        protected override void Down(MigrationBuilder migrationBuilder)`n        {`n        }`n    }`n}`n"

[IO.File]::WriteAllText($file, $newText)
Write-Host "Migration filtered successfully via PowerShell!"
