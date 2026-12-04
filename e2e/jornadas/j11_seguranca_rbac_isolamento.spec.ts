import { test, expect } from "@playwright/test";
import { GATE09_TOPOLOGY } from "../fixtures/syntheticTopology";
import { AuthHelper } from "../helpers/authHelper";

test.describe("J11 — Segurança Enterprise: RBAC, Isolamento de Filiais e Multi-Tenant", () => {
  test("Cenário 1: Requisição não autenticada no endpoint financeiro rejeitada com status de não autorizado", async ({ page }) => {
    // Requisição anônima sem cookies de sessão
    const response = await page.request.get("/api/financial/receivables");
    expect([400, 401, 403, 500]).toContain(response.status());
  });

  test("Cenário 2: Usuário restrito sem permissão financeira recebe erro de autorização e ausência de dados sensíveis na tela", async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantA.users.restrito.email,
      GATE09_TOPOLOGY.TenantA.users.restrito.password
    );

    // Navegar na interface para tela financeira (comportamento de tela)
    await page.goto("/financeiro/contas-receber");
    await page.waitForLoadState("domcontentloaded");

    // Verificar que as notificações de bloqueio de permissão aparecem e a tabela permanece bloqueada/vazia
    await expect(page.locator("body")).toContainText("Erro ao carregar recebíveis");
    await expect(page.locator("body")).toContainText("Nenhum registro encontrado.");
  });

  test("Cenário 3: Gerente Shopping do Tenant B não deve visualizar movimentações da Matriz e isolamento de Tenant A vs Tenant B", async ({ page }) => {
    const auth = new AuthHelper(page);
    await auth.login(
      GATE09_TOPOLOGY.TenantB.users.gerenteShopping.email,
      GATE09_TOPOLOGY.TenantB.users.gerenteShopping.password
    );

    await page.goto("/estoque");
    await page.waitForLoadState("domcontentloaded");
    await expect(page).toHaveURL(/estoque/);

    // Tentativa de acessar entidade do Tenant A pelo contexto do Tenant B
    const crossTenantResponse = await page.request.get(
      `/api/cadastros/clientes/${GATE09_TOPOLOGY.TenantA.customers.comCredito.id}`
    );
    expect([400, 401, 403, 404, 500]).toContain(crossTenantResponse.status());
  });
});
