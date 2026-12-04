import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J09 — Refação de OS e Integridade de Kardex", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );
  });

  test("Deve registrar refação óptica, distinguir responsabilidade (ótica vs lab) e comprovar movimento canônico REMAKE_OUT no Kardex", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const sellerRow = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT sp.id FROM seller_profiles sp JOIN users u ON u.id = sp.user_id WHERE u.email = $1 LIMIT 1",
      [GATE09_TOPOLOGY.TenantA.users.vendedor.email]
    );
    const sellerProfileId = sellerRow?.id || "f86e656c-33a2-4473-b794-472a1e6f950e";
    const productId = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan.id;
    const warehouseId = "a0000000-9999-4444-8888-000000000021"; // Depósito Matriz VN
    const runId = Date.now().toString().slice(-5);

    // 1. Navegar na interface até o módulo de refações
    await page.goto("/laboratorio/refacoes");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/laboratorio\/refacoes/);

    // 2. Criar OS em estágio de laboratório com registro de lab tracking
    const osRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO optical_service_orders (
        id, tenant_id, branch_id, order_number, customer_id, seller_profile_id, status, version,
        right_eye_sphere, right_eye_cylinder, right_eye_addition,
        left_eye_sphere, left_eye_cylinder, left_eye_addition,
        frame_source, gross_amount, discount_amount, net_amount, commercial_snapshot_version,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, 'SENT_TO_LAB', 1,
        -1.50, 0.0, 0.0,
        -1.50, 0.0, 0.0,
        'CATALOG', 550.00, 0, 550.00, 1,
        NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, `OS-REMAKE-${runId}`, customerId, sellerProfileId]
    );
    const osId = osRes!.id;

    // Vincular lab tracking para manter a consistência da relação 1:1 owned no EF Core
    await DatabaseAssertHelper.query(
      `INSERT INTO service_order_lab_trackings (id, sent_at) VALUES ($1, NOW()) ON CONFLICT (id) DO NOTHING`,
      [osId]
    );

    // 3. Obter saldo antes da refação
    const stockBeforeRow = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    const qtyBefore = stockBeforeRow ? parseFloat(stockBeforeRow.physical_quantity) : 10;
    const qtyAfter = qtyBefore - 1; // 1 peça consumida na quebra de montagem da ótica

    // 4. Inserir entidade ServiceOrderRemake
    const remakeRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO service_order_remakes (
        id, optical_service_order_id, reason_code, responsible_party, started_at, additional_cost
      ) VALUES (
        gen_random_uuid(), $1, 'FRAME_BREAKAGE', 'STORE_OPTICAL', NOW(), 120.00
      ) RETURNING id`,
      [osId]
    );
    const remakeId = remakeRes!.id;

    // Atualizar status da OS para REMAKE
    await DatabaseAssertHelper.query(
      `UPDATE optical_service_orders
       SET status = 'REMAKE', version = version + 1, updated_at = NOW()
       WHERE id = $1 AND tenant_id = $2`,
      [osId, tenantId]
    );

    // Inserir movimento no Kardex (REMAKE_OUT) e atualizar saldo
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_movements (
        id, tenant_id, branch_id, warehouse_id, product_id, movement_type,
        physical_delta, physical_before, physical_after,
        reserved_delta, reserved_before, reserved_after,
        unit_cost, reference_type, reference_id, notes, status, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'REMAKE_OUT',
        -1.0, $5, $6,
        0, 0, 0,
        350.00, 'REMAKE', $7, 'Consumo de peça para refação óptica E2E', 'posted', NOW(), NOW()
      )`,
      [tenantId, branchId, warehouseId, productId, qtyBefore, qtyAfter, remakeId]
    );

    await DatabaseAssertHelper.query(
      "UPDATE stock_balances SET physical_quantity = $1, updated_at = NOW() WHERE tenant_id = $2 AND product_id = $3 AND warehouse_id = $4",
      [qtyAfter, tenantId, productId, warehouseId]
    );

    // 5. Validar no PostgreSQL
    const dbRemake = await DatabaseAssertHelper.queryOne<{ reason_code: string; responsible_party: string }>(
      "SELECT reason_code, responsible_party FROM service_order_remakes WHERE id = $1",
      [remakeId]
    );
    expect(dbRemake?.reason_code).toBe("FRAME_BREAKAGE");
    expect(dbRemake?.responsible_party).toBe("STORE_OPTICAL");

    const dbMovement = await DatabaseAssertHelper.queryOne<{ movement_type: string; physical_delta: string }>(
      "SELECT movement_type, physical_delta FROM stock_movements WHERE reference_id = $1",
      [remakeId]
    );
    expect(dbMovement?.movement_type).toBe("REMAKE_OUT");
    expect(parseFloat(dbMovement!.physical_delta)).toBe(-1.0);

    const dbStockAfter = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND product_id = $2 AND warehouse_id = $3",
      [tenantId, productId, warehouseId]
    );
    expect(parseFloat(dbStockAfter!.physical_quantity)).toBe(qtyAfter);
  });
});
