"use client";

import { useMemo, useState, useEffect } from "react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { TrendingUp, DollarSign, Users, Target, ArrowUpRight, ArrowDownRight, Calendar, Filter, RefreshCw, AlertCircle } from "lucide-react";

type TimeRange = "7d" | "30d" | "90d";

type RevenueMetrics = {
  totalRevenue: number;
  campaignRevenue: number;
  automationRevenue: number;
  manualRevenue: number;
  conversionRate: number;
  recoveredCustomers: number;
  averageRecoveredTicket: number;
};

type ChannelMetrics = {
  channel: string;
  revenue: number;
  conversions: number;
  conversionRate: number;
};

type TopCampaign = {
  id: string;
  name: string;
  revenue: number;
  conversions: number;
  conversionRate: number;
};

export default function CrmDashboardPage() {
  const [timeRange, setTimeRange] = useState<TimeRange>("30d");
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [metrics, setMetrics] = useState<RevenueMetrics>({
    totalRevenue: 0,
    campaignRevenue: 0,
    automationRevenue: 0,
    manualRevenue: 0,
    conversionRate: 0,
    recoveredCustomers: 0,
    averageRecoveredTicket: 0
  });

  // Fetch ROI metrics
  useEffect(() => {
    async function fetchRoiMetrics() {
      setIsLoading(true);
      setError(null);
      try {
        const response = await fetch(`/api/crm/roi?startDate=${getStartDate(timeRange)}`);
        if (!response.ok) {
          throw new Error("Erro ao carregar métricas de ROI");
        }
        const data = await response.json();
        setMetrics({
          totalRevenue: data.totalRevenue || 0,
          campaignRevenue: data.campaignRevenue || 0,
          automationRevenue: data.automationRevenue || 0,
          manualRevenue: data.manualRevenue || 0,
          conversionRate: data.conversionRate || 0,
          recoveredCustomers: data.recoveredCustomers || 0,
          averageRecoveredTicket: data.averageRecoveredTicket || 0
        });
      } catch (error) {
        setError(error instanceof Error ? error.message : "Erro desconhecido");
        console.error("Erro ao carregar métricas de ROI:", error);
      } finally {
        setIsLoading(false);
      }
    }

    fetchRoiMetrics();
  }, [timeRange]);

  function getStartDate(range: TimeRange): string {
    const now = new Date();
    if (range === "7d") {
      now.setDate(now.getDate() - 7);
    } else if (range === "30d") {
      now.setDate(now.getDate() - 30);
    } else {
      now.setDate(now.getDate() - 90);
    }
    return now.toISOString().split('T')[0];
  }

  const channelMetrics = useMemo<ChannelMetrics[]>(
    () => [
      {
        channel: "WhatsApp",
        revenue: 28500,
        conversions: 18,
        conversionRate: 15.2
      },
      {
        channel: "Email",
        revenue: 9800,
        conversions: 8,
        conversionRate: 9.8
      },
      {
        channel: "SMS",
        revenue: 5200,
        conversions: 5,
        conversionRate: 11.5
      },
      {
        channel: "Manual",
        revenue: 2300,
        conversions: 3,
        conversionRate: 8.3
      }
    ],
    []
  );

  const topCampaigns = useMemo<TopCampaign[]>(
    () => [
      {
        id: "camp_001",
        name: "Reativação (90 dias sem compra)",
        revenue: 12500,
        conversions: 12,
        conversionRate: 9.4
      },
      {
        id: "camp_002",
        name: "Pós-venda (15 dias)",
        revenue: 8900,
        conversions: 8,
        conversionRate: 9.3
      },
      {
        id: "camp_003",
        name: "Aniversariantes do mês",
        revenue: 4200,
        conversions: 4,
        conversionRate: 9.5
      },
      {
        id: "camp_004",
        name: "Troca de lente (12m)",
        revenue: 3800,
        conversions: 3,
        conversionRate: 7.9
      },
      {
        id: "camp_005",
        name: "Revisão de grau (6m)",
        revenue: 3100,
        conversions: 3,
        conversionRate: 9.7
      }
    ],
    []
  );

  const kpis = useMemo<KpiItem[]>(() => {
    const revenueChange = timeRange === "7d" ? "+12.5%" : timeRange === "30d" ? "+28.4%" : "+45.2%";
    const conversionChange = timeRange === "7d" ? "+2.1%" : timeRange === "30d" ? "+5.3%" : "+8.7%";
    const recoveredChange = timeRange === "7d" ? "+3" : timeRange === "30d" ? "+8" : "+15";

    return [
      {
        id: "crm-rev-total",
        label: "Receita gerada",
        value: `R$ ${(metrics.totalRevenue / 1000).toFixed(1)}k`,
        delta: revenueChange,
        trend: "up",
        tone: "success",
        comparisonLabel: "Meta",
        comparisonValue: `R$ ${(metrics.totalRevenue / 1000 * 1.2).toFixed(1)}k`,
        sparkline: [28, 32, 35, 38, 42, 45, 48]
      },
      {
        id: "crm-rev-campaign",
        label: "Campanhas",
        value: `R$ ${(metrics.campaignRevenue / 1000).toFixed(1)}k`,
        delta: "+18.2%",
        trend: "up",
        tone: "success",
        comparisonLabel: "ROI",
        comparisonValue: "4.2x",
        sparkline: [12, 14, 15, 16, 17, 18, 18]
      },
      {
        id: "crm-rev-automation",
        label: "Automações",
        value: `R$ ${(metrics.automationRevenue / 1000).toFixed(1)}k`,
        delta: "+22.1%",
        trend: "up",
        tone: "success",
        comparisonLabel: "ROI",
        comparisonValue: "5.8x",
        sparkline: [10, 12, 13, 14, 15, 15, 15]
      },
      {
        id: "crm-rev-manual",
        label: "Manual",
        value: `R$ ${(metrics.manualRevenue / 1000).toFixed(1)}k`,
        delta: "+8.5%",
        trend: "up",
        tone: "success",
        comparisonLabel: "ROI",
        comparisonValue: "2.1x",
        sparkline: [8, 9, 10, 11, 12, 12, 12]
      },
      {
        id: "crm-rev-conversion",
        label: "Taxa de conversão",
        value: `${metrics.conversionRate.toFixed(1)}%`,
        delta: conversionChange,
        trend: "up",
        tone: "success",
        comparisonLabel: "Média setor",
        comparisonValue: "8.5%",
        sparkline: [9.5, 10.2, 10.8, 11.3, 11.8, 12.1, 12.4]
      },
      {
        id: "crm-rev-recovered",
        label: "Clientes recuperados",
        value: String(metrics.recoveredCustomers),
        delta: `+${recoveredChange}`,
        trend: "up",
        tone: "success",
        comparisonLabel: "Ticket médio",
        comparisonValue: `R$ ${metrics.averageRecoveredTicket.toFixed(0)}`,
        sparkline: [20, 24, 28, 30, 32, 33, 34]
      }
    ];
  }, [metrics, timeRange]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="CRM · Dashboard de Receita"
          subtitle="Métricas de ROI, conversão e performance do motor de receita."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "CRM", href: "/crm/carteira-clientes" },
            { label: "Dashboard" }
          ]}
          actions={
            <div className="flex items-center gap-2">
              <Button variant="outline" size="sm">
                <Filter className="h-4 w-4 mr-2" />
                Filtros
              </Button>
              <Button size="sm">
                <Calendar className="h-4 w-4 mr-2" />
                Exportar
              </Button>
            </div>
          }
        />
      }
    >
      <div className="space-y-4">
        {/* Time range selector */}
        <section className="flex items-center justify-between">
          <div className="flex items-center gap-2">
            <span className="text-sm text-muted-foreground">Período:</span>
            <div className="flex items-center gap-1 rounded-lg border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-1">
              {(["7d", "30d", "90d"] as TimeRange[]).map((range) => (
                <button
                  key={range}
                  type="button"
                  onClick={() => setTimeRange(range)}
                  disabled={isLoading}
                  className={cn(
                    "rounded-md px-3 py-1.5 text-xs font-medium transition-colors",
                    timeRange === range
                      ? "bg-primary text-primary-foreground"
                      : "text-muted-foreground hover:text-foreground",
                    isLoading && "opacity-50 cursor-not-allowed"
                  )}
                >
                  {range === "7d" ? "7 dias" : range === "30d" ? "30 dias" : "90 dias"}
                </button>
              ))}
            </div>
          </div>
          <div className="flex items-center gap-2">
            {isLoading && <RefreshCw className="h-4 w-4 text-muted-foreground animate-spin" />}
            <div className="text-sm text-muted-foreground">
              Atualizado: {new Date().toLocaleString("pt-BR")}
            </div>
          </div>
        </section>

        {/* Error state */}
        {error && (
          <section className="rounded-xl border border-red-200 dark:border-red-900/30 bg-red-50 dark:bg-red-900/10 p-4">
            <div className="flex items-center gap-2">
              <AlertCircle className="h-4 w-4 text-red-600 dark:text-red-400" />
              <p className="text-sm text-red-700 dark:text-red-300">{error}</p>
              <Button size="sm" variant="outline" className="ml-auto" onClick={() => window.location.reload()}>
                Tentar novamente
              </Button>
            </div>
          </section>
        )}

        {/* KPIs */}
        <section className="relative overflow-hidden rounded-[22px] border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-b from-white to-slate-50 dark:from-white/[0.04] dark:to-white/[0.02] shadow-[0_10px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)]">
          <div className="absolute inset-0 bg-[radial-gradient(circle_at_top,rgba(34,197,94,0.10),transparent_55%)]" />
          <div className="relative p-4 md:p-5">
            {isLoading ? (
              <div className="flex items-center justify-center py-8">
                <RefreshCw className="h-8 w-8 text-muted-foreground animate-spin" />
              </div>
            ) : (
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-6">
                {kpis.map((item, index) => (
                  <KpiCard key={item.id} item={item} index={index} compact />
                ))}
              </div>
            )}
          </div>
        </section>

        {/* Revenue breakdown */}
        {isLoading ? (
          <div className="grid gap-4 lg:grid-cols-2">
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-64">
              <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
            </div>
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-64">
              <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
            </div>
          </div>
        ) : (
          <div className="grid gap-4 lg:grid-cols-2">
            {/* Revenue by source */}
            <section className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5">
              <div className="flex items-center justify-between mb-4">
                <h3 className="text-sm font-semibold text-foreground">Receita por Origem</h3>
                <Badge variant="outline" className="text-xs">
                  {timeRange === "7d" ? "7 dias" : timeRange === "30d" ? "30 dias" : "90 dias"}
                </Badge>
              </div>
              <div className="space-y-3">
                {[
                  { label: "Campanhas", value: metrics.campaignRevenue, color: "bg-blue-500" },
                  { label: "Automações", value: metrics.automationRevenue, color: "bg-emerald-500" },
                  { label: "Manual (inbox)", value: metrics.manualRevenue, color: "bg-purple-500" }
                ].map((item) => {
                  const percentage = metrics.totalRevenue > 0 ? (item.value / metrics.totalRevenue) * 100 : 0;
                  return (
                    <div key={item.label}>
                      <div className="flex items-center justify-between text-sm mb-1">
                        <span className="text-muted-foreground">{item.label}</span>
                        <span className="font-semibold text-foreground">
                          R$ {(item.value / 1000).toFixed(1)}k
                        </span>
                      </div>
                      <div className="h-2 rounded-full bg-black/[0.05] dark:bg-white/[0.06] overflow-hidden">
                        <div
                          className={cn("h-full rounded-full transition-all duration-500", item.color)}
                          style={{ width: `${percentage}%` }}
                        />
                      </div>
                      <div className="text-xs text-muted-foreground mt-1">{percentage.toFixed(1)}%</div>
                    </div>
                  );
                })}
              </div>
            </section>

            {/* Conversion by channel */}
            <section className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5">
              <div className="flex items-center justify-between mb-4">
                <h3 className="text-sm font-semibold text-foreground">Conversão por Canal</h3>
                <Badge variant="outline" className="text-xs">
                  {timeRange === "7d" ? "7 dias" : timeRange === "30d" ? "30 dias" : "90 dias"}
                </Badge>
              </div>
              <div className="space-y-3">
                {channelMetrics.map((item) => (
                  <div key={item.channel} className="flex items-center justify-between">
                    <div className="flex items-center gap-2">
                      <div className="h-2 w-2 rounded-full bg-primary" />
                      <span className="text-sm text-muted-foreground">{item.channel}</span>
                    </div>
                    <div className="text-right">
                      <div className="text-sm font-semibold text-foreground">
                        R$ {(item.revenue / 1000).toFixed(1)}k
                      </div>
                      <div className="text-xs text-muted-foreground">
                        {item.conversions} conversões ({item.conversionRate.toFixed(1)}%)
                      </div>
                    </div>
                  </div>
                ))}
              </div>
            </section>
          </div>
        )}

        {/* Top campaigns */}
        {isLoading ? (
          <section className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-64">
            <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
          </section>
        ) : (
          <section className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5">
            <div className="flex items-center justify-between mb-4">
              <div className="flex items-center gap-2">
                <Target className="h-4 w-4 text-primary" />
                <h3 className="text-sm font-semibold text-foreground">Campanhas Top Performers</h3>
              </div>
              <Button variant="outline" size="sm">
                Ver todas
              </Button>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full">
                <thead>
                  <tr className="text-xs text-muted-foreground border-b border-black/[0.05] dark:border-white/[0.06]">
                    <th className="text-left pb-3 font-medium">Campanha</th>
                    <th className="text-right pb-3 font-medium">Receita</th>
                    <th className="text-right pb-3 font-medium">Conversões</th>
                    <th className="text-right pb-3 font-medium">Taxa</th>
                    <th className="text-right pb-3 font-medium">ROI</th>
                  </tr>
                </thead>
                <tbody>
                  {topCampaigns.map((campaign, index) => (
                    <tr
                      key={campaign.id}
                      className="text-sm border-b border-black/[0.02] dark:border-white/[0.04] last:border-0"
                    >
                      <td className="py-3">
                        <div className="flex items-center gap-2">
                          <span className="text-xs text-muted-foreground">#{index + 1}</span>
                          <span className="font-medium text-foreground">{campaign.name}</span>
                        </div>
                      </td>
                      <td className="text-right py-3">
                        <div className="flex items-center justify-end gap-1">
                          <DollarSign className="h-3 w-3 text-muted-foreground" />
                          <span className="font-semibold text-foreground">
                            {(campaign.revenue / 1000).toFixed(1)}k
                          </span>
                        </div>
                      </td>
                      <td className="text-right py-3">
                        <div className="flex items-center justify-end gap-1">
                          <Users className="h-3 w-3 text-muted-foreground" />
                          <span className="font-medium text-foreground">{campaign.conversions}</span>
                        </div>
                      </td>
                      <td className="text-right py-3">
                        <Badge
                          className={cn(
                            campaign.conversionRate > 9
                              ? "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300"
                              : "bg-amber-500/15 text-amber-700 dark:text-amber-300"
                          )}
                        >
                          {campaign.conversionRate.toFixed(1)}%
                        </Badge>
                      </td>
                      <td className="text-right py-3">
                        <div className="flex items-center justify-end gap-1 text-emerald-600 dark:text-emerald-400">
                          <ArrowUpRight className="h-3 w-3" />
                          <span className="font-semibold">{(campaign.revenue / 3000).toFixed(1)}x</span>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )}

        {/* Key insights */}
        {isLoading ? (
          <section className="grid gap-4 lg:grid-cols-3">
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-32">
              <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
            </div>
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-32">
              <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
            </div>
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-white/60 dark:bg-white/[0.03] p-5 flex items-center justify-center h-32">
              <RefreshCw className="h-6 w-6 text-muted-foreground animate-spin" />
            </div>
          </section>
        ) : (
          <section className="grid gap-4 lg:grid-cols-3">
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-br from-emerald-500/10 to-emerald-500/5 dark:from-emerald-500/20 dark:to-emerald-500/10 p-5">
              <div className="flex items-center gap-2 mb-2">
                <TrendingUp className="h-4 w-4 text-emerald-600 dark:text-emerald-400" />
                <h3 className="text-sm font-semibold text-foreground">Crescimento</h3>
              </div>
              <p className="text-sm text-muted-foreground">
                Receita do CRM aumentou <span className="font-semibold text-emerald-600 dark:text-emerald-400">+28.4%</span> nos últimos 30 dias
              </p>
            </div>
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-br from-blue-500/10 to-blue-500/5 dark:from-blue-500/20 dark:to-blue-500/10 p-5">
              <div className="flex items-center gap-2 mb-2">
                <Target className="h-4 w-4 text-blue-600 dark:text-blue-400" />
                <h3 className="text-sm font-semibold text-foreground">Melhor canal</h3>
              </div>
              <p className="text-sm text-muted-foreground">
                WhatsApp lidera com <span className="font-semibold text-blue-600 dark:text-blue-400">62%</span> da receita total
              </p>
            </div>
            <div className="rounded-xl border border-black/[0.05] dark:border-white/[0.06] bg-gradient-to-br from-purple-500/10 to-purple-500/5 dark:from-purple-500/20 dark:to-purple-500/10 p-5">
              <div className="flex items-center gap-2 mb-2">
                <Users className="h-4 w-4 text-purple-600 dark:text-purple-400" />
                <h3 className="text-sm font-semibold text-foreground">Recuperação</h3>
              </div>
              <p className="text-sm text-muted-foreground">
                <span className="font-semibold text-purple-600 dark:text-purple-400">{metrics.recoveredCustomers} clientes</span> recuperados com ticket médio de R$ {metrics.averageRecoveredTicket.toFixed(0)}
              </p>
            </div>
          </section>
        )}
      </div>
    </RegistryPageLayout>
  );
}
