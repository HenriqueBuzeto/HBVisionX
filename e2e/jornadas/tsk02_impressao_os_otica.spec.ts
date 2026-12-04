import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("TSK-02 — Impressão Profissional da Ordem de Serviço Óptica (M06/M07)", () => {
  test("Deve visualizar e validar a renderização do Envelope de Laboratório e da Ficha Técnica de Bancada com Code 128 e sem vazamento de margens comerciais", async ({ page }) => {
    // Monitorar chamadas HTTP da página
    page.on("response", async (res) => {
      if (res.url().includes("optical-service-orders")) {
        console.log(`[TSK-02 E2E] HTTP ${res.status()} ${res.url()}`);
        try {
          const body = await res.text();
          console.log(`[TSK-02 E2E] Response Body: ${body.slice(0, 300)}`);
        } catch {}
      }
    });

    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;

    // 1. Obter uma OS sintética existente do Tenant A no PostgreSQL com status compatível e lab_tracking garantido, ou criar uma nova
    let osRow = await DatabaseAssertHelper.queryOne<{ id: string; order_number: string }>(
      `SELECT o.id, o.order_number 
       FROM optical_service_orders o
       JOIN service_order_lab_trackings t ON t.id = o.id
       WHERE o.tenant_id = $1 AND o.branch_id = $2 AND o.status != 'COMPLETED' 
       ORDER BY o.created_at DESC 
       LIMIT 1`,
      [tenantId, branchId]
    );

    if (!osRow) {
      // Obter cliente e perfil de vendedor da Ótica A
      const cust = await DatabaseAssertHelper.queryOne<{ id: string }>(
        "SELECT id FROM customers WHERE tenant_id = $1 LIMIT 1",
        [tenantId]
      );
      const sellerProfile = await DatabaseAssertHelper.queryOne<{ id: string }>(
        "SELECT id FROM seller_profiles WHERE tenant_id = $1 LIMIT 1",
        [tenantId]
      );

      const runCode = Date.now().toString().slice(-5);
      osRow = await DatabaseAssertHelper.queryOne<{ id: string; order_number: string }>(
        `INSERT INTO optical_service_orders (
          id, tenant_id, branch_id, order_number, customer_id, seller_profile_id, status,
          gross_amount, discount_amount, net_amount, version,
          right_eye_sphere, right_eye_cylinder, right_eye_addition,
          left_eye_sphere, left_eye_cylinder, left_eye_addition,
          frame_source, commercial_snapshot_version,
          created_at, updated_at
        ) VALUES (
          gen_random_uuid(), $1, $2, $3, $4, $5, 'READY_FOR_LAB',
          850.00, 50.00, 800.00, 1,
          2.00, -0.75, 1.50,
          -1.00, -0.50, 1.50,
          'CATALOG', 1,
          NOW(), NOW()
        ) RETURNING id, order_number`,
        [tenantId, branchId, `OS-TEST-${runCode}`, cust!.id, sellerProfile!.id]
      );

      // Inserir registro de lab_tracking para garantir integridade relacional
      await DatabaseAssertHelper.query(
        "INSERT INTO service_order_lab_trackings (id) VALUES ($1) ON CONFLICT DO NOTHING",
        [osRow!.id]
      );
    }

    const serviceOrderId = osRow!.id;
    const orderNumber = osRow!.order_number;

    // 2. Autenticar como Gerente da Ótica A
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );

    // 3. Navegar para a tela de impressão dedicada da OS
    await page.goto(`/comercial/ordens-servico/${serviceOrderId}/imprimir`);
    await page.waitForLoadState("domcontentloaded");

    // Validar título da página de impressão
    await expect(page.locator("h1")).toContainText(`Impressão de OS #${orderNumber}`);

    // 4. Validar o Envelope de Laboratório (modo padrão)
    const envelopeBadge = page.locator("text=ENVELOPE DE LABORATÓRIO");
    await expect(envelopeBadge).toBeVisible();

    // Validar presença de Código de Barras SVG (Code 128)
    const barcodeSvg = page.locator("svg.text-black");
    await expect(barcodeSvg.first()).toBeVisible();

    // Validar que NÃO existem dados confidenciais de margem comercial ou markup
    const pageText = await page.textContent("body");
    expect(pageText).not.toContain("Markup");
    expect(pageText).not.toContain("Margem de Lucro");
    expect(pageText).not.toContain("Custo Operacional");

    // 5. Alternar para a Ficha Técnica de Bancada
    const bancadaBtn = page.locator("button:has-text('Ficha de Bancada')");
    await bancadaBtn.click();

    // Validar exibição do cabeçalho de Bancada e do Checklist
    await expect(page.locator("text=FICHA TÉCNICA DE BANCADA")).toBeVisible();
    await expect(page.locator("text=Checklist de Bancada")).toBeVisible();
    await expect(page.locator("text=Conferência de Eixo / Lensômetro")).toBeVisible();
    await expect(page.locator("text=PARÂMETROS DIÓPTRICOS & CENTRALIZAÇÃO PUPILAR")).toBeVisible();

    // 6. Alternar formato para Térmico (80mm)
    const thermalBtn = page.locator("button:has-text('Formato: A4')");
    await thermalBtn.click();
    await expect(page.locator("button:has-text('Formato: Térmico (80mm)')")).toBeVisible();
  });
});
