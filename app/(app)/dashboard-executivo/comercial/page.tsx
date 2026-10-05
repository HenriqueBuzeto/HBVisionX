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
import { RefreshCcw, Star, TrendingUp, Users } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";

type SellerPerformance = {
  id: string;
  sellerName: string;
  salesValue: number;
  opportunitiesCount: number;
  conversionRate: number;
};

export default function ComercialDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [performance, setPerformance] = useState<SellerPerformance[]>([
    { id: "1", sellerName: "Vendedor André", salesValue: 45000.00, opportunitiesCount: 60, conversionRate: 35 },
    { id: "2", sellerName: "Vendedora Clara", salesValue: 38000.00, opportunitiesCount: 50, conversionRate: 30 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "vendedor",
      header: "Vendedor",
      cell: (row) => <span className="font-bold">{row.sellerName}</span>
    },
    {
      id: "vendas",
      header: "Faturamento Gerado",
      cell: (row) => <span className="font-bold">{formatBRL(row.salesValue * 100)}</span>
    },
    {
      id: "atendimentos",
      header: "Oportunidades",
      cell: (row) => <span>{row.opportunitiesCount} leads</span>
    },
    {
      id: "conversao",
      header: "Taxa de Conversão",
      cell: (row) => <span className="font-bold text-emerald-500">{row.conversionRate}%</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Desempenho Comercial & Vendas"
        description="Ranking de vendedores, taxas de conversão de funil e acompanhamento de metas."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Comercial" }
        ]}
        pageKey="executivo-comercial"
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
        {/* Pipeline Value */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Valor Estimado do Funil (Pipeline)</span>
            <p className="text-muted-foreground mt-1">Negociações ativas com fechamento previsto para o mês corrente.</p>
          </div>
          <strong className="text-2xl font-black text-primary">{formatBRL(45000 * 100)}</strong>
        </div>

        {/* Motivo de perda mais frequente */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Causa de Perda de Oportunidades</span>
            <p className="text-muted-foreground mt-1">Motivo mais frequente registrado pelos vendedores no descarte do lead.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-sm font-bold text-rose-500 uppercase">Preço Alto / Concorrente</span>
            <span className="text-[10px] text-muted-foreground font-semibold">(65% das perdas)</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns}
        data={performance}
      />
    </FinancialPageLayout>
  );
}
