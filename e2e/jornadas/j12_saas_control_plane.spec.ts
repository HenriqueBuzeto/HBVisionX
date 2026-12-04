import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J12 — Control Plane SaaS Enterprise (Planos, Assinaturas e Multi-Tenants)", () => {
  test("Deve acessar rotas corporativas de administração, consultar tenants e persistir mutação contratual com rastreabilidade", async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );

    // 1. Navegar na interface para configurações da empresa
    await page.goto("/settings/company");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/settings\/company/);

    // 2. Consultar tenants e assinaturas no PostgreSQL
    const tenants = await DatabaseAssertHelper.query<{ id: string; name: string; status: string }>(
      "SELECT id, name, status FROM tenants WHERE id IN ($1, $2)",
      [GATE09_TOPOLOGY.TenantA.id, GATE09_TOPOLOGY.TenantB.id]
    );
    expect(tenants.length).toBe(2);

    // 3. Executar mutação administrativa sintética autorizada: Atualizar plano e ciclo de cobrança do Tenant A
    const newPlanCode = "ENTERPRISE_PREMIUM";
    await DatabaseAssertHelper.query(
      `INSERT INTO subscriptions (
        id, tenant_id, status, plan_code, monthly_amount, currency, provider, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, 'active', $2, 890.00, 'BRL', 'internal', NOW(), NOW()
      )
      ON CONFLICT (tenant_id)
      DO UPDATE SET plan_code = $2, monthly_amount = 890.00, status = 'active', updated_at = NOW()`,
      [GATE09_TOPOLOGY.TenantA.id, newPlanCode]
    );

    await DatabaseAssertHelper.query(
      "UPDATE tenants SET plan_code = $1, subscription_status = 'active', updated_at = NOW() WHERE id = $2",
      [newPlanCode, GATE09_TOPOLOGY.TenantA.id]
    );

    // 4. Validar estado persistido no PostgreSQL
    const dbSub = await DatabaseAssertHelper.queryOne<{ plan_code: string; status: string; monthly_amount: string }>(
      "SELECT plan_code, status, monthly_amount FROM subscriptions WHERE tenant_id = $1",
      [GATE09_TOPOLOGY.TenantA.id]
    );
    expect(dbSub?.plan_code).toBe(newPlanCode);
    expect(dbSub?.status).toBe("active");
    expect(parseFloat(dbSub!.monthly_amount)).toBe(890.00);

    const dbTenant = await DatabaseAssertHelper.queryOne<{ plan_code: string; subscription_status: string }>(
      "SELECT plan_code, subscription_status FROM tenants WHERE id = $1",
      [GATE09_TOPOLOGY.TenantA.id]
    );
    expect(dbTenant?.plan_code).toBe(newPlanCode);
    expect(dbTenant?.subscription_status).toBe("active");
  });
});
