import { defineConfig, devices } from "@playwright/test";

/**
 * HB Vision X — Gate 09-C: Configuração Oficial do Playwright
 * Homologação Enterprise Full-Stack em Chromium Real contra ambiente isolado hbvx_gate09_e2e
 */
export default defineConfig({
  testDir: "./e2e",
  timeout: 60 * 1000,
  expect: {
    timeout: 10 * 1000,
  },
  fullyParallel: false, // Execução sequencial para garantir integridade e isolamento estrito
  forbidOnly: !!process.env.CI,
  retries: 0, // Sem retries indiscriminados: capturar e evidenciar falhas reais
  workers: 1, // 1 worker garante determinismo financeiro, de estoque e de caixa
  reporter: [
    ["list"],
    ["html", { outputFolder: "playwright-report", open: "never" }],
    ["json", { outputFile: "playwright-report/results.json" }],
  ],
  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL || "http://localhost:3000",
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
    video: "retain-on-failure",
    ignoreHTTPSErrors: true,
  },
  projects: [
    {
      name: "chromium",
      use: {
        ...devices["Desktop Chrome"],
        viewport: { width: 1440, height: 900 },
      },
    },
  ],
  webServer: [
    {
      command: "powershell -Command \"Set-Location backend/src/OticaSaas.Api; $env:ASPNETCORE_ENVIRONMENT='Gate09E2E'; $env:ASPNETCORE_URLS='http://localhost:5000'; .\\bin\\Debug\\net10.0\\OticaSaas.Api.exe\"",
      url: "http://localhost:5000/health",
      reuseExistingServer: !process.env.CI,
      timeout: 120 * 1000,
    },
    {
      command: "powershell -Command \"$env:PORT='3000'; $env:BACKEND_API_URL='http://localhost:5000'; npm run start\"",
      url: "http://localhost:3000/login",
      reuseExistingServer: !process.env.CI,
      timeout: 120 * 1000,
    },
  ],
});

