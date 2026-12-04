import { render, screen } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import EstoqueMinimoPage from "@/app/(app)/estoque/minimo/page";
import * as useStockReplenishmentHook from "@/hooks/useStockReplenishment";

vi.mock("@/hooks/useStockReplenishment");

describe("EstoqueMinimoPage Enterprise V3", () => {
  it("renders page title, KPIs and table with replenishment data", () => {
    vi.spyOn(useStockReplenishmentHook, "useStockReplenishment").mockReturnValue({
      items: [
        {
          productId: "prod-1",
          productName: "Armação RayBan Aviator",
          productSku: "RB-3025",
          brandId: "brand-1",
          brandName: "Ray-Ban",
          branchId: "branch-1",
          branchName: "Matriz Centro",
          currentPhysical: 1,
          reservedQuantity: 0,
          blockedQuantity: 0,
          quarantineQuantity: 0,
          availableQuantity: 1,
          inTransitQuantity: 0,
          pendingPurchasesQuantity: 0,
          committedDemandQuantity: 0,
          projectedQuantity: 1,
          method: "MIN_MAX",
          minimumStock: 5,
          maximumStock: 15,
          safetyStock: 2,
          reorderPoint: 5,
          leadTimeDays: 7,
          minLotSize: 2,
          multipleLotSize: 2,
          averageDailyDemand: 0.5,
          suggestedQuantity: 14,
          suggestionType: "BUY",
          stockStatus: "BELOW_MINIMUM",
          calculationReason: "MIN_MAX: Posição projetada (1) atingiu o mínimo (5).",
          otherBranchesAvailability: [],
          policyVersion: 1,
        },
      ],
      kpis: {
        totalBelowMinimum: 1,
        totalStockout: 0,
        totalBuySuggestions: 1,
        totalTransferSuggestions: 0,
        totalExcess: 0,
        totalNoPolicy: 0,
        totalCapitalNeeded: 700,
      },
      isLoading: false,
      isError: false,
      refetch: vi.fn(),
      upsertPolicy: vi.fn(),
      isUpsertingPolicy: false,
      approveSuggestion: vi.fn(),
      isApprovingSuggestion: false,
      ignoreSuggestion: vi.fn(),
      isIgnoringSuggestion: false,
    });

    render(<EstoqueMinimoPage />);

    // Header e Subtítulo
    expect(screen.getAllByText("Estoque Mínimo").length).toBeGreaterThanOrEqual(1);
    expect(
      screen.getByText("Controle níveis de reposição e evite rupturas de estoque.")
    ).toBeDefined();

    // KPIs Reais
    expect(screen.getByText("Abaixo do Mínimo")).toBeDefined();
    expect(screen.getByText("Sugestões de Compra")).toBeDefined();

    // Grid de Produtos
    expect(screen.getByText("Armação RayBan Aviator")).toBeDefined();
    expect(screen.getByText("Matriz Centro")).toBeDefined();
    expect(screen.getByText("+14 (Comprar)")).toBeDefined();
  });
});
