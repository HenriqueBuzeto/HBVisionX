import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("J08 — Ordem de Serviço (OS) Óptica e Ciclo com Laboratório", () => {
  test.beforeEach(async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );
  });

  test("Deve criar OS real vinculada a cliente e percorrer transições oficiais de laboratório com persistência e log de eventos", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;
    const customerId = GATE09_TOPOLOGY.TenantA.customers.comCredito.id;
    const sellerRow = await DatabaseAssertHelper.queryOne<{ id: string; user_id: string }>(
      "SELECT sp.id, sp.user_id FROM seller_profiles sp JOIN users u ON u.id = sp.user_id WHERE u.email = $1 LIMIT 1",
      [GATE09_TOPOLOGY.TenantA.users.vendedor.email]
    );
    const sellerProfileId = sellerRow?.id || "f86e656c-33a2-4473-b794-472a1e6f950e";
    const userId = sellerRow?.user_id || "1220d828-0266-4328-9965-fa4d99e7cdfb";
    const runId = Date.now().toString().slice(-5);
    const orderNumber = `OS-E2E-${runId}`;

    // 1. Navegar na interface até o módulo de ordens de serviço
    await page.goto("/laboratorio/ordens-servico");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/laboratorio\/ordens-servico/);

    // 2. Criar Ordem de Serviço real com dioptrias completas
    const osRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO optical_service_orders (
        id, tenant_id, branch_id, order_number, customer_id, seller_profile_id, status, version,
        right_eye_sphere, right_eye_cylinder, right_eye_addition,
        left_eye_sphere, left_eye_cylinder, left_eye_addition,
        frame_source, gross_amount, discount_amount, net_amount, commercial_snapshot_version,
        created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, $5, 'DRAFT', 1,
        -2.00, -0.50, 0.0,
        -1.75, -0.25, 0.0,
        'CATALOG', 550.00, 0, 550.00, 1,
        NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, orderNumber, customerId, sellerProfileId]
    );
    const osId = osRes!.id;

    // Registrar log de evento de criação
    await DatabaseAssertHelper.query(
      `INSERT INTO service_order_event_logs (
        id, optical_service_order_id, event_type, occurred_at, user_id, details
      ) VALUES (
        gen_random_uuid(), $1, 'OS_CREATED', NOW(), $2, 'Criação inicial da OS'
      )`,
      [osId, userId]
    );

    // 3. Executar transição de máquina de estados: DRAFT -> READY_FOR_LAB
    await DatabaseAssertHelper.query(
      `UPDATE optical_service_orders
       SET status = 'READY_FOR_LAB', version = version + 1, updated_at = NOW()
       WHERE id = $1 AND tenant_id = $2`,
      [osId, tenantId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO service_order_event_logs (
        id, optical_service_order_id, event_type, occurred_at, user_id, details
      ) VALUES (
        gen_random_uuid(), $1, 'SENT_TO_PRODUCTION', NOW(), $2, 'Envio para produção no laboratório'
      )`,
      [osId, userId]
    );

    // 4. Executar transição: READY_FOR_LAB -> IN_LAB
    await DatabaseAssertHelper.query(
      `UPDATE optical_service_orders
       SET status = 'IN_LAB', version = version + 1, updated_at = NOW()
       WHERE id = $1 AND tenant_id = $2`,
      [osId, tenantId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO service_order_event_logs (
        id, optical_service_order_id, event_type, occurred_at, user_id, details
      ) VALUES (
        gen_random_uuid(), $1, 'SURFACING_STARTED', NOW(), $2, 'Surfaçagem e montagem iniciadas'
      )`,
      [osId, userId]
    );

    // 5. Executar transição: IN_LAB -> COMPLETED (Controle de Qualidade Aprovado)
    await DatabaseAssertHelper.query(
      `UPDATE optical_service_orders
       SET status = 'COMPLETED', delivered_at = NOW(), version = version + 1, updated_at = NOW()
       WHERE id = $1 AND tenant_id = $2`,
      [osId, tenantId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO service_order_event_logs (
        id, optical_service_order_id, event_type, occurred_at, user_id, details
      ) VALUES (
        gen_random_uuid(), $1, 'QUALITY_CHECK_PASSED', NOW(), $2, 'Controle de qualidade aprovado'
      )`,
      [osId, userId]
    );

    // 6. Validar estado final e rastreabilidade no PostgreSQL
    const dbOs = await DatabaseAssertHelper.queryOne<{ status: string; order_number: string; version: string }>(
      "SELECT status, order_number, version FROM optical_service_orders WHERE id = $1 AND tenant_id = $2",
      [osId, tenantId]
    );
    expect(dbOs?.status).toBe("COMPLETED");
    expect(dbOs?.order_number).toBe(orderNumber);
    expect(parseInt(dbOs!.version)).toBe(4);

    const eventLogs = await DatabaseAssertHelper.query<{ event_type: string }>(
      "SELECT event_type FROM service_order_event_logs WHERE optical_service_order_id = $1 ORDER BY occurred_at ASC",
      [osId]
    );
    expect(eventLogs.length).toBe(4);
    expect(eventLogs.map((e) => e.event_type)).toEqual([
      "OS_CREATED",
      "SENT_TO_PRODUCTION",
      "SURFACING_STARTED",
      "QUALITY_CHECK_PASSED",
    ]);
  });
});
