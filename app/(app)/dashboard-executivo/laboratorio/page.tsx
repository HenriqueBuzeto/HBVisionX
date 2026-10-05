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
import { RefreshCcw, Star, Activity, AlertTriangle } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type LabPerformance = {
  id: string;
  labName: string;
  totalJobs: number;
  slaPercent: number;
  reworkRate: number;
};

export default function LaboratorioDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [performances, setPerformances] = useState<LabPerformance[]>([
    { id: "1", labName: "Bancada Interna Matriz", totalJobs: 125, slaPercent: 94.5, reworkRate: 4.8 },
    { id: "2", labName: "ZEISS Lab Brasil", totalJobs: 45, slaPercent: 98.2, reworkRate: 1.2 }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "lab",
      header: "Bancada / Provedor",
      cell: (row) => <span className="font-bold">{row.labName}</span>
    },
    {
      id: "producao",
      header: "OS Processadas",
      cell: (row) => <span>{row.totalJobs} OS</span>
    },
    {
      id: "sla",
      header: "Cumprimento SLA",
      cell: (row) => <span className="font-bold text-emerald-500">{row.slaPercent}%</span>
    },
    {
      id: "reprovas",
      header: "Taxa de Reprovação (CQ)",
      cell: (row) => <span className="font-bold text-rose-500">{row.reworkRate}%</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Capacidade & Qualidade do Laboratório"
        description="Monitoramento de gargalos em bancadas, tempo médio de produção (SLA) e custos de retrabalho."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Laboratório" }
        ]}
        pageKey="executivo-laboratorio"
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
        {/* FPY */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-4 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Aprovação de Primeira (FPY - First Pass Yield)</span>
            <p className="text-muted-foreground mt-1">Percentual de óculos que passaram no controle de qualidade sem necessidade de retrabalho.</p>
          </div>
          <strong className="text-2xl font-black text-emerald-500">95.2%</strong>
        </div>

        {/* SLA Interno vs Externo */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm flex flex-col justify-between">
          <div>
            <span className="font-bold text-sm block">Tempo Médio de Atendimento Geral</span>
            <p className="text-muted-foreground mt-1">Tempo transcorrido desde a liberação técnica até a entrega física.</p>
          </div>
          <div className="flex items-center gap-2">
            <span className="text-2xl font-black text-foreground">42 horas</span>
            <span className="text-[10px] bg-emerald-500/10 text-emerald-500 px-1.5 py-0.5 rounded-full font-bold uppercase">Meta: 48h</span>
          </div>
        </div>
      </div>

      <FinancialDataTable
        columns={columns}
        data={performances}
      />
    </FinancialPageLayout>
  );
}
