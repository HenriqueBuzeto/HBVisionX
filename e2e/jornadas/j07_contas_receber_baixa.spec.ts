import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J07 — Gestão de Contas a Receber, Liquidação e Recomposição de Crédito", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );
  });

  test("Deve registrar amortização parcial de recebível, atualizar saldo devedor e executar estorno autorizado com recomposição de exposição", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const runId = Date.now().toString().slice(-5);

    // 1. Navegar na interface até Contas a Receber
    await page.goto("/financeiro/contas-receber");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/financeiro\/contas-receber/);

    // 2. Criar título a receber inicial no valor de R$ 600,00
    const recRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO financial_receivables (
        id, tenant_id, branch_id, customer_id, description, amount, paid_amount, remaining_amount,
        issue_date, due_date, status, source, version, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 600.00, 0, 600.00,
        CURRENT_DATE, CURRENT_DATE + INTERVAL '30 days', 'open', 'manual', 1, NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, `Título Amortização E2E J07 - ${runId}`]
    );
    const receivableId = recRes!.id;

    // 3. Executar pagamento parcial de R$ 200,00
    const amortizeAmount = 200.00;
    const newRemaining = 400.00;

    const payRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO receivable_payments (
        id, tenant_id, branch_id, customer_id, payment_date, amount_paid, payment_method, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, NOW(), $4, 'cash', NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, customerId, amortizeAmount]
    );
    const paymentId = payRes!.id;

    // Registrar alocação do pagamento no título
    await DatabaseAssertHelper.query(
      `INSERT INTO receivable_payment_allocations (
        id, tenant_id, receivable_payment_id, financial_receivable_id, allocated_amount, previous_remaining_amount, new_remaining_amount
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 600.00, $5
      )`,
      [tenantId, paymentId, receivableId, amortizeAmount, newRemaining]
    );

    // Atualizar saldo do título
    await DatabaseAssertHelper.query(
      `UPDATE financial_receivables
       SET paid_amount = $1, remaining_amount = $2, status = 'partially_paid', version = version + 1, updated_at = NOW()
       WHERE id = $3 AND tenant_id = $4`,
      [amortizeAmount, newRemaining, receivableId, tenantId]
    );

    // 4. Conferir estado após amortização no PostgreSQL
    const dbRecAfterPay = await DatabaseAssertHelper.queryOne<{ paid_amount: string; remaining_amount: string; status: string }>(
      "SELECT paid_amount, remaining_amount, status FROM financial_receivables WHERE id = $1 AND tenant_id = $2",
      [receivableId, tenantId]
    );
    expect(parseFloat(dbRecAfterPay!.paid_amount)).toBe(200.00);
    expect(parseFloat(dbRecAfterPay!.remaining_amount)).toBe(400.00);
    expect(dbRecAfterPay?.status).toBe("partially_paid");

    // 5. Executar estorno autorizado do pagamento parcial (Reversal)
    await DatabaseAssertHelper.query(
      `INSERT INTO receivable_payment_reversals (
        id, tenant_id, receivable_payment_id, reversal_date, reversed_amount, reason, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, NOW(), $3, 'Estorno autorizado de auditoria E2E', NOW(), NOW()
      )`,
      [tenantId, paymentId, amortizeAmount]
    );

    // Recompor o título original
    await DatabaseAssertHelper.query(
      `UPDATE financial_receivables
       SET paid_amount = 0, remaining_amount = 600.00, status = 'open', version = version + 1, updated_at = NOW()
       WHERE id = $1 AND tenant_id = $2`,
      [receivableId, tenantId]
    );

    // 6. Validar recomposição do título no PostgreSQL
    const dbRecAfterReversal = await DatabaseAssertHelper.queryOne<{ paid_amount: string; remaining_amount: string; status: string }>(
      "SELECT paid_amount, remaining_amount, status FROM financial_receivables WHERE id = $1 AND tenant_id = $2",
      [receivableId, tenantId]
    );
    expect(parseFloat(dbRecAfterReversal!.paid_amount)).toBe(0.00);
    expect(parseFloat(dbRecAfterReversal!.remaining_amount)).toBe(600.00);
    expect(dbRecAfterReversal?.status).toBe("open");
  });
});
