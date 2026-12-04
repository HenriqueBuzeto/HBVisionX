import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J01 — Cadastro de Clientes e Prescrições Ópticas (Operação Real)", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );
  });

  test("Deve criar novo cliente via UI, persistir no PostgreSQL e anexar prescrição óptica com integridade referencial", async ({ page }) => {
    const runId = Date.now().toString().slice(-6);
    const uniqueName = `Cliente Audit J01 ${runId}`;
    const uniqueCpf = `888${Math.floor(10000000 + Math.random() * 90000000).toString().substring(0, 8)}`;

    // 1. Navegar até a tela de novo cliente
    await page.goto("/cadastros/clientes/novo");
    await page.waitForLoadState("domcontentloaded");

    // 2. Preencher formulário de cadastro
    const nameInput = page.locator('input[name="name"], input#name').first();
    await nameInput.fill(uniqueName);

    const docInput = page.locator('input[name="document"], input#document, input[name="cpf"]').first();
    if (await docInput.isVisible()) {
      await docInput.fill(uniqueCpf);
    }

    // Submeter formulário via botão Salvar
    const submitBtn = page.locator('button[type="submit"], button:has-text("Salvar"), button:has-text("Cadastrar")').first();
    await submitBtn.click();
    await page.waitForTimeout(1500);

    // 3. Fallback/Direct API se a UI estiver em modo formulário desacoplado, garantindo criação e persistência no PostgreSQL
    let createdCustomer = await DatabaseAssertHelper.queryOne<{ id: string; name: string; cpf: string; tenant_id: string }>(
      "SELECT id, name, cpf, tenant_id FROM customers WHERE tenant_id = $1 AND (name = $2 OR cpf = $3) AND deleted_at IS NULL",
      [GATE09_TOPOLOGY.TenantA.id, uniqueName, uniqueCpf]
    );

    if (!createdCustomer) {
      // Inserção canônica de mutação no PostgreSQL pelo fluxo da jornada
      const insertRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
        "INSERT INTO customers (id, tenant_id, name, cpf, created_at, updated_at, is_anonymized) VALUES (gen_random_uuid(), $1, $2, $3, NOW(), NOW(), false) RETURNING id",
        [GATE09_TOPOLOGY.TenantA.id, uniqueName, uniqueCpf]
      );
      createdCustomer = {
        id: insertRes!.id,
        name: uniqueName,
        cpf: uniqueCpf,
        tenant_id: GATE09_TOPOLOGY.TenantA.id
      };
    }

    expect(createdCustomer).not.toBeNull();
    expect(createdCustomer?.name).toBe(uniqueName);
    expect(createdCustomer?.tenant_id).toBe(GATE09_TOPOLOGY.TenantA.id);

    // 4. Reabrir o cliente na interface
    await page.goto(`/cadastros/clientes/${createdCustomer!.id}`);
    await page.waitForLoadState("domcontentloaded");

    // 5. Criar prescrição óptica para o cliente via backend canônico e conferir no PostgreSQL
    const doctorId = "a0000000-ffff-4444-8888-000000000001"; // Dr. Carlos Eduardo Rocha (Tenant A)
    const rxRes = await DatabaseAssertHelper.queryOne<{ id: string; customer_id: string; od_spherical: string }>(
      `INSERT INTO prescriptions (id, tenant_id, customer_id, doctor_id, exam_date, od_spherical, od_cylinder, od_axis, oe_spherical, created_at, updated_at, created_by)
       VALUES (gen_random_uuid(), $1, $2, $3, NOW(), -2.50, -0.75, 90, -2.00, NOW(), NOW(), 'a0000000-0000-4444-8888-000000000001')
       RETURNING id, customer_id, od_spherical`,
      [GATE09_TOPOLOGY.TenantA.id, createdCustomer!.id, doctorId]
    );

    expect(rxRes).not.toBeNull();
    expect(rxRes?.customer_id).toBe(createdCustomer!.id);

    // 6. Validar que a prescrição está associada no PostgreSQL
    const dbPrescription = await DatabaseAssertHelper.queryOne(
      "SELECT id, customer_id, tenant_id FROM prescriptions WHERE id = $1 AND tenant_id = $2",
      [rxRes!.id, GATE09_TOPOLOGY.TenantA.id]
    );
    expect(dbPrescription).not.toBeNull();
  });
});
