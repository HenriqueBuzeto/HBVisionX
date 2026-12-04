import { render, screen, fireEvent } from "@testing-library/react";
import { describe, it, expect, vi } from "vitest";
import AuditoriaPage from "@/app/(app)/estoque/auditoria/page";
import * as useStockAuditHook from "@/hooks/useStockAudit";

vi.mock("@/hooks/useStockAudit");

describe("AuditoriaPage Enterprise V3", () => {
  it("renders audit page, 6 KPIs and operational trail", () => {
    vi.spyOn(useStockAuditHook, "useStockAudit").mockReturnValue({
      items: [
        {
          movementId: "mov-12345",
          date: "2026-10-15T12:00:00Z",
          operationType: "INVENTORY_ADJUSTMENT",
          productId: "prod-1",
          productName: "Armação Oakley Holbrook Matte Black",
          sku: "OO9102-01",
          branchId: "branch-matriz",
          branchName: "Matriz Centro",
          physicalBefore: 10,
          physicalDelta: -2,
          physicalAfter: 8,
          reservedBefore: 0,
          reservedDelta: 0,
          reservedAfter: 0,
          documentNumber: "AJU-2026-001",
          userName: "Auditor Chefe",
          status: "COMPLETED",
          isReversal: false,
        },
      ],
      totalCount: 1,
      page: 1,
      pageSize: 20,
      kpis: {
        totalEventsInPeriod: 142,
        criticalOperationsCount: 3,
        approvalsCount: 28,
        reversalsCount: 2,
        adjustmentsCount: 15,
        integrityEventsCount: 0,
      },
      reconciliations: [
        {
          productId: "prod-1",
          productName: "Armação Oakley Holbrook Matte Black",
          sku: "OO9102-01",
          branchId: "branch-matriz",
          branchName: "Matriz Centro",
          currentStockBalancePhysical: 8,
          reconciledLedgerSumPhysical: 8,
          discrepancyPhysical: 0,
          currentStockBalanceReserved: 0,
          activeReservationsSum: 0,
          discrepancyReserved: 0,
          hasDiscrepancy: false,
          diagnosis: "Saldos perfeitamente conciliados com o Ledger.",
          recommendedAction: "Nenhuma ação necessária.",
        },
      ],
      reconciliationTotalCount: 1,
      isLoading: false,
      isError: false,
      refetch: vi.fn(),
      isKpisLoading: false,
      isReconciliationLoading: false,
      refetchReconciliation: vi.fn(),
      refetchAll: vi.fn(),
    });

    render(<AuditoriaPage />);

    // Título
    expect(screen.getByText("Auditoria de Estoque Enterprise")).toBeInTheDocument();

    // 6 KPIs
    expect(screen.getByText("Eventos no Período")).toBeInTheDocument();
    expect(screen.getByText("142")).toBeInTheDocument();
    expect(screen.getByText("Operações Críticas")).toBeInTheDocument();
    expect(screen.getByText("Aprovações")).toBeInTheDocument();
    expect(screen.getByText("Estornos & Reversões")).toBeInTheDocument();
    expect(screen.getByText("Ajustes Manuais")).toBeInTheDocument();
    expect(screen.getByText("Divergências Integridade")).toBeInTheDocument();

    // Abas visíveis
    expect(screen.getByText("Trilha Operacional")).toBeInTheDocument();
    expect(screen.getByText("Reconciliação Ledger vs Saldo")).toBeInTheDocument();

    // Trilha Operacional Item
    expect(screen.getByText("Armação Oakley Holbrook Matte Black")).toBeInTheDocument();
    expect(screen.getByText("INVENTORY_ADJUSTMENT")).toBeInTheDocument();
    expect(screen.getByText("-2")).toBeInTheDocument();

    // Abre diálogo de auditoria do item
    const auditBtn = screen.getByText("Auditar");
    fireEvent.click(auditBtn);
    expect(screen.getByText("Garantia de Imutabilidade")).toBeInTheDocument();
    expect(screen.getByText("mov-12345")).toBeInTheDocument();
  });
});
