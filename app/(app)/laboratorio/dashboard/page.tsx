"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Icons & Primitives
import { Button } from "@/components/ui/button";
import { RefreshCcw, ShieldAlert, Users, Clock, AlertTriangle } from "lucide-react";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend } from "recharts";

export default function LabDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      {
        id: "os_abertas",
        title: "OS em Aberto",
        value: 34,
        format: "number",
        iconName: "receipt"
      },
      {
        id: "os_sem_responsavel",
        title: "OS Sem Técnico",
        value: 5,
        format: "number",
        iconName: "users",
        changeLabel: "Aguardando alocação"
      },
      {
        id: "sla_cumprido",
        title: "Cumprimento de SLA",
        value: 94.8,
        format: "number",
        iconName: "trend",
        changeLabel: "Meta 95% do laboratório"
      },
      {
        id: "taxa_retrabalho",
        title: "Taxa de Retrabalho",
        value: 2.1,
        format: "number",
        iconName: "warning",
        changeLabel: "Reprovações no CQ"
      }
    ];
  }, []);

  const insights: FinancialInsight[] = useMemo(() => {
    return [
      {
        id: "os_atrasadas_critico",
        type: "error",
        message: "Existem 3 ordens de serviço atrasadas há mais de 48 horas na bancada de Montagem."
      },
      {
        id: "lentes_espera",
        type: "warning",
        message: "4 ordens no status 'waiting_lens' aguardando entrega do fornecedor Essilor."
      }
    ];
  }, []);

  const chartData = [
    { name: "Matriz", Interna: 120, Externa: 30 },
    { name: "Shopping", Interna: 85, Externa: 40 }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Painel do Laboratório"
        description="Acompanhamento operacional de ordens de serviço, gargalos de produção e SLAs."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Painel" }
        ]}
        pageKey="laboratorio-dashboard"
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

      <FinancialKpiGrid kpis={kpis} />

      <FinancialInsightPanel insights={insights} />

      <div className="grid gap-4 md:grid-cols-2">
        <FinancialChartCard title="Produção por Filial (Interno vs. Externo)" description="Distribuição física do volume de montagens executadas nas filiais ou parceiros terceiros.">
          <ResponsiveContainer width="100%" height={260}>
            <BarChart data={chartData} margin={{ top: 10, right: 10, left: 10, bottom: 0 }}>
              <CartesianGrid strokeDasharray="3 3" vertical={false} strokeOpacity={0.1} />
              <XAxis dataKey="name" strokeOpacity={0.3} style={{ fontSize: "10px" }} />
              <YAxis strokeOpacity={0.3} style={{ fontSize: "10px" }} />
              <RechartsTooltip />
              <Legend verticalAlign="top" height={36} iconType="circle" />
              <Bar dataKey="Interna" fill="#3b82f6" radius={[6, 6, 0, 0]} maxBarSize={30} />
              <Bar dataKey="Externa" fill="#06b6d4" radius={[6, 6, 0, 0]} maxBarSize={30} />
            </BarChart>
          </ResponsiveContainer>
        </FinancialChartCard>

        {/* Actionable Queue Card */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm text-xs">
          <div className="flex justify-between items-center pb-2 border-b border-border/40">
            <span className="font-bold text-sm">Gargalos e Fila Estacionária</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-2 py-0.5 rounded-full font-bold uppercase">Crítico</span>
          </div>
          <div className="space-y-2">
            <div className="flex items-center justify-between p-2.5 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40">
              <div className="space-y-0.5">
                <span className="font-bold">ARM-RAYBAN-5021 (OS-0288)</span>
                <p className="text-[10px] text-muted-foreground">Bancada: Montagem • Responsável: Técnico André</p>
              </div>
              <div className="flex items-center gap-1 text-rose-500 font-bold">
                <Clock className="h-3.5 w-3.5" />
                <span>3.2d</span>
              </div>
            </div>
            <div className="flex items-center justify-between p-2.5 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40">
              <div className="space-y-0.5">
                <span className="font-bold">LEN-VARILUX-TRANS (OS-0289)</span>
                <p className="text-[10px] text-muted-foreground">Bancada: Ajuste Final • Responsável: Sem técnico</p>
              </div>
              <div className="flex items-center gap-1 text-amber-500 font-bold">
                <Clock className="h-3.5 w-3.5" />
                <span>1.8d</span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <FinancialFilters onChange={setFilterState} />
    </FinancialPageLayout>
  );
}
