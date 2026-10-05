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
import { RefreshCcw, AlertTriangle, ArrowRight, Check } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

type ExecutiveAlert = {
  id: string;
  severity: "info" | "warning" | "critical";
  title: string;
  description: string;
  targetRoute: string;
  detectedAt: string;
  status: "open" | "acknowledged" | "resolved";
};

export default function AlertasExecutivosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [alerts, setAlerts] = useState<ExecutiveAlert[]>(
    [
      {
        id: "1",
        severity: "critical",
        title: "Inadimplência acima da meta",
        description: "Contas a receber vencidas ultrapassaram a tolerância de 5%.",
        targetRoute: "/financeiro/contas-receber?status=overdue",
        detectedAt: "2026-07-10T08:00:00Z",
        status: "open"
      },
      {
        id: "2",
        severity: "warning",
        title: "Bancada de montagem com sobrecarga",
        description: "O volume de OS pendentes excede a capacidade de entrega prometida do dia.",
        targetRoute: "/laboratorio/fila-producao?slaStatus=overdue",
        detectedAt: "2026-07-10T12:00:00Z",
        status: "open"
      }
    ]
  );

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleAcknowledge = (id: string) => {
    setAlerts(prev =>
      prev.map(a => (a.id === id ? { ...a, status: "acknowledged" } : a))
    );
    toast.success("Alerta reconhecido!", {
      description: "Encaminhado para a fila de tratamentos operacionais."
    });
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "alerta",
      header: "Alerta Gerencial",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold flex items-center gap-1.5">
            <span className={cn(
              "w-2.5 h-2.5 rounded-full shrink-0",
              row.severity === "critical" && "bg-rose-500",
              row.severity === "warning" && "bg-amber-500",
              row.severity === "info" && "bg-sky-500"
            )} />
            {row.title}
          </div>
          <p className="text-[10px] text-muted-foreground">{row.description}</p>
        </div>
      )
    },
    {
      id: "data",
      header: "Detecção",
      cell: (row) => <span>{new Date(row.detectedAt).toLocaleString("pt-BR")}</span>
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          {row.status === "open" && (
            <Button
              size="xs"
              onClick={() => handleAcknowledge(row.id)}
              className="rounded-full h-7 px-3.5 gap-1"
            >
              <Check className="h-3.5 w-3.5" /> Reconhecer
            </Button>
          )}
          <Button
            size="xs"
            variant="outline"
            onClick={() => window.location.href = row.targetRoute}
            className="rounded-full h-7 px-3.5 gap-1 border-border bg-card/65 font-semibold"
          >
            Tratar Alerta <ArrowRight className="h-3.5 w-3.5" />
          </Button>
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Alertas de Atenção Executiva"
        description="Fila consolidada de anomalias logísticas, estouro de orçamento ou fluxo de caixa."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Alertas" }
        ]}
        pageKey="executivo-alertas"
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

      <FinancialDataTable
        columns={columns}
        data={alerts}
      />
    </FinancialPageLayout>
  );
}
