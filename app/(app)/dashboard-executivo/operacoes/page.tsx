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
import { RefreshCcw, Star, Zap, Layers } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type StepExecution = {
  id: string;
  stepName: string;
  avgDurationHours: number;
  status: "normal" | "gargalo";
  activeCount: number;
};

export default function OperacoesDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [steps, setSteps] = useState<StepExecution[]>([
    { id: "1", stepName: "Importação XML / Entrada", avgDurationHours: 4, status: "normal", activeCount: 5 },
    { id: "2", stepName: "Conferência Técnica Receita", avgDurationHours: 12, status: "gargalo", activeCount: 14 },
    { id: "3", stepName: "Manufatura / Surfaçagem", avgDurationHours: 24, status: "normal", activeCount: 8 },
    { id: "4", stepName: "Montagem / Ajuste Final", avgDurationHours: 8, status: "normal", activeCount: 2 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "etapa",
      header: "Etapa do Fluxo Integrado",
      cell: (row) => <span className="font-bold">{row.stepName}</span>
    },
    {
      id: "duracao",
      header: "Tempo Médio de Ciclo",
      cell: (row) => <span>{row.avgDurationHours} horas</span>
    },
    {
      id: "pendentes",
      header: "Ordens Ativas",
      cell: (row) => <span className="font-semibold">{row.activeCount} OS</span>
    },
    {
      id: "status",
      header: "Gargalo",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.status === "gargalo" && "bg-rose-500/10 text-rose-500",
          row.status === "normal" && "bg-emerald-500/10 text-emerald-500"
        )}>
          {row.status}
        </span>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Operações & Tempo de Ciclo Integrado"
        description="Acompanhamento transversal do processo Compras → Recebimento → Estoque → Venda → Laboratório → Entrega."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Operações" }
        ]}
        pageKey="executivo-operacoes"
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
        {/* Tempo total ponta a ponta */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Tempo Total Médio Ponta a Ponta</span>
            <p className="text-muted-foreground mt-1">Duração média acumulada desde a entrada do lead no CRM até a entrega final dos óculos.</p>
          </div>
          <strong className="text-2xl font-black text-foreground">4.8 dias</strong>
        </div>

        {/* OS Atrasadas */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Ordens de Serviço Atrasadas</span>
            <p className="text-muted-foreground mt-1">Ordens ativas cujo prazo de entrega prometido ao cliente foi violado.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-rose-500">3 OS</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-1.5 py-0.5 rounded-full font-bold uppercase">Meta: 0</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns as any}
        data={steps}
      />
    </FinancialPageLayout>
  );
}
