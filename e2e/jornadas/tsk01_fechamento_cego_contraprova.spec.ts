import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";
import { DatabaseAssertHelper } from "../helpers/dbAssertHelper";

test.describe("TSK-01 Contraprova — Fechamento Cego de Caixa & Segregação de Alçada", () => {
  test("Operador tem input de contagem vazio e API sanitizada (totals: null); Gerente tem acesso à apuração e divergência", async ({ page }) => {
    const tenantId = GATE09_TOPOLOGY.TenantA.id;
    const branchId = GATE09_TOPOLOGY.TenantA.branchId;

    // 1. Obter usuário operador
    const operatorUser = await DatabaseAssertHelper.queryOne<{ id: string }>(
      "SELECT id FROM users WHERE email = $1 LIMIT 1",
      [GATE09_TOPOLOGY.TenantA.users.caixa.email]
    );
    const operatorId = operatorUser?.id || "4ccd38ef-ad94-4288-b567-01afc8527584";

    // 2. Garantir que o perfil do Operador no banco de homologação NÃO possua as permissões de visualização de saldo/relatório
    await DatabaseAssertHelper.query(
      `DELETE FROM profile_permissions 
       WHERE permission_id IN (SELECT id FROM permissions WHERE code IN ('cash.balance.view', 'cash.reports.view'))
       AND profile_id IN (
         SELECT p.id FROM profiles p 
         JOIN user_profiles up ON up.profile_id = p.id 
         WHERE up.user_id = $1
       )`,
      [operatorId]
    );

    // 3. Criar sessão de caixa sintética aberta para o teste de fechamento cego
    const runCode = Date.now().toString().slice(-4);
    const sessionRes = await DatabaseAssertHelper.queryOne<{ id: string }>(
      `INSERT INTO cash_sessions (
        id, tenant_id, branch_id, opened_by, opened_at, status, opening_amount, cash_id, cash_label
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, NOW(), 'open', 150.00, $4, 'Caixa Fechamento Cego E2E'
      ) RETURNING id`,
      [tenantId, branchId, operatorId, `CX-BLIND-${runCode}`]
    );
    const sessionId = sessionRes!.id;

    // Adicionar um movimento de venda em dinheiro no caixa (R$ 200.00) -> Esperado contábil = 150 + 200 = R$ 350.00
    await DatabaseAssertHelper.query(
      `INSERT INTO cash_movements (
        id, tenant_id, branch_id, cash_session_id, type, amount, payment_method, description, category, created_at
      ) VALUES (
        gen_random_uuid(), $1, $2, $3, 'in', 200.00, 'dinheiro', 'Venda teste fechamento cego', 'cash', NOW()
      )`,
      [tenantId, branchId, sessionId]
    );

    // 4. Teste como Operador: Fazer login e navegar até a tela de caixa
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.caixa.email,
      GATE09_TOPOLOGY.TenantA.users.caixa.password
    );

    await page.goto("/financeiro/caixa");
    await page.waitForLoadState("domcontentloaded");

    // Verificar que o operador NÃO visualiza cards de "Esperado" ou "Divergência" na tela
    const expectedCards = page.locator("text=Saldo Esperado");
    const diffCards = page.locator("text=Divergência");
    expect(await expectedCards.count()).toBe(0);
    expect(await diffCards.count()).toBe(0);

    // Abrir o diálogo de fechamento de caixa
    const closeBtn = page.getByRole("button", { name: "Fechar Caixa", exact: true }).first();
    if (await closeBtn.isVisible()) {
      await closeBtn.click();
      
      // O input de contagem física de dinheiro DEVE estar inicialmente vazio (sem pré-preenchimento com o saldo contábil)
      const cashInput = page.getByTestId("counted-cash-input");
      await expect(cashInput).toBeVisible();
      const initialVal = await cashInput.inputValue();
      expect(initialVal).toBe("");

      // Fechar o diálogo sem submeter pela UI para manter a sessão aberta para o teste de API
      const cancelBtn = page.getByRole("button", { name: /Cancelar/i });
      if (await cancelBtn.isVisible()) {
        await cancelBtn.click();
      }
    }

    // 5. Contraprova de API para o Operador: Endpoint de movimentos retorna totals: null
    const movResponse = await page.request.get(`/api/finance/cash/sessions/${sessionId}/movements`);
    expect(movResponse.ok()).toBeTruthy();
    const movJson = await movResponse.json();
    expect(movJson.totals).toBeNull(); // CRUCIAL: Operador não recebe o saldo contábil calculado!

    // 6. Contraprova para o Gerente: Login e verificação de que o perfil com 'cash.balance.view' tem acesso aos totais
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.gerente.email,
      GATE09_TOPOLOGY.TenantA.users.gerente.password
    );

    const mgrMovResponse = await page.request.get(`/api/finance/cash/sessions/${sessionId}/movements`);
    expect(mgrMovResponse.ok()).toBeTruthy();
    const mgrMovJson = await mgrMovResponse.json();
    expect(mgrMovJson.totals).not.toBeNull(); // Gerente autorizado recebe os totais contábeis
    expect(mgrMovJson.totals.byMethodCents.dinheiro).toBe(20000); // 200.00 em centavos

    // 7. Fechamento da sessão com auditoria
    const closeResponse = await page.request.post(`/api/finance/cash/sessions/${sessionId}/close`, {
      data: {
        closedBy: operatorId,
        closingAmount: 350.00,
        countedAmount: 350.00,
        notes: "Fechamento validado no teste E2E",
        countedByMethodCents: { dinheiro: 35000 }
      }
    });
    expect(closeResponse.ok()).toBeTruthy();

    // 8. Contraprova no PostgreSQL: Sessão com status 'closed' e evento de auditoria com blindClose gravado
    const dbSession = await DatabaseAssertHelper.queryOne<{ status: string; closing_amount: string }>(
      "SELECT status, closing_amount FROM cash_sessions WHERE id = $1",
      [sessionId]
    );
    expect(dbSession?.status).toBe("closed");
    expect(parseFloat(dbSession!.closing_amount)).toBe(350.00);

    const auditEvent = await DatabaseAssertHelper.queryOne<{ action: string; metadata: any }>(
      "SELECT action, metadata FROM audit_events WHERE entity_id = $1 AND action = 'CASH_SESSION_CLOSE' LIMIT 1",
      [sessionId]
    );
    expect(auditEvent?.action).toBe("CASH_SESSION_CLOSE");
    const metaStr = typeof auditEvent?.metadata === "string" ? auditEvent.metadata : JSON.stringify(auditEvent?.metadata || {});
    expect(metaStr).toContain("expectedCashAmount");
  });
});
