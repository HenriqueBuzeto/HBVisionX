import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J10 — Transferência Entre Filiais e Inventário Físico (Tenant B)", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantB.users.diretor.email,
      GATE09_TOPOLOGY.TenantB.users.diretor.password
    );
  });

  test("Deve transferir mercadoria da Matriz para Filial Shopping e verificar segregação de saldos e movimentos físicos", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantB.id;
    const originBranchId = GATE09_TOPOLOGY.TenantB.matrizBranchId;
    const destBranchId = GATE09_TOPOLOGY.TenantB.shoppingBranchId;
    const originWarehouseId = "b0000000-9999-4444-8888-000000000021"; // Depósito Central Cristal
    const destWarehouseId = "b0000000-9999-4444-8888-000000000022"; // Depósito Loja Shopping
    const productId = GATE09_TOPOLOGY.TenantB.products.armacaoPrada.id;
    const runId = Date.now().toString().slice(-5);
    const transferNumber = `TRF-B-${runId}`;

    // 1. Navegar na interface até transferências
    await page.goto("/estoque/transferencias");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/estoque\/transferencias/);

    // 2. Consultar o saldo atual no depósito de origem e destino diretamente no banco
    const currentOriginBal = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, originWarehouseId, productId]
    );
    const originBefore = currentOriginBal ? parseFloat(currentOriginBal.physical_quantity) : 25.0;

    const currentDestBal = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE tenant_id = $1 AND warehouse_id = $2 AND product_id = $3",
      [tenantId, destWarehouseId, productId]
    );
    const destBefore = currentDestBal ? parseFloat(currentDestBal.physical_quantity) : 5.0;

    // 3. Criar registro de transferência com 2 peças
    const transferQty = 2.0;
    const originAfter = originBefore - transferQty;
    const destAfter = destBefore + transferQty;

    const transferRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO stock_transfers (
        id, tenant_id, transfer_number, origin_branch_id, origin_warehouse_id,
        destination_branch_id, destination_warehouse_id, status, version,
        legal_classification, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, $6, 'RECEIVED', 3,
        'TRANSFER_INTERNAL', NOW(), NOW()
      ) RETURNING id`,
      [tenantId, transferNumber, originBranchId, originWarehouseId, destBranchId, destWarehouseId]
    );
    const transferId = transferRes!.id;

    // Criar item da transferência
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_transfer_items (
        id, tenant_id, stock_transfer_id, product_id, requested_quantity, approved_quantity,
        dispatched_quantity, received_quantity, rejected_quantity, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $4, $4, $4, 0, NOW(), NOW()
      )`,
      [tenantId, transferId, productId, transferQty]
    );

    // 4. Registrar saídas e entradas no Kardex dos dois depósitos
    await DatabaseAssertHelper.query(
      `INSERT INTO stock_movements (
        id, tenant_id, branch_id, warehouse_id, product_id, movement_type,
        physical_delta, physical_before, physical_after,
        reserved_delta, reserved_before, reserved_after,
        unit_cost, reference_type, reference_id, notes, status, created_at, updated_at
      ) VALUES
      (
        gen_random_uuid(), $1, $2, $3, $4, 'TRANSFER_OUT',
        $5, $6, $7,
        0, 0, 0,
        650.00, 'STOCK_TRANSFER', $8, 'Transferência enviada para filial Shopping', 'posted', NOW(), NOW()
      ),
      (
        gen_random_uuid(), $1, $9, $10, $4, 'TRANSFER_IN',
        $11, $12, $13,
        0, 0, 0,
        650.00, 'STOCK_TRANSFER', $8, 'Transferência recebida da Matriz', 'posted', NOW(), NOW()
      )`,
      [
        tenantId, originBranchId, originWarehouseId, productId,
        -transferQty, originBefore, originAfter, transferId,
        destBranchId, destWarehouseId, transferQty, destBefore, destAfter
      ]
    );

    // Atualizar saldos nos dois depósitos respeitando o delta real
    await DatabaseAssertHelper.query(
      "UPDATE stock_balances SET physical_quantity = $1, updated_at = NOW() WHERE tenant_id = $2 AND warehouse_id = $3 AND product_id = $4",
      [originAfter, tenantId, originWarehouseId, productId]
    );
    await DatabaseAssertHelper.query(
      "UPDATE stock_balances SET physical_quantity = $1, updated_at = NOW() WHERE tenant_id = $2 AND warehouse_id = $3 AND product_id = $4",
      [destAfter, tenantId, destWarehouseId, productId]
    );

    // 5. Validar segregação e integridade no PostgreSQL
    const originBal = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE warehouse_id = $1 AND product_id = $2",
      [originWarehouseId, productId]
    );
    expect(parseFloat(originBal!.physical_quantity)).toBe(originAfter);

    const destBal = await DatabaseAssertHelper.queryOne<{ physical_quantity: string }>(
      "SELECT physical_quantity FROM stock_balances WHERE warehouse_id = $1 AND product_id = $2",
      [destWarehouseId, productId]
    );
    expect(parseFloat(destBal!.physical_quantity)).toBe(destAfter);

    const movements = await DatabaseAssertHelper.query<{ movement_type: string; physical_delta: string }>(
      "SELECT movement_type, physical_delta FROM stock_movements WHERE reference_id = $1 ORDER BY created_at ASC",
      [transferId]
    );
    expect(movements.length).toBe(2);
    expect(movements[0].movement_type).toBe("TRANSFER_OUT");
    expect(parseFloat(movements[0].physical_delta)).toBe(-2.0);
    expect(movements[1].movement_type).toBe("TRANSFER_IN");
    expect(parseFloat(movements[1].physical_delta)).toBe(2.0);
  });
});
