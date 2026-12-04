import { Page, expect } from "@playwright/test";

export class AuthHelper {
  constructor(private page: Page) {}

  async login(email: string, password: string): Promise<void> {
    await this.page.goto("/login");
    await this.page.waitForLoadState("domcontentloaded");

    // Preenchimento de credenciais nos campos canônicos
    const emailInput = this.page.locator('input[type="email"], input[name="email"], input#email').first();
    const passwordInput = this.page.locator('input[type="password"], input[name="password"], input#password').first();

    await emailInput.fill(email);
    await passwordInput.fill(password);

    const submitBtn = this.page.locator('button[type="submit"], button:has-text("Entrar"), button:has-text("Login")').first();

    // Submissão do formulário e rastreio de resposta
    const [response] = await Promise.all([
      this.page.waitForResponse(res => res.url().includes("/api/auth/login"), { timeout: 15000 }).catch(() => null),
      submitBtn.click()
    ]);

    if (response) {
      console.log(`[AuthHelper] /api/auth/login status: ${response.status()}`);
      if (!response.ok()) {
        const body = await response.text().catch(() => "");
        console.error(`[AuthHelper] /api/auth/login error body: ${body}`);
      }
    }

    // Aguardar transição de página (saída da tela de login)
    await expect(this.page).not.toHaveURL(/\/login/, { timeout: 15000 });
  }

  async logout(): Promise<void> {
    // Localizar botão/menu de logout ou invocar via requisição segura
    const userMenu = this.page.locator('[data-testid="user-menu-trigger"], button:has-text("Sair")').first();
    if (await userMenu.isVisible()) {
      await userMenu.click();
      const logoutBtn = this.page.locator('button:has-text("Sair"), [data-testid="logout-button"]').first();
      if (await logoutBtn.isVisible()) {
        await logoutBtn.click();
      }
    }
    await this.page.goto("/login");
  }
}

