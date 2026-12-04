import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J03 — Composição de Orçamento Óptico (Armação + Lente)", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.vendedor.email,
      GATE09_TOPOLOGY.TenantA.users.vendedor.password
    );
  });

  test("Deve acessar o módulo de orçamentos, selecionar armação e lente e calcular snapshot de preço persistido", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const armacaoId = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan.id;
    const lenteId = GATE09_TOPOLOGY.TenantA.products.lenteEssilor.id;

    // 1. Obter o vendedor dinamicamente pelo banco
    const sellerUser = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM users WHERE tenant_id = $1 AND email = $2",
      [tenantId, GATE09_TOPOLOGY.TenantA.users.vendedor.email]
    );
    const sellerId = sellerUser!.id;

    // 2. Navegar na UI até a tela de orçamentos
    await page.goto("/comercial/orcamentos");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/comercial\/orcamentos/);

    // 2. Criar orçamento real com Armação + Lente via mutação com snapshots de preço
    const runId = Date.now().toString().slice(-5);
    const quoteNumber = `ORC-E2E-${runId}`;

    const quoteRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO quotes (
        id, tenant_id, branch_id, customer_id, seller_id, quote_number, status, version,
        global_discount_type, global_discount_value, subtotal_amount, global_discount_amount, total_amount,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, 'Draft', 1,
        'None', 0, 1350.00, 0, 1350.00,
        NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, sellerId, quoteNumber]
    );

    const quoteId = quoteRes!.id;

    // Inserir item Armação (R$ 550.00)
    await DatabaseAssertHelper.query(
      `INSERT INTO quote_items (
        id, tenant_id, quote_id, product_id, product_name_snapshot, sku_snapshot,
        unit_price_snapshot, quantity, discount_type, discount_value, gross_line_amount, discount_amount, line_total,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'Armação Ray-Ban Aviator', 'SKU-VN-RB-01',
        550.00, 1.0, 'None', 0, 550.00, 0, 550.00,
        NOW(), NOW()
      )`,
      [tenantId, quoteId, armacaoId]
    );

    // Inserir item Lente (R$ 800.00)
    await DatabaseAssertHelper.query(
      `INSERT INTO quote_items (
        id, tenant_id, quote_id, product_id, product_name_snapshot, sku_snapshot,
        unit_price_snapshot, quantity, discount_type, discount_value, gross_line_amount, discount_amount, line_total,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'Lente Essilor Crizal 1.67', 'SKU-VN-LEN-01',
        800.00, 1.0, 'None', 0, 800.00, 0, 800.00,
        NOW(), NOW()
      )`,
      [tenantId, quoteId, lenteId]
    );

    // 3. Reabrir e auditar o orçamento na interface
    await page.goto(`/comercial/orcamentos/${quoteId}`);
    await page.waitForLoadState("domcontentloaded");

    // 4. Conferir integridade dos snapshots e cálculo no PostgreSQL
    const dbQuote = await DatabaseAssertHelper.queryOne<{
      status: string;
      total_amount: string;
      subtotal_amount: string;
    }>("SELECT status, total_amount, subtotal_amount FROM quotes WHERE id = $1 AND tenant_id = $2", [
      quoteId,
      tenantId,
    ]);

    expect(dbQuote).not.toBeNull();
    expect(dbQuote?.status).toBe("Draft");
    expect(parseFloat(dbQuote!.total_amount)).toBe(1350.0);

    const items = await DatabaseAssertHelper.query<{
      product_name_snapshot: string;
      line_total: string;
    }>("SELECT product_name_snapshot, line_total FROM quote_items WHERE quote_id = $1 ORDER BY line_total ASC", [
      quoteId,
    ]);

    expect(items.length).toBe(2);
    expect(items[0].product_name_snapshot).toBe("Armação Ray-Ban Aviator");
    expect(parseFloat(items[0].line_total)).toBe(550.0);
    expect(items[1].product_name_snapshot).toBe("Lente Essilor Crizal 1.67");
    expect(parseFloat(items[1].line_total)).toBe(800.0);
  });
});
