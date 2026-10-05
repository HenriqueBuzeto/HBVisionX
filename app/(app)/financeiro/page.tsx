"use client";

import { useEffect, useState, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { useTheme } from "@/components/providers/ThemeProvider";
import { 
  ArrowUpRight, 
  ArrowDownRight, 
  TrendingUp, 
  AlertCircle, 
  Calendar, 
  DollarSign, 
  Clock, 
  ShieldAlert,
  ArrowRight,
  RefreshCcw,
  FileText,
  Lock,
  ShieldCheck
} from "lucide-react";
import { toast } from "sonner";
import {
  Area,
  AreaChart,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import Link from "next/link";
import { apiFetchList } from "@/lib/apiFetch";

type DashboardKpis = {
  receivedToday: number;
  toReceiveToday: number;
  overdueAmount: number;
  upcomingAmount: number;
  paidMonth: number;
  openMonth: number;
  activeCashSessionBalance: number;
  delinquencyRate: number;
};

type CashFlowDay = {
  date: string;
  actualInflow: number;
  actualOutflow: number;
  forecastedInflow: number;
  forecastedOutflow: number;
  netActual: number;
  netForecast: number;
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function FinancePage() {
  return (
    <RouteGuard permission="finance.dashboard.view">
      <FinanceContent />
    </RouteGuard>
  );
}

function FinanceContent() {
  const { theme } = useTheme();
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<DashboardKpis | null>(null);
  const [cashFlow, setCashFlow] = useState<CashFlowDay[]>([]);
  const isDark = theme === "dark";

  async function loadData() {
    setLoading(true);
    try {
      // Fetch KPIs
      const kpiRes = await fetch("/api/financial/dashboard/kpis");
      if (!kpiRes.ok) throw new Error("Erro ao carregar KPIs do financeiro");
      const kpiData = await kpiRes.json();
      setKpis(kpiData);

      // Fetch Cash Flow (default range last 15 days to next 15 days)
      const flowRes = await fetch("/api/financial/cash-flow");
      if (!flowRes.ok) throw new Error("Erro ao carregar fluxo de caixa");
      const flowData = await flowRes.json();
      setCashFlow(flowData);
    } catch (e: any) {
      toast.error("Erro ao carregar dados financeiros", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadData();
  }, []);

  const chartData = useMemo(() => {
    return cashFlow.map((day) => ({
      ...day,
      formattedDate: new Date(day.date).toLocaleDateString("pt-BR", {
        day: "2-digit",
        month: "short"
      })
    }));
  }, [cashFlow]);

  return (
    <div className="space-y-6 pb-12">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="space-y-1">
          <Breadcrumbs
            items={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Financeiro" }
            ]}
          />
          <PageTitle
            title="Painel Financeiro"
            description="Visão unificada de fluxo de caixa, inadimplência e conciliação de contas."
          />
        </div>

        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            onClick={loadData}
            disabled={loading}
            className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-card/60 px-4 font-medium"
          >
            <RefreshCcw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
            Sincronizar
          </Button>

          <Link href="/financeiro/alcadas">
            <Button size="sm" variant="outline" className="h-9 rounded-full px-4 font-medium gap-2 border-amber-500/40 text-amber-600 dark:text-amber-400 bg-amber-500/10 hover:bg-amber-500/20">
              <ShieldCheck className="h-4 w-4" />
              Alçadas de Aprovação
            </Button>
          </Link>
          <Link href="/financeiro/fechamento">
            <Button size="sm" variant="outline" className="h-9 rounded-full px-4 font-medium gap-2 border-emerald-600/40 text-emerald-700 dark:text-emerald-400 bg-emerald-500/10 hover:bg-emerald-500/20">
              <Lock className="h-4 w-4" />
              Fechamento Mensal
            </Button>
          </Link>
          <Link href="/financeiro/relatorios">
            <Button size="sm" variant="outline" className="h-9 rounded-full px-4 font-medium gap-2 border-primary/40 text-primary">
              <FileText className="h-4 w-4" />
              Hub de Relatórios
            </Button>
          </Link>
          <Link href="/financeiro/receber">
            <Button size="sm" className="h-9 rounded-full px-4 font-medium">
              Contas a Receber
            </Button>
          </Link>
        </div>
      </div>

      {loading || !kpis ? (
        <>
          <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
            {Array.from({ length: 4 }).map((_, i) => (
              <Skeleton key={i} className="h-28 rounded-2xl" />
            ))}
          </div>
          <Skeleton className="h-[350px] w-full rounded-2xl" />
        </>
      ) : (
        <>
          {/* Main KPI Cards */}
          <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
            {/* Card 1: Caixa Atual */}
            <div className="relative overflow-hidden rounded-2xl border bg-card p-5 shadow-sm transition-all hover:shadow-md">
              <div className="flex items-center justify-between">
                <span className="text-[12px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Saldo em Caixa (Aberto)
                </span>
                <div className="rounded-lg bg-emerald-500/10 p-2 text-emerald-500">
                  <DollarSign className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-3xl font-bold tracking-tight text-foreground">
                  {kpis.activeCashSessionBalance.toLocaleString("pt-BR", {
                    style: "currency",
                    currency: "BRL"
                  })}
                </span>
                <p className="mt-1 text-[11px] text-muted-foreground">
                  Somatório das sessões de caixa ativas na filial.
                </p>
              </div>
            </div>

            {/* Card 2: Recebido Hoje */}
            <div className="relative overflow-hidden rounded-2xl border bg-card p-5 shadow-sm transition-all hover:shadow-md">
              <div className="flex items-center justify-between">
                <span className="text-[12px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Recebido Hoje
                </span>
                <div className="rounded-lg bg-blue-500/10 p-2 text-blue-500">
                  <ArrowUpRight className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-3xl font-bold tracking-tight text-foreground">
                  {kpis.receivedToday.toLocaleString("pt-BR", {
                    style: "currency",
                    currency: "BRL"
                  })}
                </span>
                <p className="mt-1 text-[11px] text-muted-foreground">
                  Previsão para hoje: {kpis.toReceiveToday.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                </p>
              </div>
            </div>

            {/* Card 3: Atrasado (Inadimplência) */}
            <div className="relative overflow-hidden rounded-2xl border bg-card p-5 shadow-sm transition-all hover:shadow-md">
              <div className="flex items-center justify-between">
                <span className="text-[12px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Títulos em Atraso
                </span>
                <div className="rounded-lg bg-rose-500/10 p-2 text-rose-500">
                  <AlertCircle className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-3xl font-bold tracking-tight text-rose-500">
                  {kpis.overdueAmount.toLocaleString("pt-BR", {
                    style: "currency",
                    currency: "BRL"
                  })}
                </span>
                <p className="mt-1 text-[11px] text-muted-foreground">
                  Próximos a vencer: {kpis.upcomingAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                </p>
              </div>
            </div>

            {/* Card 4: Taxa de Inadimplência */}
            <div className="relative overflow-hidden rounded-2xl border bg-card p-5 shadow-sm transition-all hover:shadow-md">
              <div className="flex items-center justify-between">
                <span className="text-[12px] font-semibold uppercase tracking-wider text-muted-foreground">
                  Índice de Inadimplência
                </span>
                <div className="rounded-lg bg-amber-500/10 p-2 text-amber-500">
                  <ShieldAlert className="h-5 w-5" />
                </div>
              </div>
              <div className="mt-3">
                <span className="text-3xl font-bold tracking-tight text-foreground">
                  {(kpis.delinquencyRate * 100).toLocaleString("pt-BR", {
                    maximumFractionDigits: 1
                  })}%
                </span>
                <p className="mt-1 text-[11px] text-muted-foreground">
                  Proporção de vencidos sobre o total a receber.
                </p>
              </div>
            </div>
          </div>

          {/* Quick Navigation Cards */}
          <div className="grid gap-4 sm:grid-cols-3">
            <Link href="/financeiro/receber" className="group rounded-2xl border bg-card p-4 transition-all hover:bg-muted/40">
              <div className="flex items-center justify-between">
                <div>
                  <h4 className="font-semibold text-foreground">Contas a Receber</h4>
                  <p className="text-xs text-muted-foreground mt-0.5">Gerenciar recebíveis de clientes</p>
                </div>
                <ArrowRight className="h-5 w-5 text-muted-foreground transition-transform group-hover:translate-x-1" />
              </div>
            </Link>

            <Link href="/financeiro/pagar" className="group rounded-2xl border bg-card p-4 transition-all hover:bg-muted/40">
              <div className="flex items-center justify-between">
                <div>
                  <h4 className="font-semibold text-foreground">Contas a Pagar</h4>
                  <p className="text-xs text-muted-foreground mt-0.5">Gerenciar pagamentos e despesas</p>
                </div>
                <ArrowRight className="h-5 w-5 text-muted-foreground transition-transform group-hover:translate-x-1" />
              </div>
            </Link>

            <Link href="/fornecedores" className="group rounded-2xl border bg-card p-4 transition-all hover:bg-muted/40">
              <div className="flex items-center justify-between">
                <div>
                  <h4 className="font-semibold text-foreground">Fornecedores</h4>
                  <p className="text-xs text-muted-foreground mt-0.5">Gerenciar fornecedores e contatos</p>
                </div>
                <ArrowRight className="h-5 w-5 text-muted-foreground transition-transform group-hover:translate-x-1" />
              </div>
            </Link>
          </div>

          {/* Cash Flow Chart */}
          <div className="rounded-2xl border bg-card p-6 shadow-sm">
            <div className="mb-6 flex items-start justify-between">
              <div>
                <h3 className="text-lg font-bold tracking-tight text-foreground">Fluxo de Caixa Previsto vs Realizado</h3>
                <p className="text-xs text-muted-foreground">
                  Comparativo de entradas e saídas reais contra previsões de títulos.
                </p>
              </div>
              <div className="flex items-center gap-4 text-xs">
                <div className="flex items-center gap-1.5">
                  <div className="h-3 w-3 rounded-full bg-emerald-500" />
                  <span className="text-muted-foreground">Entradas Reais</span>
                </div>
                <div className="flex items-center gap-1.5">
                  <div className="h-3 w-3 rounded-full bg-rose-500" />
                  <span className="text-muted-foreground">Saídas Reais</span>
                </div>
                <div className="flex items-center gap-1.5">
                  <div className="h-3 w-3 rounded-full bg-emerald-500/40" />
                  <span className="text-muted-foreground">Previsto Receber</span>
                </div>
                <div className="flex items-center gap-1.5">
                  <div className="h-3 w-3 rounded-full bg-rose-500/40" />
                  <span className="text-muted-foreground">Previsto Pagar</span>
                </div>
              </div>
            </div>

            <div className="h-72">
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={chartData}>
                  <defs>
                    <linearGradient id="colorInflow" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#10b981" stopOpacity={0.2}/>
                      <stop offset="95%" stopColor="#10b981" stopOpacity={0}/>
                    </linearGradient>
                    <linearGradient id="colorOutflow" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#f43f5e" stopOpacity={0.2}/>
                      <stop offset="95%" stopColor="#f43f5e" stopOpacity={0}/>
                    </linearGradient>
                  </defs>
                  <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.1} />
                  <XAxis 
                    dataKey="formattedDate" 
                    tick={{ fontSize: 10 }} 
                    axisLine={false} 
                    tickLine={false} 
                  />
                  <YAxis 
                    tick={{ fontSize: 10 }} 
                    axisLine={false} 
                    tickLine={false} 
                    tickFormatter={(val) => `R$ ${val}`}
                  />
                  <Tooltip
                    formatter={(val: any) => Number(val || 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                    contentStyle={{
                      fontSize: "12px",
                      borderRadius: "8px",
                      backgroundColor: isDark ? "#1e293b" : "#ffffff",
                      borderColor: isDark ? "#334155" : "#e2e8f0"
                    }}
                  />
                  <Area 
                    type="monotone" 
                    dataKey="actualInflow" 
                    name="Entrada Real"
                    stroke="#10b981" 
                    fillOpacity={1} 
                    fill="url(#colorInflow)" 
                    strokeWidth={2}
                  />
                  <Area 
                    type="monotone" 
                    dataKey="actualOutflow" 
                    name="Saída Real"
                    stroke="#f43f5e" 
                    fillOpacity={1} 
                    fill="url(#colorOutflow)" 
                    strokeWidth={2}
                  />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
