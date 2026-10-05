import re
import sys

def main():
    file_path = "src/OticaSaas.Infrastructure/Migrations/20260804180540_AddPurchaseReconciliationPhase4_1.cs"
    with open(file_path, "r", encoding="utf-8") as f:
        content = f.read()

    # Find the start of the Up method
    up_start = content.find("protected override void Up(MigrationBuilder migrationBuilder)")
    if up_start == -1:
        print("Could not find Up method")
        return
        
    down_start = content.find("protected override void Down(MigrationBuilder migrationBuilder)")
    if down_start == -1:
        print("Could not find Down method")
        return

    up_method = content[up_start:down_start]
    
    # We want to extract ONLY the migrationBuilder statements for our 8 tables
    tables_to_keep = [
        "purchase_cost_allocations",
        "purchase_reconciliation_divergences",
        "purchase_reconciliation_history",
        "purchase_reconciliation_item_receipts",
        "purchase_reconciliation_items",
        "purchase_reconciliation_purchase_orders",
        "purchase_reconciliation_receipts",
        "purchase_reconciliations"
    ]
    
    new_up_body = "\n"
    
    for table in tables_to_keep:
        # We look for: migrationBuilder.CreateTable( name: "table_name", ... );
        # Note: EF statements end with );
        
        # Regex to find CreateTable, CreateIndex, AddForeignKey, etc for this table
        # This is a bit tricky. We can just search for block starts.
        
        # Let's extract CreateTable
        pattern = r"migrationBuilder\.CreateTable\(\s*name:\s*\"" + table + r"\"[\s\S]*?\n\s*\}\);"
        match = re.search(pattern, up_method)
        if match:
            new_up_body += "            " + match.group(0) + "\n\n"
            
        # Let's extract CreateIndex
        idx_pattern = r"migrationBuilder\.CreateIndex\(\s*name:\s*\"[^\"]+\",\s*table:\s*\"" + table + r"\"[\s\S]*?\n\s*\);(?:(?!\n\n)[\s\S])*?\n\n"
        # Actually CreateIndex usually ends with );
        idx_pattern2 = r"migrationBuilder\.CreateIndex\(\s*name:\s*\"[^\"]+\",\s*table:\s*\"" + table + r"\"[\s\S]*?\);\n"
        idx_matches = re.finditer(idx_pattern2, up_method)
        for idx in idx_matches:
            new_up_body += "            " + idx.group(0) + "\n"

        # Let's extract AddForeignKey (if any are separate, though usually they are in CreateTable)
        fk_pattern = r"migrationBuilder\.AddForeignKey\(\s*name:\s*\"[^\"]+\",\s*table:\s*\"" + table + r"\"[\s\S]*?\);\n"
        fk_matches = re.finditer(fk_pattern, up_method)
        for fk in fk_matches:
            new_up_body += "            " + fk.group(0) + "\n"

    new_up_method = "        protected override void Up(MigrationBuilder migrationBuilder)\n        {" + new_up_body + "        }\n\n"
    
    # We will also just make Down method empty since it's safer
    new_down_method = "        protected override void Down(MigrationBuilder migrationBuilder)\n        {\n        }\n    }\n}\n"
    
    new_content = content[:up_start] + new_up_method + new_down_method
    
    with open(file_path, "w", encoding="utf-8") as f:
        f.write(new_content)
        
    print("Successfully filtered migration!")

if __name__ == "__main__":
    main()
