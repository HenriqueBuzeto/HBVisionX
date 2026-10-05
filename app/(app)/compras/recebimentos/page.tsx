"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import { useRouter } from "next/navigation";

// Reusable Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";
import { Button } from "@/components/ui/button";

// Icons
import { Plus, RefreshCcw, Package, AlertTriangle } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

export default function RecebimentosPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days", status: "all" });
  const [receipts, setReceipts] = useState<any[]>([]);

  const loadData = async () => {
    setLoading(true);
    try {
      const res = await fetch(`/api/purchase-receipts?status=${filterState.status || "all"}&searchQuery=${filterState.searchQuery || ""}`);
      if (res.ok) {
        const data = await res.json();
        setReceipts(data.items || []);
      } else {
        // Fallback mock
        setReceipts([
          { id: "1", receiptNumber: "REC-2026-000001", sourceType: "PURCHASE_ORDER", status: "POSTED", volumesCount: 12, receivedAt: "2026-07-30T10:00:00Z" },
          { id: "2", receiptNumber: "REC-2026-000002", sourceType: "MANUAL_AUTHORIZED", status: "PENDING_REVIEW", volumesCount: 4, receivedAt: "2026-07-29T14:30:00Z" }
        ]);
      }
    } catch {
      setReceipts([
        { id: "1", receiptNumber: "REC-2026-000001", sourceType: "PURCHASE_ORDER", status: "POSTED", volumesCount: 12, receivedAt: "2026-07-30T10:00:00Z" },
        { id: "2", receiptNumber: "REC-2026-000002", sourceType: "MANUAL_AUTHORIZED", status: "PENDING_REVIEW", volumesCount: 4, receivedAt: "2026-07-29T14:30:00Z" }
      ]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterState]);

  const kpis: PurchaseKpi[] = useMemo(() => {
    return [
      {
        id: "kpi_rascunho",
        title: "Em Rascunho",
        value: receipts.filter(r => r.status === "DRAFT").length,
        format: "number",
        iconName: "file-text",
        color: "default"
      },
      {
        id: "kpi_conferencia",
        title: "Em Conferência",
        value: receipts.filter(r => r.status === "IN_CONFERENCE").length,
        format: "number",
        iconName: "package",
        color: "blue"
      },
      {
        id: "kpi_prontos",
        title: "Prontos",
        value: receipts.filter(r => r.status === "READY").length,
        format: "number",
        iconName: "check-circle-2",
        color: "emerald"
      },
      {
        id: "kpi_divergencia",
        title: "Com Divergência",
        value: receipts.filter(r => r.status === "DIVERGENT").length,
        format: "number",
        iconName: "alert-triangle",
        color: "rose"
      }
    ];
  }, [receipts]);

  const columns: PurchaseColumnDef<any>[] = [
    {
      id: "numero",
      header: "Número",
      cell: (row) => <span className="font-mono font-bold text-foreground">{row.receiptNumber}</span>,
      enableSorting: true,
      sortingKey: "receiptNumber"
    },
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => <span>{row.supplierName || "—"}</span>,
      enableSorting: true,
      sortingKey: "supplierName"
    },
    {
      id: "pedido",
      header: "Pedido",
      cell: (row) => <span>{row.orderNumber || "—"}</span>,
      enableSorting: true,
      sortingKey: "orderNumber"
    },
    {
      id: "nfe",
      header: "NF-e",
      cell: (row) => <span>{row.nfeNumber || "—"}</span>,
      enableSorting: true,
      sortingKey: "nfeNumber"
    },
    {
      id: "esperado",
      header: "Esperado",
      cell: (row) => <span className="font-medium text-muted-foreground">{row.expectedVolumes || "—"} un</span>
    },
    {
      id: "recebido",
      header: "Recebido",
      cell: (row) => <span className="font-bold">{row.receivedVolumes || "—"} un</span>
    },
    {
      id: "data",
      header: "Data",
      cell: (row) => <span>{new Date(row.receivedAt).toLocaleDateString("pt-BR")}</span>,
      enableSorting: true,
      sortingKey: "receivedAt"
    },
    {
      id: "status",
      header: "Situação",
      cell: (row) => <PurchaseStatusBadge status={row.status} />
    }
  ];

  return (
    <PurchasePageLayout isLoading={loading}>
      <PurchasePageHeader
        title="Entrada de Mercadorias"
        description="Conferência física e liberação de entrada no estoque dos depósitos."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Recebimentos" }
        ]}
        actions={
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={loadData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={() => router.push("/compras/recebimentos/novo")}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5 bg-orange-600 text-white hover:bg-orange-700"
            >
              <Plus className="h-4 w-4" />
              Nova Entrada
            </Button>
          </div>
        }
      />

      <PurchaseKpiGrid kpis={kpis} />

      <div className="mt-6">
        <PurchaseFilters
          onChange={setFilterState}
          options={{
            statuses: [
              { id: "all", name: "Todos" },
              { id: "DRAFT", name: "Rascunho" },
              { id: "PENDING_REVIEW", name: "Aguardando Liberação" },
              { id: "POSTED", name: "Efetivado" }
            ]
          }}
        />
      </div>

      <div className="mt-6">
        <PurchaseDataTable
          columns={columns}
          data={receipts}
          onRowClick={(row) => router.push(`/compras/recebimentos/${row.id}`)}
        />
      </div>
    </PurchasePageLayout>
  );
}
