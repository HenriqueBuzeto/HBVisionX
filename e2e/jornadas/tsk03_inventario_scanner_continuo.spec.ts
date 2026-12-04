import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("TSK-03 — Inventário Físico com Scanner Contínuo de Código de Barras (M05)", () => {
  test("Operador realiza contagem rápida por teclado/scanner, retifica quantidade e comprova imutabilidade do Kardex", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const productA = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan;
    const runCode = Date.now().toString().slice(-4);

    // 1. Obter usuário gerente do Tenant A
    const userRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM users WHERE email = $1 LIMIT 1",
      [GATE09_TOPOLOGY.TenantA.users.gerente.email]
    );
    const userId = userRes!.id;

    // Obter warehouse da branch do Tenant A
    const whRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM warehouses WHERE tenant_id = $1 LIMIT 1",
      [tenantId]
    );
    const warehouseId = whRes?.id || "a0000000-9999-4444-8888-000000000021";

    // 2. Garantir saldo inicial conhecido no Kardex para a Armação Ray-Ban
    const balanceBefore = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, warehouseId, productA.id]
    );
    const physicalInitial = balanceBefore ? parseFloat(balanceBefore.physical_quantity) : 10.0;

    // Contar movimentos de Kardex antes da contagem
    const movementsBeforeCount = await DatabaseAssertHelper.queryOne<{ count: string }>(
      "SELECT COUNT(*) as count FROM stock_movements WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, warehouseId, productA.id]
    );
    const mCountBefore = parseInt(movementsBeforeCount?.count || "0", 10);

    // 3. Criar registro de Inventário de Estoque em status 'COUNTING'
    const invRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO stock_inventories (
        id, tenant_id, branch_id, warehouse_id, inventory_number, name,
        status, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'Inventário Scanner Contínuo E2E',
        'COUNTING', NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, warehouseId, `INV-SCAN-${runCode}`]
    );
    const inventoryId = invRes!.id;

    // Criar escopo
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_inventory_scopes (
        id, tenant_id, inventory_id, scope_type, include_items_with_zero_balance, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, 'ALL', true, NOW(), NOW()
      )`,
      [tenantId, inventoryId]
    );

    // Criar item inicial no inventário
    const itemRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO stock_inventory_items (
        id, tenant_id, inventory_id, product_id,
        snapshot_quantity, is_unexpected, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3,
        $4, false, NOW(), NOW()
      ) RETURNING id`,
      [tenantId, inventoryId, productA.id, physicalInitial]
    );
    const itemId = itemRes!.id;

    // 4. Autenticação na interface
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );

    // 5. Navegar até a tela de execução do scanner contínuo
    await page.goto(`/estoque/inventario/${inventoryId}/executar`);
    await page.waitForLoadState("domcontentloaded");

    // Verificar renderização dos componentes principais
    await expect(page.locator("text=Leitura Contínua")).toBeVisible({ timeout: 10000 });
    await expect(page.locator("text=Kardex V3 Ativo")).toBeVisible();

    const barcodeInput = page.locator('[data-testid="input-barcode-scanner"]');
    await expect(barcodeInput).toBeVisible();

    // 6. Simular leitura de código de barras 1 (Armação Ray-Ban SKU) com ENTER
    await barcodeInput.fill(productA.code);
    const scanResponsePromise1 = page.waitForResponse(resp => resp.url().includes("/scan") && resp.status() === 200);
    await barcodeInput.press("Enter");
    await scanResponsePromise1;

    // Verificar que o item aparece no Último Item Lido com contagem 1
    await expect(page.locator(`text=${productA.name}`).first()).toBeVisible({ timeout: 5000 });
    await expect(page.locator('[data-testid="last-item-total"]')).toHaveText("1", { timeout: 5000 });

    // Aguardar o input desocupar e voltar a ficar habilitado após persistência
    await expect(barcodeInput).toHaveValue("");
    await expect(barcodeInput).toBeEnabled();

    // 7. Simular segunda leitura consecutiva da mesma peça (incremento de repetição física legítima)
    await barcodeInput.fill(productA.code);
    const scanResponsePromise2 = page.waitForResponse(resp => resp.url().includes("/scan") && resp.status() === 200);
    await barcodeInput.press("Enter");
    await scanResponsePromise2;

    await expect(page.locator('[data-testid="last-item-total"]')).toHaveText("2", { timeout: 5000 });

    // Aguardar o input desocupar após a segunda leitura
    await expect(barcodeInput).toHaveValue("");
    await expect(barcodeInput).toBeEnabled();

    // 8. Testar bipagem de código inexistente (deve emitir feedback e acusar não encontrado)
    await barcodeInput.fill("INVALIDO-999999");
    const scanResponsePromise3 = page.waitForResponse(resp => resp.url().includes("/scan"));
    await barcodeInput.press("Enter");
    await scanResponsePromise3;

    await expect(page.locator('[data-testid="scanner-error-banner"]')).toBeVisible({ timeout: 5000 });

    // Aguardar o input desocupar após o erro
    await expect(barcodeInput).toHaveValue("");
    await expect(barcodeInput).toBeEnabled();

    // 9. Abrir Diálogo de Retificação / Correção Manual
    const correctBtn = page.locator('[data-testid="btn-correct-last-item"]');
    await expect(correctBtn).toBeVisible();
    await correctBtn.click();

    // Modal de correção
    await expect(page.locator("text=Corrigir Quantidade Contada")).toBeVisible();
    const qtyInput = page.locator('[data-testid="input-correction-qty"]');
    await qtyInput.fill("5");

    const reasonInput = page.locator('[data-testid="input-correction-reason"]');
    await reasonInput.fill("Ajuste manual de conferência física pelo operador");

    const saveBtn = page.locator('[data-testid="btn-confirm-correction"]');
    const correctResponsePromise = page.waitForResponse(resp => resp.url().includes("/correct") && resp.status() === 200);
    await saveBtn.click();
    await correctResponsePromise;

    // Aguardar fechamento do modal e confirmação
    await expect(page.locator("text=Corrigir Quantidade Contada")).not.toBeVisible({ timeout: 5000 });

    // 10. Recarregar a página para comprovar persistência de estado no backend/PostgreSQL
    await page.reload();
    await page.waitForLoadState("domcontentloaded");
    await expect(page.locator('[data-testid="kpi-total-units"]')).toBeVisible({ timeout: 10000 });
    // Deve mostrar 5 peças lidas acumuladas
    await expect(page.locator('[data-testid="kpi-total-units"]')).toHaveText("5");

    // 11. Validações diretas de Integridade no PostgreSQL
    // 11.1 A quantidade contada no item de inventário deve ser exatamente 5
    const updatedItem = await DatabaseAssertHelper.queryOne<{ final_counted_quantity: string }>(
      "SELECT final_counted_quantity FROM stock_inventory_items WHERE id = $1",
      [itemId]
    );
    expect(parseFloat(updatedItem!.final_counted_quantity)).toBe(5.0);

    // 11.2 A tabela de contagens físicas stock_inventory_counts deve ter os registros auditados
    const counts = await DatabaseAssertHelper.query<{ counted_quantity: string }>(
      "SELECT counted_quantity FROM stock_inventory_counts WHERE inventory_item_id = $1 ORDER BY created_at ASC",
      [itemId]
    );
    expect(counts.length).toBeGreaterThanOrEqual(2);

    // 11.3 Auditoria via audit_events deve conter os eventos de Scan e Correction
    const audits = await DatabaseAssertHelper.query<{ action: string; before: any; after: any }>(
      "SELECT action, before, after FROM audit_events WHERE entity_id = $1 ORDER BY occurred_at ASC",
      [itemId]
    );
    expect(audits.some(a => a.action === "INVENTORY_SCAN_COUNT")).toBe(true);
    expect(audits.some(a => a.action === "INVENTORY_COUNT_CORRECTION")).toBe(true);

    // 11.4 INVARIÂNCIA CRÍTICA DO KARDEX V3:
    // O saldo físico em stock_balances NÃO pode ter sido alterado (status COUNTING)
    const balanceAfter = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, warehouseId, productA.id]
    );
    expect(parseFloat(balanceAfter!.physical_quantity)).toBe(physicalInitial);

    // Nenhum movimento de estoque em stock_movements pode ter sido lançado durante a contagem
    const movementsAfterCount = await DatabaseAssertHelper.queryOne<{ count: string }>(
      "SELECT COUNT(*) as count FROM stock_movements WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, warehouseId, productA.id]
    );
    const mCountAfter = parseInt(movementsAfterCount?.count || "0", 10);
    expect(mCountAfter).toBe(mCountBefore);
  });
});
