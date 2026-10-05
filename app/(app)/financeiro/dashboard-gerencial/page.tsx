"use client";

import { useState, useEffect, useMemo } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

// Layout & UI Core
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Switch } from "@/components/ui/switch";
import { Label } from "@/components/ui/label";
import { Progress } from "@/components/ui/progress";

import {
  TrendingUp,
  TrendingDown,
  DollarSign,
  Calendar,
  AlertTriangle,
  ArrowUpRight,
  ArrowDownRight,
  Building2,
  RefreshCcw,
  Target,
  Percent,
  Wallet,
  Clock,
  ExternalLink
} from "lucide-react";

import { formatBRL } from "@/lib/finance/money";
import { cn } from "@/lib/utils";
import { FinancialKpi } from "@/components/financial/types";

type KpiMetric = {
  key: string;
  label: string;
  currentValue: number;
  previousValue: number;
  variationPercent?: number | null;
  comparisonAvailable: boolean;
  format: "currency" | "number" | "percent";
  drillDownUrl: string;
};

type SalesGoalStatus = {
  targetAmount: number;
  achievedAmount: number;
  achievedPercent: number;
  projectedClosingAmount: number;
};

type ExecutiveSummaryData = {
  grossRevenue: KpiMetric;
  netRealizedInflow: KpiMetric;
  averageTicket: KpiMetric;
  overdueReceivables: KpiMetric;
  overduePayables: KpiMetric;
  consolidatedCurrentBalance: KpiMetric;
  projected30DaysBalance: KpiMetric;
  acquirerFeeDiscrepancy: KpiMetric;
  salesGoal: SalesGoalStatus;
};

export default function DashboardGerencialPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [period, setPeriod] = useState("30");
  const [includeAllBranches, setIncludeAllBranches] = useState(false);

  const [data, setData] = useState<ExecutiveSummaryData>({
    grossRevenue: { key: "gross_revenue", label: "Faturamento Bruto", currentValue: 125000.00, previousValue: 110000.00, variationPercent: 13.64, comparisonAvailable: true, format: "currency", drillDownUrl: "/vendas?status=completed" },
    netRealizedInflow: { key: "net_realized_inflow", label: "Recebimento Líquido Realizado", currentValue: 118400.00, previousValue: 105000.00, variationPercent: 12.76, comparisonAvailable: true, format: "currency", drillDownUrl: "/financeiro/caixa" },
    averageTicket: { key: "average_ticket", label: "Ticket Médio", currentValue: 450.00, previousValue: 420.00, variationPercent: 7.14, comparisonAvailable: true, format: "currency", drillDownUrl: "/vendas" },
    overdueReceivables: { key: "overdue_receivables", label: "Recebíveis Vencidos", currentValue: 12450.00, previousValue: 0, variationPercent: null, comparisonAvailable: false, format: "currency", drillDownUrl: "/financeiro/receber?status=OVERDUE" },
    overduePayables: { key: "overdue_payables", label: "Pagáveis Vencidos", currentValue: 5200.00, previousValue: 0, variationPercent: null, comparisonAvailable: false, format: "currency", drillDownUrl: "/financeiro/pagar?status=OVERDUE" },
    consolidatedCurrentBalance: { key: "current_balance", label: "Saldo de Caixa Consolidado", currentValue: 45800.00, previousValue: 38000.00, variationPercent: 20.53, comparisonAvailable: true, format: "currency", drillDownUrl: "/financeiro/caixa" },
    projected30DaysBalance: { key: "projected_balance", label: "Saldo Projetado (30D)", currentValue: 68900.00, previousValue: 52000.00, variationPercent: 32.5, comparisonAvailable: true, format: "currency", drillDownUrl: "/financeiro/fluxo-caixa" },
    acquirerFeeDiscrepancy: { key: "acquirer_mdr_discrepancy", label: "Divergência MDR Adquirentes", currentValue: 340.00, previousValue: 0, variationPercent: null, comparisonAvailable: false, format: "currency", drillDownUrl: "/financeiro/conciliacao?tab=adquirente&status=DIVERGENT" },
    salesGoal: { targetAmount: 150000.00, achievedAmount: 125000.00, achievedPercent: 83.33, projectedClosingAmount: 142000.00 }
  });

  const loadDashboard = async () => {
    setLoading(true);
    try {
      const res = await fetch(`/api/v1/branches/00000000-0000-0000-0000-000000000000/financial/dashboard/executive-kpis?includeAllBranches=${includeAllBranches}`).catch(() => null);
      if (res?.ok) {
        const json = await res.json();
        setData(json);
      }
    } catch (err) {
      toast.error("Erro ao atualizar o Dashboard Gerencial.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadDashboard();
  }, [period, includeAllBranches]);

  // Converter DTO para KpiGrid
  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      { id: "g1", title: data.grossRevenue.label, value: data.grossRevenue.currentValue * 100, format: "currency", iconName: "wallet", changeLabel: data.grossRevenue.comparisonAvailable ? `${data.grossRevenue.variationPercent}% vs período anterior` : "Base zero" },
      { id: "g2", title: data.netRealizedInflow.label, value: data.netRealizedInflow.currentValue * 100, format: "currency", iconName: "verify", changeLabel: data.netRealizedInflow.comparisonAvailable ? `${data.netRealizedInflow.variationPercent}% vs período anterior` : "Base zero" },
      { id: "g3", title: data.averageTicket.label, value: data.averageTicket.currentValue * 100, format: "currency", iconName: "wallet" },
      { id: "g4", title: data.consolidatedCurrentBalance.label, value: data.consolidatedCurrentBalance.currentValue * 100, format: "currency", iconName: "verify" }
    ];
  }, [data]);

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Dashboard Financeiro Gerencial"
        description="Visão executiva consolidadora de faturamento, caixa, adquirentes e inadimplência."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Visão Gerencial" }
        ]}
        pageKey="dashboard-gerencial"
        actions={
          <div className="flex items-center gap-3">
            <div className="flex items-center space-x-2 bg-card/60 border border-border px-3 py-1.5 rounded-full">
              <Switch id="all-branches" checked={includeAllBranches} onCheckedChange={setIncludeAllBranches} />
              <Label htmlFor="all-branches" className="text-xs font-bold cursor-pointer flex items-center gap-1">
                <Building2 className="h-3.5 w-3.5 text-primary" /> Consolidar Filiais
              </Label>
            </div>
            <Select value={period} onValueChange={setPeriod}>
              <SelectTrigger className="w-[140px] h-9 rounded-full text-xs font-semibold">
                <SelectValue placeholder="Período" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="7">Últimos 7 dias</SelectItem>
                <SelectItem value="30">Mês Atual</SelectItem>
                <SelectItem value="90">Último Trimestre</SelectItem>
              </SelectContent>
            </Select>
            <Button variant="outline" size="sm" onClick={loadDashboard} className="h-9 w-9 rounded-full p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      {/* Meta de Faturamento Comercial vs Financeiro */}
      <Card className="rounded-2xl border border-primary/20 bg-gradient-to-r from-primary/5 via-card to-card">
        <CardHeader className="pb-2">
          <div className="flex justify-between items-center">
            <CardTitle className="text-sm font-bold flex items-center gap-2">
              <Target className="h-4 w-4 text-primary" /> Meta de Faturamento do Mês
            </CardTitle>
            <Badge variant="outline" className="bg-primary/10 text-primary border-primary/30 font-bold">
              {data.salesGoal.achievedPercent}% Atingido
            </Badge>
          </div>
          <CardDescription className="text-xs">
            Progresso de vendas realizadas em relação à meta orçada para o período.
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-3">
          <Progress value={data.salesGoal.achievedPercent} className="h-2.5 rounded-full" />
          <div className="flex justify-between text-xs font-mono">
            <div>Faturado: <span className="font-bold text-emerald-500">{formatBRL(data.salesGoal.achievedAmount * 100)}</span></div>
            <div>Meta: <span className="font-bold text-foreground">{formatBRL(data.salesGoal.targetAmount * 100)}</span></div>
            <div>Projeção Fechamento: <span className="font-bold text-primary">{formatBRL(data.salesGoal.projectedClosingAmount * 100)}</span></div>
          </div>
        </CardContent>
      </Card>

      {/* Grid de Riscos & Aging Separados (Vencidos a Receber x Vencidos a Pagar) */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        {/* Recebíveis Vencidos */}
        <Card className="rounded-2xl border border-rose-500/20 bg-card hover:border-rose-500/40 transition-colors">
          <CardHeader className="pb-2">
            <div className="flex justify-between items-center">
              <CardTitle className="text-sm font-bold flex items-center gap-2 text-rose-500">
                <AlertTriangle className="h-4 w-4" /> Recebíveis Vencidos (Risco de Inadimplência)
              </CardTitle>
              <Button
                size="xs"
                variant="ghost"
                className="text-xs text-muted-foreground hover:text-foreground gap-1"
                onClick={() => router.push(data.overdueReceivables.drillDownUrl)}
              >
                Abrir Carteira <ExternalLink className="h-3 w-3" />
              </Button>
            </div>
          </CardHeader>
          <CardContent className="space-y-1">
            <div className="text-2xl font-black text-rose-500">{formatBRL(data.overdueReceivables.currentValue * 100)}</div>
            <p className="text-[11px] text-muted-foreground">Títulos de clientes com vencimento ultrapassado que requerem cobrança.</p>
          </CardContent>
        </Card>

        {/* Pagáveis Vencidos */}
        <Card className="rounded-2xl border border-amber-500/20 bg-card hover:border-amber-500/40 transition-colors">
          <CardHeader className="pb-2">
            <div className="flex justify-between items-center">
              <CardTitle className="text-sm font-bold flex items-center gap-2 text-amber-500">
                <Clock className="h-4 w-4" /> Pagáveis Vencidos (Obrigação da Empresa)
              </CardTitle>
              <Button
                size="xs"
                variant="ghost"
                className="text-xs text-muted-foreground hover:text-foreground gap-1"
                onClick={() => router.push(data.overduePayables.drillDownUrl)}
              >
                Ver Contas <ExternalLink className="h-3 w-3" />
              </Button>
            </div>
          </CardHeader>
          <CardContent className="space-y-1">
            <div className="text-2xl font-black text-amber-500">{formatBRL(data.overduePayables.currentValue * 100)}</div>
            <p className="text-[11px] text-muted-foreground">Contas de fornecedores ou despesas operacionais em atraso.</p>
          </CardContent>
        </Card>
      </div>

      {/* Grid de Conciliações & Divergências de Adquirentes */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <Card className="rounded-2xl border border-border bg-card">
          <CardHeader className="pb-2">
            <CardTitle className="text-sm font-bold flex items-center gap-2">
              <Wallet className="h-4 w-4 text-emerald-500" /> Saldo Projetado (30 Dias)
            </CardTitle>
            <CardDescription className="text-xs">Critério oficial idêntico ao Fluxo de Caixa Consolidado.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-2">
            <div className="text-2xl font-black text-emerald-500">{formatBRL(data.projected30DaysBalance.currentValue * 100)}</div>
            <Button
              size="sm"
              variant="outline"
              className="rounded-full text-xs h-8 gap-1"
              onClick={() => router.push(data.projected30DaysBalance.drillDownUrl)}
            >
              Navegar para Fluxo de Caixa <ExternalLink className="h-3 w-3" />
            </Button>
          </CardContent>
        </Card>

        <Card className="rounded-2xl border border-border bg-card">
          <CardHeader className="pb-2">
            <CardTitle className="text-sm font-bold flex items-center gap-2">
              <AlertTriangle className="h-4 w-4 text-rose-400" /> Divergência MDR Acumulada (Adquirentes)
            </CardTitle>
            <CardDescription className="text-xs">Diferença apurada entre a taxa contratada e a cobrada no extrato.</CardDescription>
          </CardHeader>
          <CardContent className="space-y-2">
            <div className="text-2xl font-black text-rose-400">{formatBRL(data.acquirerFeeDiscrepancy.currentValue * 100)}</div>
            <Button
              size="sm"
              variant="outline"
              className="rounded-full text-xs h-8 gap-1 text-rose-400 border-rose-500/30"
              onClick={() => router.push(data.acquirerFeeDiscrepancy.drillDownUrl)}
            >
              Resolver Divergências <ExternalLink className="h-3 w-3" />
            </Button>
          </CardContent>
        </Card>
      </div>
    </FinancialPageLayout>
  );
}
