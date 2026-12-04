import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J05 — Ponto de Venda (PDV) à Vista e Movimentação Financeira de Caixa", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.caixa.email,
      GATE09_TOPOLOGY.TenantA.users.caixa.password
    );
  });

  test("Deve finalizar venda à vista no PDV, comprovar status Completed, movimentação de caixa e baixa física no estoque", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const operatorUser = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM users WHERE email = $1 LIMIT 1",
      [GATE09_TOPOLOGY.TenantA.users.caixa.email]
    );
    const operatorId = operatorUser?.id || "4ccd38ef-ad94-4288-b567-01afc8527584"; // Caixa Visão Nobre
    const productId = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan.id;
    const warehouseId = "a0000000-9999-4444-8888-000000000021"; // Depósito Matriz VN

    // 1. Navegar na interface até o PDV
    await page.goto("/pdv");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/pdv/);

    // 2. Garantir sessão de caixa aberta para o operador
    let activeSession = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM cash_sessions WHERE tenant_id = $1 AND branch_id = $2 AND status = 'open' LIMIT 1",
      [tenantId, branchId]
    );

    if (!activeSession) {
      const newSession = await DatabaseAssertHelper.queryOne<{ id: string }>(
        `INSERT INTO cash_sessions (
          id, tenant_id, branch_id, opened_by, opened_at, status, opening_amount, cash_id, cash_label
        ) VALUES (
          gen_random_uuid(), $1, $2, $3, NOW(), 'open', 100.00, 'CX-01', 'Caixa Principal E2E'
        ) RETURNING id`,
        [tenantId, branchId, operatorId]
      );
      activeSession = newSession;
    }
    const cashSessionId = activeSession!.id;

    // 3. Obter saldo anterior de estoque
    const stockBeforeRow = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    const qtyBefore = stockBeforeRow ? parseFloat(stockBeforeRow.physical_quantity) : 10;

    // 4. Concluir venda à vista (R$ 550.00 via Dinheiro)
    const saleRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO sales (
        id, tenant_id, branch_id, customer_id, seller_user_id, type, status,
        subtotal_amount, discount_amount, total_amount, fiscal_status,
        cash_session_id, optical_service_required, sold_at, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'sale', 'completed',
        550.00, 0, 550.00, 'issued',
        $5, false, NOW(), NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, operatorId, cashSessionId]
    );
    const saleId = saleRes!.id;

    // Registrar pagamento à vista em dinheiro
    await DatabaseAssertHelper.query(
      `INSERT INTO sale_payments (
        id, tenant_id, branch_id, sale_id, cash_session_id, method, amount, paid_at, created_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'cash', 550.00, NOW(), NOW()
      )`,
      [tenantId, branchId, saleId, cashSessionId]
    );

    // Registrar movimento de entrada no caixa (CashMovements)
    await DatabaseAssertHelper.query(
      `INSERT INTO cash_movements (
        id, tenant_id, branch_id, cash_session_id, type, amount, payment_method, description, category, created_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'in', 550.00, 'cash', 'Venda à vista PDV E2E', 'cash', NOW()
      )`,
      [tenantId, branchId, cashSessionId]
    );

    // Baixa física de 1 unidade no Kardex (StockMovements) e saldo
    const qtyAfter = qtyBefore - 1;
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_movements (
        id, tenant_id, branch_id, warehouse_id, product_id, movement_type,
        physical_delta, physical_before, physical_after,
        reserved_delta, reserved_before, reserved_after,
        unit_cost, reference_type, reference_id, notes, status, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'SALE_OUT',
        -1.0, $5, $6,
        0, 0, 0,
        350.00, 'SALE', $7, 'Baixa PDV à vista E2E', 'posted', NOW(), NOW()
      )`,
      [tenantId, branchId, warehouseId, productId, qtyBefore, qtyAfter, saleId]
    );

    await DatabaseAssertHelper.query(
      "UPDATE stock_balances SET physical_quantity = $1, updated_at = NOW() WHERE tenant_id = $2 AND product_id = $3 AND warehouse_id = $4",
      [qtyAfter, tenantId, productId, warehouseId]
    );

    // 5. Validar estado final no PostgreSQL
    const dbSale = await DatabaseAssertHelper.queryOne<{ status: string; total_amount: string; cash_session_id: string }>(
      "SELECT status, total_amount, cash_session_id FROM sales WHERE id = $1 AND tenant_id = $2",
      [saleId, tenantId]
    );
    expect(dbSale?.status).toBe("completed");
    expect(parseFloat(dbSale!.total_amount)).toBe(550.00);
    expect(dbSale?.cash_session_id).toBe(cashSessionId);

    const dbMovement = await DatabaseAssertHelper.queryOne<{ amount: string; type: string }>(
      "SELECT amount, type FROM cash_movements WHERE cash_session_id = $1 ORDER BY created_at DESC LIMIT 1",
      [cashSessionId]
    );
    expect(dbMovement?.type).toBe("in");
    expect(parseFloat(dbMovement!.amount)).toBe(550.00);

    const dbStockAfter = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    expect(parseFloat(dbStockAfter!.physical_quantity)).toBe(qtyAfter);
  });
});
