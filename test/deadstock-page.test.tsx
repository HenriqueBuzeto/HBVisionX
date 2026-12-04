import { render, screen } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import EstoqueParadosPage from "@/app/(app)/estoque/parados/page";
import * as useDeadStockHook from "@/hooks/useDeadStock";

vi.mock("@/hooks/useDeadStock");

describe("EstoqueParadosPage Enterprise V3", () => {
  it("renders page title, 6 KPIs and dead stock table with redistribution opportunity", () => {
    vi.spyOn(useDeadStockHook, "useDeadStock").mockReturnValue({
      items: [
        {
          productId: "prod-dead-1",
          productName: "Armação Vogue Eyewear VO5211",
          productSku: "VOGUE-VO5211",
          productType: "frame",
          brandId: "brand-vogue",
          brandName: "Vogue",
          branchId: "branch-loja-1",
          branchName: "Filial Shopping",
          currentPhysical: 4,
          reservedQuantity: 0,
          blockedQuantity: 0,
          quarantineQuantity: 0,
          availableQuantity: 4,
          firstReceivedAt: new Date(Date.now() - 200 * 24 * 60 * 60 * 1000).toISOString(),
          lastMovementAt: new Date(Date.now() - 200 * 24 * 60 * 60 * 1000).toISOString(),
          lastSaleAt: new Date(Date.now() - 190 * 24 * 60 * 60 * 1000).toISOString(),
          daysSinceLastSale: 190,
          daysSinceLastMovement: 200,
          daysInInventory: 200,
          neverSold: false,
          unitCost: 180,
          totalCost: 720,
          price: 490,
          totalPrice: 1960,
          situation: "DEAD_STOCK",
          situationLabel: "Estoque Encalhado (> 180 dias sem venda)",
          ageRange: "OVER_180",
          minimumStock: 1,
          maximumStock: 2,
          excessQuantity: 2,
          redistributionOpportunities: [
            {
              targetBranchId: "branch-loja-2",
              targetBranchName: "Filial Centro",
              targetCnpj: "12.345.678/0002-71",
              isSameCompany: true,
              targetAvailableQuantity: 0,
              targetMinimumStock: 2,
              targetSalesLast30Days: 3,
              suggestedTransferQuantity: 2,
              justification: "Origem com 190d sem venda. Destino com 3 vendas/mês e sem estoque.",
              legalClassification: "SAME_OWNER_BRANCH_TRANSFER",
            },
          ],
        },
      ],
      kpis: {
        totalWithoutSales90Days: 1,
        totalNeverSold: 0,
        totalOver180Days: 1,
        totalCapitalTiedUp: 720,
        totalExcessProducts: 1,
        totalRedistributionOpportunities: 1,
      },
      isLoading: false,
      isError: false,
      refetch: vi.fn(),
      redistribute: vi.fn(),
      isRedistributing: false,
    });

    render(<EstoqueParadosPage />);

    // Header e Subtítulo
    expect(screen.getAllByText("Produtos Parados").length).toBeGreaterThanOrEqual(1);
    expect(
      screen.getByText("Identifique mercadorias com baixa rotatividade e oportunidades de redistribuição.")
    ).toBeDefined();

    // KPIs Reais
    expect(screen.getByText("Sem Venda (> 90 dias)")).toBeDefined();
    expect(screen.getByText("Encalhados (> 180 dias)")).toBeDefined();
    expect(screen.getByText("Oportunidades de Remanejamento")).toBeDefined();

    // Linha da Tabela
    expect(screen.getByText("Armação Vogue Eyewear VO5211")).toBeDefined();
    expect(screen.getByText("Filial Shopping")).toBeDefined();
    expect(screen.getByText("190 dias")).toBeDefined();
    expect(screen.getByText("Remanejar (1)")).toBeDefined();
  });
});
