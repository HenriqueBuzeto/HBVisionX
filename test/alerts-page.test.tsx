import { render, screen, fireEvent } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import AlertasEstoquePage from "@/app/(app)/estoque/alertas/page";
import * as useStockAlertsHook from "@/hooks/useStockAlerts";

vi.mock("@/hooks/useStockAlerts");

describe("AlertasEstoquePage Enterprise V3", () => {
  it("renders page title, 6 KPIs, table and allows viewing alert details", () => {
    const mockExecuteAction = vi.fn().mockResolvedValue({});

    vi.spyOn(useStockAlertsHook, "useStockAlerts").mockReturnValue({
      alerts: [
        {
          id: "alert-1",
          tenantId: "tenant-1",
          branchId: "branch-matriz",
          branchName: "Matriz Centro",
          productId: "prod-1",
          productName: "Lente Transitions Signature Gen 8",
          productSku: "LNT-GEN8-01",
          category: "STOCK",
          type: "STOCKOUT",
          severity: "CRITICAL",
          title: "Ruptura de Estoque Iminente",
          description: "Estoque disponível zerado com demandas em aberto.",
          status: "OPEN",
          recommendedAction: "Emitir remessa de reposição ou remanejamento emergencial.",
          referenceId: "prod-1",
          referenceType: "PRODUCT",
          referenceNumber: "PRD-1001",
          detectedAt: "2026-10-15T10:00:00Z",
        },
      ],
      totalCount: 1,
      kpis: {
        criticalCount: 1,
        highCount: 0,
        mediumCount: 0,
        lowCount: 0,
        openCount: 1,
        awaitingActionCount: 0,
        overdueCount: 0,
        resolvedInPeriodCount: 0,
        integrityDiscrepanciesCount: 0,
        totalAlerts: 1,
      },
      isLoading: false,
      isError: false,
      refetch: vi.fn(),
      isKpisLoading: false,
      executeAction: mockExecuteAction as any,
      isActionLoading: false,
    });

    render(<AlertasEstoquePage />);

    // Título do cabeçalho
    expect(screen.getByText("Alertas de Estoque")).toBeInTheDocument();

    // 6 KPIs
    expect(screen.getByText("Alertas Críticos")).toBeInTheDocument();
    expect(screen.getByText("Alertas Abertos")).toBeInTheDocument();
    expect(screen.getByText("Aguardando Ação")).toBeInTheDocument();
    expect(screen.getByText("Atrasados")).toBeInTheDocument();
    expect(screen.getByText("Resolvidos no Período")).toBeInTheDocument();
    expect(screen.getByText("Divergências Integridade")).toBeInTheDocument();

    // Grid row
    expect(screen.getByText("Ruptura de Estoque Iminente")).toBeInTheDocument();
    expect(screen.getByText("Lente Transitions Signature Gen 8")).toBeInTheDocument();
    expect(screen.getByText("CRITICAL")).toBeInTheDocument();
    expect(screen.getByText("OPEN")).toBeInTheDocument();

    // Clique para abrir detalhes
    const detailsButton = screen.getByText("Detalhes");
    fireEvent.click(detailsButton);

    // Verifica conteúdo no Drawer
    expect(screen.getByText("Conduta Operacional Recomendada")).toBeInTheDocument();
    expect(screen.getByText("Emitir remessa de reposição ou remanejamento emergencial.")).toBeInTheDocument();
  });
});
