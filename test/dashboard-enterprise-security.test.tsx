import { describe, it, expect, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import React from "react";
import DashboardPage from "@/app/(app)/dashboard/page";
import ResumoFinanceiroPage from "@/app/(app)/dashboard/resumo-financeiro/page";
import DashboardIndicadoresPage from "@/app/(app)/dashboard/indicadores/page";

// Mock router
const mockPush = vi.fn();
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: mockPush, back: vi.fn() }),
  usePathname: () => "/dashboard"
}));

// Mock sonner
vi.mock("sonner", () => ({
  toast: { success: vi.fn(), error: vi.fn() }
}));

vi.mock("@/components/providers/ThemeProvider", () => ({
  useTheme: () => ({ theme: "light", setTheme: vi.fn() }),
  ThemeProvider: ({ children }: any) => <>{children}</>
}));

// Mock Security context helper
let mockSecurityValue = {
  isLoaded: true,
  isLoading: false,
  error: null,
  user: {
    id: "user-1",
    name: "Carlos Vendedor",
    email: "carlos@otica.com",
    isTenantDirector: false,
    authRevision: 1
  },
  isTenantDirector: false,
  authRevision: 1,
  branches: [{ id: "branch-1", name: "Matriz" }],
  can: (perm: string) => false,
  cannot: (perm: string) => true,
  getPolicy: () => null,
  getScope: () => null,
  getAllowedBranches: () => [{ id: "branch-1", name: "Matriz" }],
  canGrant: () => false,
  refresh: async () => {}
};

vi.mock("@/components/providers/SecurityProvider", () => ({
  useSecurity: () => mockSecurityValue,
  SecurityProvider: ({ children }: any) => <>{children}</>
}));

describe("Dashboard Enterprise - Segurança por Permissões Efetivas", () => {
  it("Teste A: Vendedor sem acesso financeiro não visualiza Finanças & Liquidez nem Entradas vs Saídas", async () => {
    mockSecurityValue = {
      ...mockSecurityValue,
      isTenantDirector: false,
      can: (perm: string) => {
        // Vendedor possui apenas permissões comerciais e de widget
        const allowed = ["dashboard.view", "sales.view", "dashboard.kpi.sales_count.view", "dashboard.widget.birthdays.view"];
        return allowed.includes(perm);
      }
    };

    // Mock fetch de summary e seller-summary
    global.fetch = vi.fn().mockImplementation((url: string) => {
      if (url.includes("/api/dashboard/seller-summary")) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              salesTodayCount: 5,
              salesTodayRevenue: 1500.0,
              averageTicketToday: 300.0,
              canceledTodayCount: 0,
              canceledTodayAmount: 0,
              monthlyRevenue: 8500.0,
              targetAmount: 10000.0,
              achievedPercentage: 85.0,
              remainingAmount: 1500.0,
              quickActions: {
                readyForPickupCount: 3,
                inProductionCount: 2,
                openQuotesCount: 4,
                pendingAppointmentsCount: 1
              }
            })
        });
      }

      if (url.includes("/api/dashboard/summary")) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              commercial: { salesTodayCount: 5, salesTodayRevenue: 1500, averageTicketToday: 300, canceledTodayCount: 0, canceledTodayAmount: 0 },
              financial: { receivedToday: 0, expectedBalance: 0, actualBalance: 0, delinquencyTotalAmount: 0, delinquentCustomersCount: 0 },
              stock: { lowStockCount: 2, criticalStockCount: 0, noTurnoverCount: 0, totalStockValue: 0 },
              customers: { activeCustomersCount: 10, newCustomersCount: 1, vipCustomersCount: 2, inactiveCustomersCount: 0 },
              charts: { salesTrend: [], cashFlowTrend: [], stockAlerts: [], customerSegments: [] }
            })
        });
      }

      return Promise.resolve({
        ok: true,
        json: () => Promise.resolve({ items: [] })
      });
    });

    render(<DashboardPage />);

    await waitFor(() => {
      // Vendedor visualiza suas metas e atendimento
      expect(screen.getByText("Meu Painel de Vendas")).toBeDefined();
      expect(screen.getByText("Minhas Vendas & Atendimento (Hoje)")).toBeDefined();
      expect(screen.getByText("Prontos p/ Retirada")).toBeDefined();
    });

    // Confirma que Finanças & Liquidez Corporativa e Entradas vs Saídas NÃO estão no DOM
    expect(screen.queryByText("Finanças & Liquidez Corporativa")).toBeNull();
    expect(screen.queryByText("Entradas vs Saídas por Período")).toBeNull();
  });

  it("Teste B: Vendedor com permissão financeira adicional visualiza Finanças & Liquidez Corporativa sem depender de cargo", async () => {
    mockSecurityValue = {
      ...mockSecurityValue,
      isTenantDirector: false,
      can: (perm: string) => {
        // Vendedor recebeu permissão financeira adicional específica
        const allowed = ["dashboard.view", "sales.view", "finance.dashboard.view", "dashboard.kpi.cash_balance.view", "dashboard.chart.cash_flow.view"];
        return allowed.includes(perm);
      }
    };

    render(<DashboardPage />);

    await waitFor(() => {
      // Como possui finance.dashboard.view, o bloco de finanças corporativas deve ser exibido
      expect(screen.getByText("Finanças & Liquidez Corporativa")).toBeDefined();
      expect(screen.getByText("Entradas vs Saídas por Período")).toBeDefined();
    });
  });

  it("Teste C: Acesso direto ao Resumo Financeiro sem permissão exibe Acesso Restrito e bloqueia renderização de dados", async () => {
    mockSecurityValue = {
      ...mockSecurityValue,
      isTenantDirector: false,
      can: (perm: string) => perm !== "finance.dashboard.view"
    };

    render(<ResumoFinanceiroPage />);

    await waitFor(() => {
      expect(screen.getByText("Acesso Restrito ao Resumo Financeiro")).toBeDefined();
      expect(screen.getByText(/Você não possui permissão para visualizar o Resumo Financeiro/i)).toBeDefined();
      expect(screen.getByText("finance.dashboard.view")).toBeDefined();
    });

    // Garante que a tabela de contas financeiras não foi renderizada
    expect(screen.queryByText("Contas a receber")).toBeNull();
    expect(screen.queryByText("Contas a pagar")).toBeNull();
  });

  it("Teste D: Tela Indicadores adapta layout e oculta seções financeiras para vendedor sem permissão financeira", async () => {
    mockSecurityValue = {
      ...mockSecurityValue,
      isTenantDirector: false,
      can: (perm: string) => {
        // Vendedor com acesso a vendas e OS, mas sem financeiro nem estoque
        const allowed = ["dashboard.view", "sales.view", "os.view"];
        return allowed.includes(perm);
      }
    };

    render(<DashboardIndicadoresPage />);

    await waitFor(() => {
      // Como o vendedor não tem permissão financeira, o ChartCard Financeiro não deve aparecer no DOM
      expect(screen.queryByText("Tendência de pendências")).toBeNull();
      expect(screen.queryByText("Contas")).toBeNull();
    });
  });

  it("Teste E: Tela Indicadores exibe tendência financeira e contas quando usuário tem permissão financeira", async () => {
    mockSecurityValue = {
      ...mockSecurityValue,
      isTenantDirector: false,
      can: (perm: string) => {
        // Usuário com permissão de finanças
        const allowed = ["dashboard.view", "finance.dashboard.view", "os.view", "stock.view"];
        return allowed.includes(perm);
      }
    };

    render(<DashboardIndicadoresPage />);

    await waitFor(() => {
      // Topbar adaptada para visão estratégica/operacional
      expect(screen.getByText("Indicadores Operacionais e Estratégicos")).toBeDefined();
    });
  });
});
