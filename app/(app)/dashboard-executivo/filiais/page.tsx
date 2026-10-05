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
import { RefreshCcw, Star, ShieldCheck, ArrowRight, BarChart } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type BranchComparison = {
  id: string;
  name: string;
  grossRevenue: number;
  contributionMargin: number;
  executiveScore: number; // calculated gerencial score 0-100
  slaPercent: number;
  npsScore: number;
};

export default function FiliaisDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [branches, setBranches] = useState<BranchComparison[]>([
    { id: "1", name: "Filial Centro / Matriz", grossRevenue: 128500.00, contributionMargin: 42.8, executiveScore: 92, slaPercent: 94.5, npsScore: 82 },
    { id: "2", name: "Filial Shopping Sul", grossRevenue: 95000.00, contributionMargin: 46.5, executiveScore: 88, slaPercent: 98.0, npsScore: 89 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<BranchComparison>[] = [
    {
      id: "filial",
      header: "Filial",
      cell: (row) => <span className="font-bold">{row.name}</span>
    },
    {
      id: "faturamento",
      header: "Receita Bruta",
      cell: (row) => <span className="font-bold">{formatBRL(row.grossRevenue * 100)}</span>
    },
    {
      id: "margem",
      header: "Margem de Contribuição",
      cell: (row) => <span>{row.contributionMargin}%</span>
    },
    {
      id: "score",
      header: "Executive Score",
      cell: (row) => (
        <span className="font-bold text-primary">
          {row.executiveScore} / 100
        </span>
      )
    },
    {
      id: "sla",
      header: "SLA Produção",
      cell: (row) => <span className="text-emerald-500 font-semibold">{row.slaPercent}%</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Comparativo de Filiais (Benchmark)"
        description="Avaliação multi-dimensional e ranqueamento de unidades por faturamento, rentabilidade e SLA."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Filiais" }
        ]}
        pageKey="executivo-filiais"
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

      {/* Benchmark Insight Alerts */}
      <div className="rounded-2xl border border-primary/20 bg-primary/5 p-4 flex flex-col space-y-2 text-xs text-foreground font-medium leading-relaxed shadow-sm">
        <span className="font-bold text-sm block">💡 Insights de Benchmark</span>
        <ul className="list-disc pl-4 space-y-1">
          <li>A **Filial Centro** faturou 35% mais que a **Filial Shopping**, mas sua margem operacional é 3.7% menor devido a descontos excessivos autorizados no PDV.</li>
          <li>A **Filial Shopping** apresenta uma taxa de aprovação de primeira (FPY) superior em 3.5%, reduzindo perdas e retrabalhos de montagem.</li>
        </ul>
      </div>

      <FinancialDataTable
        columns={columns}
        data={branches}
      />
    </FinancialPageLayout>
  );
}
