"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Icons & Primitives
import { Button } from "@/components/ui/button";
import { RefreshCcw, AlertTriangle, Users, Clock, ArrowRight } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";

export default function CrmDashboardPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      {
        id: "leads_novos",
        title: "Leads Novos",
        value: 125,
        format: "number",
        iconName: "users",
        changePercent: 12,
        changeLabel: "vs mês anterior"
      },
      {
        id: "taxa_conversao",
        title: "Taxa de Conversão",
        value: 28.5,
        format: "number",
        iconName: "trend",
        changeLabel: "Leads convertidos em vendas"
      },
      {
        id: "ticket_medio",
        title: "Ticket Médio",
        value: 480.00,
        format: "currency",
        iconName: "piggy"
      },
      {
        id: "valor_pipeline",
        title: "Valor do Pipeline",
        value: 45000.00,
        format: "currency",
        iconName: "piggy",
        changeLabel: "Oportunidades em aberto"
      }
    ];
  }, []);

  const insights: FinancialInsight[] = useMemo(() => {
    return [
      {
        id: "leads_no_contact",
        type: "warning",
        message: "Existem 12 leads novos aguardando o primeiro contato comercial."
      },
      {
        id: "followups_overdue",
        type: "error",
        message: "Atenção: 5 follow-ups de orçamentos estão com data de contato vencida."
      }
    ];
  }, []);

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Painel do CRM"
        description="Acompanhamento de conversões, funis de vendas, metas e follow-ups de prospecção."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Painel" }
        ]}
        pageKey="crm-dashboard"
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

      {/* Actionable lists rows */}
      <div className="grid gap-4 sm:grid-cols-2 text-xs">
        {/* Leads sem contato */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm">
          <div className="flex justify-between items-center pb-2 border-b border-border/40">
            <span className="font-bold text-sm">Fila de Leads Sem Contato</span>
            <span className="text-[10px] bg-amber-500/10 text-amber-500 px-2 py-0.5 rounded-full font-bold uppercase">Ação Comercial</span>
          </div>
          <div className="space-y-2">
            <div className="flex items-center justify-between p-2.5 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40">
              <div>
                <span className="font-bold">Roberta Alencar</span>
                <p className="text-[10px] text-muted-foreground">Origem: Instagram • Adicionado em D-1</p>
              </div>
              <Button size="xs" variant="outline" className="rounded-full flex items-center gap-1">
                Iniciar Contato <ArrowRight className="h-3 w-3" />
              </Button>
            </div>
          </div>
        </div>

        {/* Orçamentos abandonados */}
        <div className="rounded-2xl border border-border bg-card p-4 space-y-3 shadow-sm">
          <div className="flex justify-between items-center pb-2 border-b border-border/40">
            <span className="font-bold text-sm">Orçamentos Abandonados (+48h)</span>
            <span className="text-[10px] bg-rose-500/10 text-rose-500 px-2 py-0.5 rounded-full font-bold uppercase">Recuperação</span>
          </div>
          <div className="space-y-2">
            <div className="flex items-center justify-between p-2.5 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40">
              <div>
                <span className="font-bold">Marcos Silva - R$ 850,00</span>
                <p className="text-[10px] text-muted-foreground">Último contato há 3 dias • Lente Multifocal</p>
              </div>
              <Button size="xs" variant="outline" className="rounded-full flex items-center gap-1">
                Recuperar Orçamento <ArrowRight className="h-3 w-3" />
              </Button>
            </div>
          </div>
        </div>
      </div>

      <FinancialFilters onChange={setFilterState} />
    </FinancialPageLayout>
  );
}
