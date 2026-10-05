"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Primitives & Icons
import { Button } from "@/components/ui/button";
import { AlertCircle, RefreshCcw, Eye, ShieldCheck, TrendingUp, Settings } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";

export default function VisaoGeralPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [dataConsolidation, setDataConsolidation] = useState<"live" | "consolidated" | "partial">("consolidated");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => {
      setLoading(false);
      setDataConsolidation("live");
    }, 200);
  };

  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      {
        id: "gross_revenue",
        title: "Receita Bruta (PDV)",
        value: 128500.00,
        format: "currency",
        iconName: "trend",
        changePercent: 8.5,
        changeLabel: "vs mês anterior"
      },
      {
        id: "contribution_margin",
        title: "Margem de Contribuição",
        value: 42.8,
        format: "number",
        iconName: "piggy",
        changeLabel: "Deduzido custo de mercadoria (CMV)"
      },
      {
        id: "cash_balance",
        title: "Saldo de Caixa Disponível",
        value: 45200.00,
        format: "currency",
        iconName: "wallet"
      },
      {
        id: "laboratory_sla_compliance",
        title: "SLA do Laboratório",
        value: 94.5,
        format: "number",
        iconName: "users",
        changeLabel: "OS concluídas no prazo prometido"
      }
    ];
  }, []);

  const insights: FinancialInsight[] = useMemo(() => {
    return [
      {
        id: "alert_cash",
        type: "warning",
        message: "Projeção de fluxo de caixa em 7 dias com risco de saldo negativo por inadimplência comercial."
      }
    ];
  }, []);

  return (
    <FinancialPageLayout isLoading={loading}>
      {/* State Consolidation Header Alert */}
      <div className="bg-muted/15 border-b border-border/40 p-3 text-[10px] text-muted-foreground flex justify-between items-center px-6">
        <span className="flex items-center gap-1.5 font-medium">
          <ShieldCheck className="h-3.5 w-3.5 text-emerald-500" />
          Status de Consolidação: <strong className="uppercase">{dataConsolidation}</strong> • Atualizado há 12 min.
        </span>
        <span className="font-mono text-muted-foreground/65">Ref: tenant-matrix-01</span>
      </div>

      <FinancialHeader
        title="Dashboard Executivo Geral"
        description="Painel gerencial integrado para monitoramento estratégico de receitas, caixa, estoques e gargalos."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" }
        ]}
        pageKey="executivo-visao-geral"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={loadData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      <FinancialInsightPanel insights={insights} />

      {/* Main Analytical Grid */}
      <div className="grid gap-4 sm:grid-cols-2 text-xs">
        {/* Metas e Planejado vs Realizado */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm">
          <div className="flex justify-between items-center pb-2 border-b border-border/40">
            <span className="font-bold text-sm">Metas de Margem & Conversão</span>
            <span className="text-[10px] bg-primary/10 text-primary px-2 py-0.5 rounded-full font-bold">YTD</span>
          </div>
          <div className="space-y-3">
            <div>
              <div className="flex justify-between font-bold mb-1">
                <span>Margem de Contribuição Comercial</span>
                <span>85% atingido</span>
              </div>
              <div className="w-full bg-muted/40 h-2 rounded-full overflow-hidden">
                <div className="bg-primary h-full rounded-full" style={{ width: "85%" }}></div>
              </div>
            </div>
            <div>
              <div className="flex justify-between font-bold mb-1">
                <span>Taxa de Conversão Leads</span>
                <span>60% atingido</span>
              </div>
              <div className="w-full bg-muted/40 h-2 rounded-full overflow-hidden">
                <div className="bg-amber-500 h-full rounded-full" style={{ width: "60%" }}></div>
              </div>
            </div>
          </div>
        </div>

        {/* Alertas de Atenção Executiva */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm">
          <div className="flex justify-between items-center pb-2 border-b border-border/40">
            <span className="font-bold text-sm">Atenção Executiva</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-2 py-0.5 rounded-full font-bold uppercase">Ações Rápidas</span>
          </div>
          <div className="space-y-2">
            <div
              className="flex justify-between items-center p-2 rounded-xl bg-muted/15 border border-border/40 cursor-pointer hover:bg-muted/30 transition-colors"
              onClick={() => window.location.href = "/dashboard-executivo/alertas"}
            >
              <div>
                <span className="font-bold">6 Contas a Pagar sem previsão de caixa</span>
                <p className="text-[10px] text-muted-foreground">Vencendo nos próximos 3 dias</p>
              </div>
              <TrendingUp className="h-4 w-4 text-rose-500" />
            </div>
          </div>
        </div>
      </div>

      <FinancialFilters onChange={setFilterState} />
    </FinancialPageLayout>
  );
}
