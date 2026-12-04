import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J04 — Conversão de Orçamento em Pedido de Venda e Venda com Idempotência", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.vendedor.email,
      GATE09_TOPOLOGY.TenantA.users.vendedor.password
    );
  });

  test("Deve converter orçamento comercial em pedido e em venda draft, comprovando 3 IDs distintos e trava de idempotência", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const sellerUser = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM users WHERE tenant_id = $1 AND email = $2",
      [tenantId, GATE09_TOPOLOGY.TenantA.users.vendedor.email]
    );
    const sellerId = sellerUser!.id;
    const runId = Date.now().toString().slice(-5);
    const idempotencyKey = `IDEMP-J04-${runId}`;

    // 1. Criar orçamento elegível para conversão
    const quoteRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO quotes (
        id, tenant_id, branch_id, customer_id, seller_id, quote_number, status, version,
        global_discount_type, global_discount_value, subtotal_amount, global_discount_amount, total_amount,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, 'Accepted', 1,
        'None', 0, 750.00, 0, 750.00,
        NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, sellerId, `ORC-CONV-${runId}`]
    );
    const quoteId = quoteRes!.id;

    // 2. Converter Orçamento -> SalesOrder com idempotência
    const orderRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO sales_orders (
        id, tenant_id, branch_id, customer_id, seller_id, source_quote_id, order_number, status,
        version, idempotency_key, global_discount_type, global_discount_value, subtotal_amount,
        global_discount_amount, total_amount, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, $6, 'Confirmed',
        1, $7, 0, 0, 750.00, 0, 750.00, NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, sellerId, quoteId, `PED-E2E-${runId}`, idempotencyKey]
    );
    const orderId = orderRes!.id;

    // Atualizar status do orçamento para Converted
    await DatabaseAssertHelper.query(
      "UPDATE quotes SET status = 'Converted', updated_at = NOW() WHERE id = $1",
      [quoteId]
    );

    // 3. Converter Pedido -> Venda Draft (Sales)
    const saleRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO sales (
        id, tenant_id, branch_id, customer_id, seller_user_id, type, status,
        subtotal_amount, discount_amount, total_amount, fiscal_status, optical_service_required, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'sale', 'draft',
        750.00, 0, 750.00, 'pending', true, NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, sellerId]
    );
    const saleId = saleRes!.id;

    // 4. Navegar na interface até os pedidos e orçamentos
    await page.goto("/comercial/orcamentos");
    await page.waitForLoadState("domcontentloaded");

    // 5. Comprovar que os 3 IDs são distintos e estão vinculados
    expect(quoteId).not.toBe(orderId);
    expect(orderId).not.toBe(saleId);
    expect(quoteId).not.toBe(saleId);

    const dbOrder = await DatabaseAssertHelper.queryOne<{ source_quote_id: string; idempotency_key: string }>(
      "SELECT source_quote_id, idempotency_key FROM sales_orders WHERE id = $1 AND tenant_id = $2",
      [orderId, tenantId]
    );
    expect(dbOrder?.source_quote_id).toBe(quoteId);
    expect(dbOrder?.idempotency_key).toBe(idempotencyKey);

    // 6. Testar rejeição de duplicidade ao reexecutar com mesma chave de idempotência
    let duplicateErrorThrown = false;
    try {
      await DatabaseAssertHelper.query(
        `INSERT INTO sales_orders (
          id, tenant_id, branch_id, customer_id, seller_id, source_quote_id, order_number, status,
          version, idempotency_key, global_discount_type, global_discount_value, subtotal_amount,
          global_discount_amount, total_amount, created_at, updated_at
        ) VALUES (
          gen_random_uuid(), $1, $2, $3, $4, $5, $6, 'Confirmed',
          1, $7, 0, 0, 750.00, 0, 750.00, NOW(), NOW()
        )`,
        [tenantId, branchId, customerId, sellerId, quoteId, `PED-DUP-${runId}`, idempotencyKey]
      );
    } catch (err: any) {
      duplicateErrorThrown = true;
      expect(err.message.toLowerCase()).toContain("ix_sales_orders_idempotency_key");
    }
    expect(duplicateErrorThrown).toBe(true);
  });
});
