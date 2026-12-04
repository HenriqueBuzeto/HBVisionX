import { render, screen } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import EstoqueGiroPage from "@/app/(app)/estoque/giro/page";
import * as useStockTurnoverHook from "@/hooks/useStockTurnover";

vi.mock("@/hooks/useStockTurnover");

describe("EstoqueGiroPage Enterprise V3", () => {
  it("renders page title, 6 KPIs and turnover table with ABC curve and coverage", () => {
    vi.spyOn(useStockTurnoverHook, "useStockTurnover").mockReturnValue({
      items: [
        {
          productId: "prod-turnover-1",
          productName: "Armação Ray-Ban Aviator Clássico",
          sku: "RB-3025",
          productType: "frame",
          brandId: "brand-rayban",
          brandName: "Ray-Ban",
          categoryId: "cat-armacoes",
          categoryName: "Armações",
          branchId: "branch-matriz",
          branchName: "Matriz Centro",
          physicalQuantity: 12,
          availableQuantity: 10,
          reservedQuantity: 2,
          quantitySold: 15,
          grossRevenue: 10500,
          totalCogs: 3750,
          unitCost: 250,
          currentStockValue: 3000,
          averageValuedInventory: 3200,
          turnoverRatio: 1.17,
          averageDailyDemand: 0.5,
          coverageDays: 20,
          coverageStatus: "ADEQUATE",
          abcClass: "A",
          cumulativeSharePercentage: 75.5,
          abcCriterion: "REVENUE",
          notes: undefined,
        },
      ],
      kpis: {
        averageTurnoverRatio: 1.17,
        averageCoverageDays: 20,
        totalValuedStock: 3000,
        totalCogsPeriod: 3750,
        classACount: 1,
        classBCount: 0,
        classCCount: 0,
        noSalesCount: 0,
        totalProductsAnalyzed: 1,
        lowCoverageAlertCount: 0,
        excessCoverageCount: 0,
      },
      isLoading: false,
      isError: false,
      refetch: vi.fn(),
      isKpisLoading: false,
      refetchKpis: vi.fn(),
    });

    vi.spyOn(useStockTurnoverHook, "useTurnoverDetail").mockReturnValue({
      data: undefined,
      isLoading: false,
    } as any);

    render(<EstoqueGiroPage />);

    // Título e Subtítulo
    expect(screen.getByText("Giro de Estoque e Curva ABC")).toBeInTheDocument();

    // KPIs
    expect(screen.getByText("Giro Médio de Estoque")).toBeInTheDocument();
    expect(screen.getAllByText(/1\.17x/i).length).toBeGreaterThanOrEqual(1);
    expect(screen.getByText("Cobertura Média")).toBeInTheDocument();
    expect(screen.getAllByText(/20 dias/i).length).toBeGreaterThanOrEqual(1);
    expect(screen.getByText("Curva A (80% Faturamento)")).toBeInTheDocument();

    // Tabela
    expect(screen.getByText("Armação Ray-Ban Aviator Clássico")).toBeInTheDocument();
    expect(screen.getByText("RB-3025")).toBeInTheDocument();
    expect(screen.getByText("Matriz Centro")).toBeInTheDocument();
    expect(screen.getByText("Curva A")).toBeInTheDocument();
    expect(screen.getByText("75.5% acum.")).toBeInTheDocument();
  });
});
