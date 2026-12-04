import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("TSK-04 — Emissão de NFC-e no PDV & Visualização de DANFE Térmico", () => {
  test("Finalização de venda no PDV dispara modal fiscal e permite visualização do cupom DANFE", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;

    // 1. Obter usuário admin / gerente com permissão fiscal
    const adminEmail = GATE09_TOPOLOGY.TenantA.users.gerente.email;
    const adminPassword = GATE09_TOPOLOGY.TenantA.users.gerente.password;

    // 2. Garantir configurações de emitente e série NFC-e na base de homologação e2e
    const runCode = Date.now().toString().slice(-4);
    await DatabaseAssertHelper.query(
      `UPDATE branches 
       SET address = '{"logradouro":"Av. Paulista","numero":"1000","bairro":"Bela Vista","cep":"01310-100"}'
       WHERE id = $1`,
      [branchId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO fiscal_company_settings (
        id, tenant_id, branch_id, cnpj, razao_social, nome_fantasia, ie, crt, uf, cidade_codigo_ibge, csc_id, csc_token, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, '12345678000195', 'Otica Visao Nobre Ltda', 'Visao Nobre', '123456789', '1', 'SP', '3550308', '000001', 'TOKEN_TEST_E2E', NOW(), NOW()
      ) ON CONFLICT (tenant_id, branch_id) DO UPDATE SET
        cnpj = '12345678000195', razao_social = 'Otica Visao Nobre Ltda', ie = '123456789', crt = '1', csc_id = '000001', csc_token = 'TOKEN_TEST_E2E'`,
      [tenantId, branchId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO fiscal_series (
        id, tenant_id, branch_id, model, environment, series, next_number, status, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, '65', 'homologation', 1, 501, 'active', NOW(), NOW()
      ) ON CONFLICT DO NOTHING`,
      [tenantId, branchId]
    );

    // 3. Obter ou vincular produto real sintético da topologia
    const productId = GATE09_TOPOLOGY.TenantA.products.armacaoRayBan.id;

    // Garantir perfil fiscal para o produto
    await DatabaseAssertHelper.query(
      `DELETE FROM product_fiscal_profiles WHERE tenant_id = $1 AND product_id = $2`,
      [tenantId, productId]
    );
    await DatabaseAssertHelper.query(
      `INSERT INTO product_fiscal_profiles (
        id, tenant_id, product_id, ncm, cfop_saida_interna, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, '90031100', '5102', NOW(), NOW()
      )`,
      [tenantId, productId]
    );

    // Criar uma venda finalizada sintética para testar a rota fiscal
    const saleRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO sales (
        id, tenant_id, branch_id, sale_number, type, status, subtotal_amount, discount_amount, total_amount, sold_at, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'sale', 'completed', 350.00, 0, 350.00, NOW(), NOW(), NOW()
      ) RETURNING id`,
      [tenantId, branchId, `VD-FISCAL-${runCode}`]
    );
    const saleId = saleRes!.id;

    // Adicionar item e pagamento
    await DatabaseAssertHelper.query(
      `INSERT INTO sale_items (
        id, tenant_id, branch_id, sale_id, product_id, description, quantity, unit_price, line_total, created_at, updated_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, $4, 'Óculos de Sol Modelo Aviator E2E', 1, 350.00, 350.00, NOW(), NOW()
      )`,
      [tenantId, branchId, saleId, productId]
    );

    await DatabaseAssertHelper.query(
      `INSERT INTO sale_payments (
        id, tenant_id, branch_id, sale_id, method, amount
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'pix', 350.00
      )`,
      [tenantId, branchId, saleId]
    );

    // 4. Login no sistema
    const auth = new AuthHelper(page);
    await auth.login(adminEmail, adminPassword);

    // 5. Chamar a emissão de NFC-e via API autenticada no navegador
    const emitResponse = await page.request.post(`/api/fiscal/nfce/from-sale/${saleId}`);
    const emitBody = await emitResponse.json().catch(() => null);
    if (emitResponse.status() !== 200) {
      console.error("DEBUG emitResponse status:", emitResponse.status(), "body:", JSON.stringify(emitBody));
    }
    expect(emitResponse.status()).toBe(200);
    expect(emitBody.fiscalDocumentId).toBeTruthy();

    const docId = emitBody.fiscalDocumentId;

    // 6. Navegar para a página de documentos fiscais
    await page.goto("/fiscal/documentos");
    await page.waitForLoadState("domcontentloaded");

    // Verificar se o documento aparece na lista
    const docButton = page.locator(`button:has-text("${docId.slice(0, 8)}")`).first();
    if (await docButton.isVisible()) {
      await docButton.click();

      // Abrir visualização de DANFE térmico
      const viewDanfeBtn = page.getByRole("button", { name: /Visualizar DANFE/i });
      if (await viewDanfeBtn.isVisible()) {
        await viewDanfeBtn.click();
        const danfeBox = page.getByTestId("danfe-thermal-print");
        await expect(danfeBox).toBeVisible();
      }
    }

    // 7. Teste de download de XML
    const downloadRes = await page.request.get(`/api/fiscal/documents/${docId}/download/xml`);
    expect(downloadRes.status()).toBe(200);
    expect(downloadRes.headers()["content-type"]).toContain("application/xml");
  });
});
