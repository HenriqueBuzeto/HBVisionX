"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives & Icons
import { Button } from "@/components/ui/button";
import { RefreshCcw, Landmark, ArrowUpRight, ArrowDownRight, Percent } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type DreRow = {
  id: string;
  category: string;
  value: number;
  pct: number;
  type: "revenue" | "expense" | "result";
};

export default function FinanceiroDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const dreData: DreRow[] = useMemo(() => {
    return [
      { id: "1", category: "Receita Bruta de Vendas", value: 128500.00, pct: 100, type: "revenue" },
      { id: "2", category: "(-) Deduções e Impostos", value: -12850.00, pct: -10, type: "expense" },
      { id: "3", category: "Receita Líquida", value: 115650.00, pct: 90, type: "result" },
      { id: "4", category: "(-) Custo de Mercadoria (CMV)", value: -55000.00, pct: -42.8, type: "expense" },
      { id: "5", category: "Margem de Contribuição", value: 60650.00, pct: 47.2, type: "result" },
      { id: "6", category: "(-) Despesas Operacionais (Fixas)", value: -15000.00, pct: -11.6, type: "expense" },
      { id: "7", category: "Resultado Líquido (Lucro)", value: 45650.00, pct: 35.6, type: "result" }
    ];
  }, []);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<DreRow>[] = [
    {
      id: "categoria",
      header: "Linha da DRE",
      cell: (row) => (
        <span className={cn(
          "font-semibold text-xs",
          row.type === "result" && "font-bold text-foreground",
          row.type === "expense" && "text-muted-foreground pl-4"
        )}>
          {row.category}
        </span>
      )
    },
    {
      id: "valor",
      header: "Valor Contábil",
      cell: (row) => (
        <span className={cn(
          "font-bold",
          row.value < 0 ? "text-rose-500" : "text-foreground"
        )}>
          {formatBRL(Math.abs(row.value) * 100)}
        </span>
      )
    },
    {
      id: "pct",
      header: "% da Rec. Bruta",
      cell: (row) => (
        <span className="font-mono text-muted-foreground font-semibold">
          {row.pct > 0 ? `+${row.pct}%` : `${row.pct}%`}
        </span>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="DRE & Fluxo de Caixa Executivo"
        description="Demonstrativo de Resultados do Exercício consolidado por competência e liquidez de caixa."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Financeiro" }
        ]}
        pageKey="executivo-financeiro"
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
        {/* Cash Flow Summary */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm">
          <span className="font-bold text-sm block">Previsibilidade de Caixa (Próximos 30 dias)</span>
          <div className="grid grid-cols-2 gap-3">
            <div className="p-3 bg-emerald-500/5 rounded-xl border border-emerald-500/10">
              <span className="text-muted-foreground block text-[10px]">Total a Receber</span>
              <strong className="text-emerald-500 text-sm flex items-center gap-0.5">
                {formatBRL(82500 * 100)} <ArrowUpRight className="h-4 w-4" />
              </strong>
            </div>
            <div className="p-3 bg-rose-500/5 rounded-xl border border-rose-500/10">
              <span className="text-muted-foreground block text-[10px]">Total a Pagar</span>
              <strong className="text-rose-500 text-sm flex items-center gap-0.5">
                {formatBRL(35000 * 100)} <ArrowDownRight className="h-4 w-4" />
              </strong>
            </div>
          </div>
        </div>

        {/* Inadimplência Alert Card */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Índice de Inadimplência Geral</span>
            <p className="text-muted-foreground mt-1">Percentual de faturamento vencido há mais de 30 dias na base comercial.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-rose-500">4.2%</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-1.5 py-0.5 rounded-full font-bold uppercase">Meta: &lt; 3.0%</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns}
        data={dreData}
      />
    </FinancialPageLayout>
  );
}
