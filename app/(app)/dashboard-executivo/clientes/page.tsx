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
import { RefreshCcw, Star, Users, Heart } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type RfmCohort = {
  id: string;
  cohortName: string;
  customersCount: number;
  avgLtv: number;
};

export default function ClientesCrmDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [cohorts, setCohorts] = useState<RfmCohort[]>([
    { id: "1", cohortName: "Campeões (VIP)", customersCount: 45, avgLtv: 2450.00 },
    { id: "2", cohortName: "Clientes Ativos", customersCount: 180, avgLtv: 980.00 },
    { id: "3", cohortName: "Em Risco de Churn", customersCount: 25, avgLtv: 450.00 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "cohort",
      header: "Coorte RFM",
      cell: (row) => <span className="font-bold">{row.cohortName}</span>
    },
    {
      id: "contatos",
      header: "Volume de Clientes",
      cell: (row) => <span>{row.customersCount} contatos</span>
    },
    {
      id: "ltv",
      header: "LTV Médio Coorte",
      cell: (row) => <span className="font-bold text-emerald-500">R$ {row.avgLtv.toFixed(2)}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="CRM & Retenção Executiva"
        description="Monitoramento de LTV, saúde da base (RFM) e índice Net Promoter Score (NPS) geral."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Clientes" }
        ]}
        pageKey="executivo-clientes"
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
        {/* NPS */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Net Promoter Score (NPS) Consolidado</span>
            <p className="text-muted-foreground mt-1">Nível de fidelidade dos clientes após recebimento dos óculos/lentes.</p>
          </div>
          <strong className="text-2xl font-black text-emerald-500">NPS 82</strong>
        </div>

        {/* Churn Risk */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Clientes em Risco Crítico de Inatividade</span>
            <p className="text-muted-foreground mt-1">Clientes inativos há mais de 330 dias cuja receita médica de lentes expirou.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-rose-500">14% da base</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-1.5 py-0.5 rounded-full font-bold uppercase">Atenção</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns}
        data={cohorts}
      />
    </FinancialPageLayout>
  );
}
