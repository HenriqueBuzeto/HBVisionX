"use client";

import { useEffect, useMemo, useState } from "react";
import { useTheme } from "@/components/providers/ThemeProvider";
import { Download, Filter, RefreshCcw } from "lucide-react";
import { toast } from "sonner";
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { RouteGuard } from "@/components/security/RouteGuard";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { ChartCard } from "@/features/dashboard/components/ChartCard";
import { FinancialAccountsTable } from "@/features/dashboard/components/FinancialAccountsTable";
import type { FinancialPeriod, FinancialSummaryPayload } from "@/features/dashboard/financial-summary-types";

const CHART_COLORS_LIGHT = ["#ea580c", "#c2410c", "#f97316", "#fb923c", "#fdba74"];
const CHART_COLORS_DARK = ["#f97316", "#fb923c", "#fdba74", "#fed7aa", "#ffedd5"];

export default function ResumoFinanceiroPage() {
  const { theme } = useTheme();
  const { can, isLoaded } = useSecurity();
  const [loading, setLoading] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [period, setPeriod] = useState<FinancialPeriod>("month");
  const [branch, setBranch] = useState<"all" | "Matriz" | "Centro" | "Sul">("all");
  const [data, setData] = useState<FinancialSummaryPayload | null>(null);

  const isDark = theme === "dark";
  const chartColors = isDark ? CHART_COLORS_DARK : CHART_COLORS_LIGHT;

  useEffect(() => {
    setMounted(true);
  }, []);

  useEffect(() => {
    if (!mounted || !isLoaded) return;
    if (!can("finance.dashboard.view")) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const url = new URL("/api/dashboard/financial-summary", window.location.origin);
        url.searchParams.set("period", period);
        url.searchParams.set("branch", branch);
        const res = await fetch(url.toString());
        if (!res.ok) throw new Error("Falha ao carregar resumo financeiro");
        const payload = (await res.json()) as FinancialSummaryPayload;
        if (!cancelled) setData(payload);
      } catch {
        if (!cancelled) setData(null);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();

    return () => {
      cancelled = true;
    };
  }, [branch, can, isLoaded, mounted, period]);

  function applyRefresh() {
    if (!mounted) return;
    setLoading(true);
    const url = new URL("/api/dashboard/financial-summary", window.location.origin);
    url.searchParams.set("period", period);
    url.searchParams.set("branch", branch);
    fetch(url.toString())
      .then((r) => {
        if (!r.ok) throw new Error("Falha ao atualizar");
        return r.json();
      })
      .then((payload) => {
        setData(payload as FinancialSummaryPayload);
        toast.success("Resumo financeiro atualizado");
      })
      .catch(() => toast.error("Falha ao atualizar"))
      .finally(() => setLoading(false));
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado conforme os filtros selecionados."
    });
  }

  return (
    <RouteGuard
      permission="finance.dashboard.view"
      fallbackTitle="Acesso Restrito ao Resumo Financeiro"
      fallbackMessage="Você não possui permissão para visualizar o Resumo Financeiro. Caso precise desse acesso, solicite ao administrador responsável."
    >
      <div className="space-y-10">
      <section className="relative rounded-2xl card-premium px-6 py-6 overflow-hidden">
        <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent opacity-80" />

        <div className="flex flex-wrap items-start justify-between gap-4">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-foreground">Resumo financeiro</h1>
            <p className="mt-0.5 text-[13px] text-muted-foreground/90">
              Fluxo, vencimentos e leitura rápida da saúde financeira por período.
            </p>
          </div>

          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={applyExport}
              className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
            >
              <Download className="h-4 w-4" />
              Exportar
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={applyRefresh}
              className="h-9 gap-2 rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] px-4 font-medium hover:bg-neutral-200 dark:hover:bg-white/[0.08] transition-all duration-200"
            >
              <RefreshCcw className="h-4 w-4" />
              Atualizar
            </Button>
          </div>
        </div>

        <div className="mt-6 flex flex-wrap items-center gap-2">
          <Select value={period} onValueChange={(v) => setPeriod(v as FinancialPeriod)}>
            <SelectTrigger className="h-9 w-[140px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Período" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="today">Hoje</SelectItem>
              <SelectItem value="week">Semana</SelectItem>
              <SelectItem value="month">Mês</SelectItem>
              <SelectItem value="quarter">Trimestre</SelectItem>
            </SelectContent>
          </Select>

          <Select value={branch} onValueChange={(v) => setBranch(v as any)}>
            <SelectTrigger className="h-9 w-[150px] rounded-full border-border dark:border-white/[0.08] bg-neutral-100 dark:bg-white/[0.04] text-[13px] font-medium transition-all duration-200">
              <SelectValue placeholder="Filial" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todas filiais</SelectItem>
              <SelectItem value="Matriz">Matriz</SelectItem>
              <SelectItem value="Centro">Centro</SelectItem>
              <SelectItem value="Sul">Sul</SelectItem>
            </SelectContent>
          </Select>

          <div className="ml-auto hidden md:flex items-center gap-2 text-[12px] text-muted-foreground">
            <Filter className="h-4 w-4" />
            <span>Leitura rápida + ação: foque em atrasos e vencimentos de hoje.</span>
          </div>
        </div>
      </section>

      {loading || !mounted || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-24 rounded-2xl" />
          ))}
        </div>
      ) : (
        <>
          <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            <Kpi
              title="Saldo em caixa"
              value={data.kpis.cashOnHand}
              tone="default"
              format="currency"
            />
            <Kpi
              title="Saldo previsto"
              value={data.kpis.projectedBalance}
              tone={data.kpis.projectedBalance >= 0 ? "success" : "danger"}
              format="currency"
            />
            <Kpi title="Entradas" value={data.kpis.income} tone="success" format="currency" />
            <Kpi title="Saídas" value={data.kpis.expense} tone="danger" format="currency" />
          </section>

          <section className="grid gap-5 lg:grid-cols-3">
            <ChartCard title="Fluxo (acumulado)" subtitle="Evolução no período" index={0}>
              <div className="h-56">
                <ResponsiveContainer width="100%" height="100%">
                  <AreaChart data={data.cashFlow}>
                    <defs>
                      <linearGradient id="cashFlowGradient" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="5%" stopColor={chartColors[0]} stopOpacity={isDark ? 0.4 : 0.35} />
                        <stop offset="95%" stopColor={chartColors[0]} stopOpacity={0} />
                      </linearGradient>
                    </defs>
                    <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
                    <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <Tooltip
                      formatter={(v) => (typeof v === "number" ? v.toLocaleString("pt-BR") : v)}
                      contentStyle={{
                        borderRadius: "12px",
                        border: isDark ? "1px solid rgb(255 255 255 / 0.08)" : "1px solid rgb(0 0 0 / 0.06)",
                        boxShadow: isDark ? "0 12px 30px -10px rgba(0,0,0,0.5)" : "0 10px 30px -10px rgba(0,0,0,0.1)",
                        padding: "12px 16px",
                        fontSize: "13px",
                        backgroundColor: isDark ? "hsl(216, 20%, 12%)" : "white",
                        color: isDark ? "hsl(216, 33%, 97%)" : "inherit"
                      }}
                    />
                    <Area type="monotone" dataKey="value" stroke={chartColors[0]} fill="url(#cashFlowGradient)" strokeWidth={2.5} />
                  </AreaChart>
                </ResponsiveContainer>
              </div>
            </ChartCard>

            <ChartCard title="Entradas vs saídas" subtitle="Comparativo" index={1}>
              <div className="h-56">
                <ResponsiveContainer width="100%" height="100%">
                  <LineChart data={data.incomeVsExpense}>
                    <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
                    <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <Tooltip
                      formatter={(v) => (typeof v === "number" ? v.toLocaleString("pt-BR") : v)}
                      contentStyle={{
                        borderRadius: "12px",
                        border: isDark ? "1px solid rgb(255 255 255 / 0.08)" : "1px solid rgb(0 0 0 / 0.06)",
                        boxShadow: isDark ? "0 12px 30px -10px rgba(0,0,0,0.5)" : "0 10px 30px -10px rgba(0,0,0,0.1)",
                        padding: "12px 16px",
                        fontSize: "13px",
                        backgroundColor: isDark ? "hsl(216, 20%, 12%)" : "white",
                        color: isDark ? "hsl(216, 33%, 97%)" : "inherit"
                      }}
                    />
                    <Legend />
                    <Line type="monotone" dataKey="value" name="Entradas" stroke={chartColors[0]} strokeWidth={2.2} />
                    <Line type="monotone" dataKey="value2" name="Saídas" stroke={isDark ? "#94a3b8" : "#94a3b8"} strokeWidth={1.6} strokeDasharray="4 4" />
                  </LineChart>
                </ResponsiveContainer>
              </div>
            </ChartCard>

            <ChartCard title="Vencidos" subtitle="Dívidas e recebíveis atrasados" index={2}>
              <div className="h-56">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart
                    data={[
                      { label: "A receber", value: Math.round(data.kpis.overdueReceivables) },
                      { label: "A pagar", value: Math.round(data.kpis.overduePayables) }
                    ]}
                  >
                    <CartesianGrid strokeDasharray="3 3" strokeOpacity={0.12} vertical={false} />
                    <XAxis dataKey="label" tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <YAxis tick={{ fontSize: 12 }} axisLine={false} tickLine={false} />
                    <Tooltip
                      formatter={(v) => (typeof v === "number" ? v.toLocaleString("pt-BR") : v)}
                      contentStyle={{
                        borderRadius: "12px",
                        border: isDark ? "1px solid rgb(255 255 255 / 0.08)" : "1px solid rgb(0 0 0 / 0.06)",
                        boxShadow: isDark ? "0 12px 30px -10px rgba(0,0,0,0.5)" : "0 10px 30px -10px rgba(0,0,0,0.1)",
                        padding: "12px 16px",
                        fontSize: "13px",
                        backgroundColor: isDark ? "hsl(216, 20%, 12%)" : "white",
                        color: isDark ? "hsl(216, 33%, 97%)" : "inherit"
                      }}
                    />
                    <Bar dataKey="value" radius={[8, 8, 0, 0]} fill={chartColors[0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </ChartCard>
          </section>

          <section className="grid gap-5 lg:grid-cols-2">
            <FinancialAccountsTable
              title="Contas a receber"
              subtitle="Priorize atrasados e vencimentos de hoje"
              rows={data.receivables}
              tone="receber"
            />
            <FinancialAccountsTable
              title="Contas a pagar"
              subtitle="Acompanhe vencidos e compromissos próximos"
              rows={data.payables}
              tone="pagar"
            />
          </section>
        </>
      )}
      </div>
    </RouteGuard>
  );
}

function Kpi({
  title,
  value,
  tone = "default",
  format: fmt
}: {
  title: string;
  value: number;
  tone?: "default" | "success" | "warning" | "danger";
  format: "currency" | "number";
}) {
  const toneClass =
    tone === "danger"
      ? "text-destructive"
      : tone === "warning"
        ? "text-[hsl(var(--warning))]"
        : tone === "success"
          ? "text-[hsl(var(--success))]"
          : "text-foreground";

  const formatted =
    fmt === "currency"
      ? value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
      : value.toLocaleString("pt-BR");

  return (
    <div className="card-premium rounded-[18px]">
      <div className="p-[18px]">
        <p className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">{title}</p>
        <div className={"mt-4 text-[2.05rem] font-bold tracking-tight tabular-nums leading-none " + toneClass}>{formatted}</div>
      </div>
    </div>
  );
}
