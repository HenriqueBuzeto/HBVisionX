"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives
import { Button } from "@/components/ui/button";

// Icons
import { RefreshCcw, Star, AlertTriangle, Layers } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type StockIssue = {
  id: string;
  sku: string;
  name: string;
  currentStock: number;
  minStock: number;
  status: "ruptura" | "critico" | "excesso";
};

export default function EstoqueDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [issues, setIssues] = useState<StockIssue[]>([
    { id: "1", sku: "ARM-RAYBAN-5021", name: "Armação Ray-Ban Clubmaster", currentStock: 0, minStock: 5, status: "ruptura" },
    { id: "2", sku: "LENT-ESS-VARILUX", name: "Lente Varilux Activity Resina", currentStock: 2, minStock: 3, status: "critico" }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<StockIssue>[] = [
    {
      id: "sku",
      header: "SKU",
      cell: (row) => <span className="font-mono font-bold">{row.sku}</span>
    },
    {
      id: "nome",
      header: "Produto",
      cell: (row) => <span className="font-semibold">{row.name}</span>
    },
    {
      id: "saldo",
      header: "Saldo Físico",
      cell: (row) => (
        <span>
          {row.currentStock} un (Mín: {row.minStock})
        </span>
      )
    },
    {
      id: "status",
      header: "Risco",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.status === "ruptura" && "bg-rose-500/10 text-rose-500",
          row.status === "critico" && "bg-amber-500/10 text-amber-500"
        )}>
          {row.status}
        </span>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Giro & Inventário Executivo"
        description="Monitoramento analítico de rupturas, giro de estoque e insumos de maior liquidez."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Estoque" }
        ]}
        pageKey="executivo-estoque"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={loadData}
            className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
          >
            <RefreshCcw className="h-4 w-4" />
          </Button>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <div className="grid gap-4 sm:grid-cols-2 text-xs">
        {/* Valor Total Imobilizado */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Patrimônio Físico (Valor de Custo)</span>
            <p className="text-muted-foreground mt-1">Custo total ponderado imobilizado em estoque nas filiais.</p>
          </div>
          <strong className="text-2xl font-black text-foreground">{formatBRL(185000 * 100)}</strong>
        </div>

        {/* Giro de Estoque */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Taxa de Giro de Estoque (Turnover)</span>
            <p className="text-muted-foreground mt-1">Frequência média com que o estoque é totalmente vendido e reposto.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-emerald-500">4.5x</span>
            <span className="text-[10px] text-muted-foreground font-semibold">(Anualizado)</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns}
        data={issues}
      />
    </FinancialPageLayout>
  );
}
