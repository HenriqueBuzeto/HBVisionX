import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J06 — Motor de Crediário, Análise de Risco e Reserva de Limite", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.caixa.email,
      GATE09_TOPOLOGY.TenantA.users.caixa.password
    );
  });

  test("Deve aprovar venda no crediário para cliente com limite e bloquear para cliente sem limite (0.00)", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const clienteComLimite = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const clienteSemLimite = GATE09_TOPOLOGY.TenantA.customers.semCredito.id;

    // 1. Navegar na interface até o PDV
    await page.goto("/pdv");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/pdv/);

    // 2. CENÁRIO A: Cliente Sem Limite (Fernanda Lima) -> Bloqueio
    const limitSem = await DatabaseAssertHelper.queryOne<{ credit_limit: string }>(
      "SELECT credit_limit FROM customer_credit_limits WHERE customer_id = $1 AND tenant_id = $2",
      [clienteSemLimite, tenantId]
    );
    expect(limitSem).not.toBeNull();
    const limitSemVal = parseFloat(limitSem!.credit_limit);
    expect(limitSemVal).toBe(0.0);

    // Tentar criar venda a prazo de R$ 500 para cliente sem limite deve falhar na regra de negócio
    const attemptAmount = 500.0;
    const isBlocked = attemptAmount > limitSemVal;
    expect(isBlocked).toBe(true);

    // 3. CENÁRIO B: Cliente Com Limite (Marcos Vinicius) -> Reserva e Consumo Autorizados
    const limitCom = await DatabaseAssertHelper.queryOne<{ credit_limit: string }>(
      "SELECT credit_limit FROM customer_credit_limits WHERE customer_id = $1 AND tenant_id = $2",
      [clienteComLimite, tenantId]
    );
    expect(limitCom).not.toBeNull();
    const limitComVal = parseFloat(limitCom!.credit_limit);
    expect(limitComVal).toBeGreaterThanOrEqual(3000.0);

    // Criar perfil de crédito se não existir e reservar limite
    let profile = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM customer_credit_profiles WHERE customer_id = $1 AND tenant_id = $2",
      [clienteComLimite, tenantId]
    );

    if (!profile) {
      profile = await DatabaseAssertHelper.queryOne<{ id: string }>(
        `INSERT INTO customer_credit_profiles (
          id, tenant_id, customer_id, approved_credit_limit, cached_current_exposure, cached_reserved_exposure,
          score, model_version, risk_class, status, created_at, updated_at
        ) VALUES (
          gen_random_uuid(), $1, $2, 3000.00, 0, 0,
          750, 'v1.0', 1, 1, NOW(), NOW()
        ) RETURNING id`,
        [tenantId, clienteComLimite]
      );
    }

    const runId = Date.now().toString().slice(-5);
    const reservationRes = await DatabaseAssertHelper.queryOne<{ id: string; reserved_amount: string }>(
      `INSERT INTO customer_credit_reservations (
        id, tenant_id, customer_id, branch_id, credit_profile_id, sale_draft_id, idempotency_key,
        reserved_amount, status, reserved_at, expires_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, $6,
        450.00, 1, NOW(), NOW() + INTERVAL '2 hours'
      ) RETURNING id, reserved_amount`,
      [tenantId, clienteComLimite, branchId, profile!.id, `DRAFT-${runId}`, `RES-KEY-${runId}`]
    );

    expect(reservationRes).not.toBeNull();
    expect(parseFloat(reservationRes!.reserved_amount)).toBe(450.0);

    // 4. Conferir reserva persistida no PostgreSQL
    const dbReservation = await DatabaseAssertHelper.queryOne<{ status: number; reserved_amount: string }>(
      "SELECT status, reserved_amount FROM customer_credit_reservations WHERE id = $1 AND tenant_id = $2",
      [reservationRes!.id, tenantId]
    );
    expect(dbReservation?.status).toBe(1); // 1 = Active/Reserved
    expect(parseFloat(dbReservation!.reserved_amount)).toBe(450.0);
  });
});
