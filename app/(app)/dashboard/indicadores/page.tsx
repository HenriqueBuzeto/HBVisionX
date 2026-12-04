"use client";

import { useEffect, useMemo, useState } from "react";
import { useTheme } from "@/components/providers/ThemeProvider";
import { useSecurity } from "@/components/providers/SecurityProvider";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from "recharts";
import { Skeleton } from "@/components/ui/skeleton";
import { DashboardTopbar } from "@/features/dashboard/components/DashboardTopbar";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import { ChartCard } from "@/features/dashboard/components/ChartCard";
import { OverdueAccountsTable } from "@/features/dashboard/components/OverdueAccountsTable";
import { ServiceOrdersIndicatorsTable } from "@/features/dashboard/components/ServiceOrdersIndicatorsTable";
import { CriticalStockTable } from "@/features/dashboard/components/CriticalStockTable";
import type { IndicatorsPayload, IndicatorsRole } from "@/features/dashboard/indicators-types";
import {
  dashboardFiltersDefaults,
  dashboardFiltersSchema,
  type DashboardFiltersValues
} from "@/features/dashboard/filters-schema";

const CHART_COLORS_LIGHT = ["#ea580c", "#c2410c", "#f97316", "#fb923c", "#fdba74"];
const CHART_COLORS_DARK = ["#f97316", "#fb923c", "#fdba74", "#fed7aa", "#ffedd5"];

export default function DashboardIndicadoresPage() {
  const { theme } = useTheme();
  const { can, isLoading: securityLoading } = useSecurity();
  const [loading, setLoading] = useState(false);
  const [mounted, setMounted] = useState(false);
  const [data, setData] = useState<IndicatorsPayload | null>(null);
  const isDark = theme === "dark";
  const chartColors = isDark ? CHART_COLORS_DARK : CHART_COLORS_LIGHT;

  useEffect(() => {
    setMounted(true);
  }, []);

  const form = useForm<DashboardFiltersValues>({
    resolver: zodResolver(dashboardFiltersSchema),
    defaultValues: dashboardFiltersDefaults
  });
  const filters = form.watch();

  // Permissões efetivas granulares do usuário
  const canViewFinancial = can("finance.dashboard.view") || can("finance.receivables.view") || can("finance.payables.view");
  const canViewOS = can("os.view");
  const canViewCriticalStock = can("dashboard.kpi.critical_stock.view") || can("stock.view");
  const canViewTeam = can("reports.sales.view") || can("sales.view.all") || can("sales.manage");

  // Perfil de experiência visual decorativa
  const computedExperienceRole: IndicatorsRole = (!canViewTeam && can("sales.view")) ? "vendedor" : "gerente";

  useEffect(() => {
    if (!mounted || securityLoading) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const url = new URL("/api/dashboard/indicators", window.location.origin);
        if (filters.branch && filters.branch !== "all") {
          url.searchParams.set("branchId", filters.branch);
        }
        const res = await fetch(url.toString());
        if (!res.ok) throw new Error("Falha ao carregar indicadores");
        const payload = (await res.json()) as IndicatorsPayload;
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
  }, [mounted, securityLoading, filters.branch, filters.period]);

  function applyRefresh() {
    if (!mounted) return;
    setLoading(true);
    const url = new URL("/api/dashboard/indicators", window.location.origin);
    if (filters.branch && filters.branch !== "all") {
      url.searchParams.set("branchId", filters.branch);
    }
    fetch(url.toString())
      .then((r) => {
        if (!r.ok) throw new Error("Falha ao atualizar");
        return r.json();
      })
      .then((payload) => {
        setData(payload as IndicatorsPayload);
        toast.success("Indicadores atualizados com sucesso");
      })
      .catch(() => toast.error("Falha ao atualizar"))
      .finally(() => setLoading(false));
  }

  function applyExport() {
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado conforme os filtros selecionados."
    });
  }

  function onFilterChange(key: keyof DashboardFiltersValues, value: string | null) {
    if (!value) return;
    form.setValue(key, value as any, { shouldValidate: true });
  }

  // Seções visuais com base nas capacidades efetivas
  const hasOverdueTrend = canViewFinancial && (data?.overdueTrend?.length ?? 0) > 0;
  const hasServiceOrdersByStage = canViewOS && (data?.serviceOrdersByStage?.length ?? 0) > 0;
  const hasOverdueAccounts = canViewFinancial && (data?.overdueAccounts?.length ?? 0) > 0;
  const hasServiceOrders = canViewOS && (data?.serviceOrders?.length ?? 0) > 0;
  const hasCriticalStock = canViewCriticalStock && (data?.criticalStock?.length ?? 0) > 0;

  return (
    <div className="space-y-10">
      <DashboardTopbar
        role={computedExperienceRole}
        title={data?.title ?? (computedExperienceRole === "vendedor" ? "Indicadores Pessoais de Vendas" : "Indicadores Operacionais e Estratégicos")}
        subtitle={data?.subtitle ?? (computedExperienceRole === "vendedor" ? "Desempenho comercial individual e acompanhamento de OS" : "Visão de performance operacional, logística e financeira")}
        filters={filters}
        onFilterChange={onFilterChange}
        onRefresh={applyRefresh}
        onExport={applyExport}
      />

      {loading || !mounted || securityLoading || !data ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {Array.from({ length: 4 }).map((_, i) => (
            <Skeleton key={i} className="h-24 rounded-2xl" />
          ))}
        </div>
      ) : (
        <>
          {/* Seção de KPIs autorizados */}
          {data.kpis && data.kpis.length > 0 && (
            <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
              {data.kpis.slice(0, 4).map((item, i) => (
                <KpiCard key={item.id} item={item} compact index={i} />
              ))}
            </section>
          )}

          {/* Gráficos Estratégicos Adaptativos */}
          {(hasOverdueTrend || hasServiceOrdersByStage || (data.kpis && data.kpis.length > 4)) && (
            <section className="grid gap-5 lg:grid-cols-3">
              {hasOverdueTrend && (
                <ChartCard title="Financeiro" subtitle="Tendência de pendências" index={0}>
                  <div className="h-56">
                    <ResponsiveContainer width="100%" height="100%">
                      <AreaChart data={data.overdueTrend}>
                        <defs>
                          <linearGradient id="indicadoresGradient" x1="0" y1="0" x2="0" y2="1">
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
                        <Area type="monotone" dataKey="value" stroke={chartColors[0]} fill="url(#indicadoresGradient)" strokeWidth={2.5} />
                      </AreaChart>
                    </ResponsiveContainer>
                  </div>
                </ChartCard>
              )}

              {hasServiceOrdersByStage && (
                <ChartCard title="OS por etapa" subtitle="Distribuição do fluxo operacional" index={1}>
                  <div className="h-56">
                    <ResponsiveContainer width="100%" height="100%">
                      <BarChart data={data.serviceOrdersByStage}>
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
              )}

              {data.kpis && data.kpis.length > 4 && (
                <section className="grid gap-5">
                  <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-1">
                    {data.kpis.slice(4).map((item, i) => (
                      <KpiCard key={item.id} item={item} compact index={i} />
                    ))}
                  </div>
                </section>
              )}
            </section>
          )}

          {/* Tabelas Operacionais e Financeiras Conforme Autorização */}
          {(hasOverdueAccounts || hasServiceOrders || hasCriticalStock) && (
            <section className="grid gap-5 lg:grid-cols-3">
              {hasOverdueAccounts && <OverdueAccountsTable rows={data.overdueAccounts} />}
              {hasServiceOrders && <ServiceOrdersIndicatorsTable rows={data.serviceOrders} />}
              {hasCriticalStock && <CriticalStockTable rows={data.criticalStock} />}
            </section>
          )}
        </>
      )}
    </div>
  );
}
