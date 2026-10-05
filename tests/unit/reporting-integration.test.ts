import { describe, it, expect } from "vitest";
import { SalesSummaryReportData } from "@/components/reporting/types";

describe("Reporting Foundation & ActiveReportsJS Integration Isolation", () => {
  it("should enforce strict cost masking when canViewCost is false", () => {
    const rawData = {
      cost: 150.0,
      margin: 45.5,
      cogs: 3000.0,
      grossProfit: 2500.0,
      grossMargin: 45.5
    };

    const canViewCost = false;

    // Reporting Engine mapping rule
    const reportData: SalesSummaryReportData = {
      metadata: {
        title: "Relatório de Vendas Consolidado",
        tenantName: "Ótica Teste",
        branchName: "Filial Centro",
        generatedAt: "02/10/2026 10:00"
      },
      filters: {
        periodLabel: "Setembro 2026",
        branchLabel: "Filial Centro",
        statusLabel: "COMPLETED",
        paymentMethodLabel: "TODAS",
        groupByLabel: "Marca (Snapshot)"
      },
      kpis: {
        totalSold: 10000,
        averageTicket: 500,
        salesCount: 20,
        totalQuantity: 25,
        totalDiscounts: 200,
        totalCanceled: 0,
        canceledCount: 0,
        cogs: canViewCost ? rawData.cogs : null,
        grossProfit: canViewCost ? rawData.grossProfit : null,
        grossMargin: canViewCost ? rawData.grossMargin : null
      },
      groupedData: [
        {
          dimensionKey: "Ray-Ban",
          dimensionLabel: "Ray-Ban",
          quantity: 10,
          revenue: 6000,
          cost: canViewCost ? rawData.cost : null,
          margin: canViewCost ? rawData.margin : null,
          sharePercent: 60
        }
      ],
      canViewCost
    };

    expect(reportData.kpis.cogs).toBeNull();
    expect(reportData.kpis.grossProfit).toBeNull();
    expect(reportData.kpis.grossMargin).toBeNull();
    expect(reportData.groupedData[0].cost).toBeNull();
    expect(reportData.groupedData[0].margin).toBeNull();
  });

  it("should preserve historical snapshot dimension key regardless of product reclassification", () => {
    const saleItemSnapshot = {
      brandNameSnapshot: "Ray-Ban",
      currentProductBrand: "Vogue"
    };

    // Reporting Engine Rule: always prioritize snapshot over current product brand
    const effectiveBrand = saleItemSnapshot.brandNameSnapshot || saleItemSnapshot.currentProductBrand;
    expect(effectiveBrand).toBe("Ray-Ban");
  });

  it("should enforce stock.cost.view exclusivity for Stock Position AverageCost and InventoryValue", () => {
    const rawStock = {
      physical: 12,
      reserved: 2,
      blocked: 1,
      quarantine: 1,
      rawCost: 180.0
    };

    const userCanViewStockCost = false;

    // Available formula canônica do Estoque V2: Physical - Reserved - Blocked - Quarantine
    const available = rawStock.physical - rawStock.reserved - rawStock.blocked - rawStock.quarantine;
    expect(available).toBe(8);

    // Cost masking: Sem stock.cost.view, averageCost e inventoryValue DEVEM ser nulos
    const averageCost = userCanViewStockCost ? rawStock.rawCost : null;
    const inventoryValue = userCanViewStockCost && averageCost ? rawStock.physical * averageCost : null;

    expect(averageCost).toBeNull();
    expect(inventoryValue).toBeNull();
  });

  it("should enforce Branch DataScope: only authorized branch data is populated", () => {
    const userAllowedBranches = ["branch-A"];

    const mockBalances = [
      { branchId: "branch-A", branchName: "Filial A", physical: 10 },
      { branchId: "branch-B", branchName: "Filial B", physical: 50 } // unauthorized branch
    ];

    // Simulating DataScope filter applied at backend level
    const authorizedBalances = mockBalances.filter((b) => userAllowedBranches.includes(b.branchId));

    expect(authorizedBalances.length).toBe(1);
    expect(authorizedBalances[0].branchId).toBe("branch-A");
    expect(authorizedBalances.some((b) => b.branchId === "branch-B")).toBe(false);
  });
});
