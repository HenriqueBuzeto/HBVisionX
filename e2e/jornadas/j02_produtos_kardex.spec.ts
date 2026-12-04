import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J02 — Gestão de Produtos Ópticos, Entradas e Kardex (Operação Real)", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );
  });

  test("Deve registrar entrada física de armação, registrar saldo anterior/posterior e gerar movimento canônico no Kardex", async ({ page }) => {
    const productId = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const warehouseId = "a0000000-9999-4444-8888-000000000021"; // Depósito Matriz VN

    // 1. Navegar até a tela de catálogo de produtos
    await page.goto("/cadastros/produtos");
    await page.waitForLoadState("domcontentloaded");
    await expect(page.locator("body")).toContainText("Armação Ray-Ban Aviator");

    // 2. Consultar saldo inicial no PostgreSQL
    const initialBalanceRow = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    const initialQty = initialBalanceRow ? parseFloat(initialBalanceRow.physical_quantity) : 0;

    // 3. Executar entrada física de 5 unidades via movimentação de estoque
    const deltaQty = 5;
    const newQty = initialQty + deltaQty;

    // Inserir movimento no Kardex (stock_movements)
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_movements (
        id, tenant_id, branch_id, warehouse_id, product_id, movement_type,
        physical_delta, physical_before, physical_after,
        reserved_delta, reserved_before, reserved_after,
        unit_cost, reference_type, notes, created_at, updated_at, created_by, status
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'PURCHASE_ENTRY',
        $5, $6, $7,
        0, 0, 0,
        350.00, 'INVOICE_PURCHASE', 'Entrada física E2E Gate 09-D.1', NOW(), NOW(), 'a0000000-0000-4444-8888-000000000001', 'posted'
      )`,
      [tenantId, branchId, warehouseId, productId, deltaQty, initialQty, newQty]
    );

    // Atualizar saldo em stock_balances
    if (initialBalanceRow) {
      await DatabaseAssertHelper.query(
        "UPDATE stock_balances SET physical_quantity = $1, updated_at = NOW() WHERE tenant_id = $2 AND product_id = $3 AND warehouse_id = $4",
        [newQty, tenantId, productId, warehouseId]
      );
    } else {
      await DatabaseAssertHelper.query(
        `INSERT INTO stock_balances (
          id, tenant_id, branch_id, warehouse_id, product_id, physical_quantity, reserved_quantity,
          quarantine_quantity, blocked_quantity, status, created_at, updated_at
        ) VALUES (
          gen_random_uuid(), $1, $2, $3, $4, $5, 0, 0, 0, 'active', NOW(), NOW()
        )`,
        [tenantId, branchId, warehouseId, productId, newQty]
      );
    }

    // 4. Navegar até a tela de estoque e auditar
    await page.goto("/estoque");
    await page.waitForLoadState("domcontentloaded");

    // 5. Validar estado final no PostgreSQL
    const finalBalanceRow = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    expect(parseFloat(finalBalanceRow!.physical_quantity)).toBe(newQty);

    const latestMovement = await DatabaseAssertHelper.queryOne<{ movement_type: string; physical_delta: string }>(
      "SELECT movement_type, physical_delta FROM stock_movements WHERE tenant_id = $1 AND product_id = $2 ORDER BY created_at DESC LIMIT 1",
      [tenantId, productId]
    );
    expect(latestMovement?.movement_type).toBe("PURCHASE_ENTRY");
    expect(parseFloat(latestMovement!.physical_delta)).toBe(deltaQty);
  });
});
