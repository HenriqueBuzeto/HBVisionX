"use client";

import React, { useMemo } from "react";
import { cn } from "@/lib/utils";
import { FinancialKpi } from "./types";
import {
  DollarSign,
  TrendingUp,
  TrendingDown,
  ArrowUpRight,
  ArrowDownRight,
  Percent,
  Users,
  AlertTriangle,
  HelpCircle,
  PiggyBank,
  Receipt,
  CreditCard
} from "lucide-react";
import { ResponsiveContainer, AreaChart, Area } from "recharts";
import {
  Tooltip as UiTooltip,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger
} from "@/components/ui/tooltip";

interface FinancialKpiGridProps {
  kpis: FinancialKpi[];
  className?: string;
  loading?: boolean;
}

const iconMap: Record<string, React.ComponentType<any>> = {
  dollar: DollarSign,
  trend: TrendingUp,
  trendDown: TrendingDown,
  up: ArrowUpRight,
  down: ArrowDownRight,
  percent: Percent,
  users: Users,
  warning: AlertTriangle,
  piggy: PiggyBank,
  receipt: Receipt,
  card: CreditCard
};

export const FinancialKpiGrid = React.memo(function FinancialKpiGrid({ kpis, className, loading }: FinancialKpiGridProps) {
  const formatValue = (val: number, format: FinancialKpi["format"]) => {
    switch (format) {
      case "currency":
        return val.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
      case "percent":
        return `${val.toFixed(1)}%`;
      case "number":
      default:
        return val.toLocaleString("pt-BR");
    }
  };

  return (
    <TooltipProvider delayDuration={150}>
      <div className={cn("grid gap-4 grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 xl:grid-cols-5", loading && "opacity-60 animate-pulse pointer-events-none", className)} role="region" aria-label="Indicadores Financeiros Principais">
        {kpis.map((kpi) => {
          const Icon = iconMap[kpi.iconName] || HelpCircle;
          const isPositive = (kpi.changePercent ?? 0) >= 0;
          const hasSparkline = kpi.sparklineData && kpi.sparklineData.length > 0;
          const chartData = hasSparkline ? kpi.sparklineData!.map((v, idx) => ({ id: idx, value: v })) : [];

          return (
            <div
              key={kpi.id}
              className="group relative overflow-hidden rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 shadow-[0_8px_30px_rgb(0,0,0,0.01)] hover:shadow-[0_12px_36px_rgb(0,0,0,0.03)] dark:hover:shadow-[0_12px_36px_rgb(0,0,0,0.2)] hover:border-border/80 dark:hover:border-white/[0.08] transition-all duration-300 flex flex-col justify-between min-h-[148px] focus-within:ring-2 focus-within:ring-primary focus-within:outline-none"
            >
              {/* Top Row: Title, Icon, Tooltip */}
              <div>
                <div className="flex items-start justify-between gap-2">
                  <span className="text-[10px] md:text-[11px] font-bold uppercase tracking-wider text-muted-foreground/75 block truncate select-none">
                    {kpi.title}
                  </span>
                  
                  <div className="flex items-center gap-1.5 shrink-0">
                    {kpi.tooltip && (
                      <UiTooltip>
                        <TooltipTrigger asChild>
                          <button
                            aria-label={`Ajuda para ${kpi.title}`}
                            className="text-muted-foreground/40 hover:text-muted-foreground transition-colors p-0.5 rounded focus-visible:ring-2 focus-visible:ring-primary focus-visible:outline-none"
                          >
                            <HelpCircle className="h-3.5 w-3.5" />
                          </button>
                        </TooltipTrigger>
                        <TooltipContent side="top" className="max-w-[200px] text-[11px] rounded-lg p-2.5 bg-popover border border-border">
                          {kpi.tooltip}
                        </TooltipContent>
                      </UiTooltip>
                    )}
                    
                    <div className="rounded-xl bg-muted/40 dark:bg-white/[0.02] group-hover:bg-primary/10 group-hover:text-primary p-2 text-muted-foreground/80 dark:text-slate-400 transition-colors">
                      <Icon className="h-4.5 w-4.5" aria-hidden="true" />
                    </div>
                  </div>
                </div>

                {/* Value & Badges */}
                <div className="mt-2.5 flex items-baseline flex-wrap gap-2">
                  <span className="text-2xl font-bold tracking-tight text-foreground tabular-nums select-all">
                    {formatValue(kpi.value, kpi.format)}
                  </span>
                  
                  {kpi.changePercent !== undefined && (
                    <span
                      className={cn(
                        "inline-flex items-center gap-0.5 rounded-full px-1.5 py-0.5 text-[9px] font-bold tracking-wide uppercase",
                        isPositive
                          ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                          : "bg-rose-500/10 text-rose-600 dark:text-rose-400"
                      )}
                      aria-label={`Variação de ${isPositive ? "+" : ""}${kpi.changePercent}%`}
                    >
                      {isPositive ? "+" : ""}
                      {kpi.changePercent}%
                    </span>
                  )}
                </div>

                {kpi.changeLabel && (
                  <p className="text-[10px] text-muted-foreground/70 mt-1 leading-none select-none">{kpi.changeLabel}</p>
                )}
              </div>

              {/* Sparkline Chart */}
              {hasSparkline && (
                <div className="h-10 w-full mt-3 opacity-80 group-hover:opacity-100 transition-opacity">
                  <ResponsiveContainer width="100%" height="100%">
                    <AreaChart data={chartData} margin={{ top: 2, right: 2, left: 2, bottom: 2 }}>
                      <defs>
                        <linearGradient id={`kpi-grad-${kpi.id}`} x1="0" y1="0" x2="0" y2="1">
                          <stop
                            offset="0%"
                            stopColor={isPositive ? "#10b981" : "#f43f5e"}
                            stopOpacity={0.25}
                          />
                          <stop
                            offset="100%"
                            stopColor={isPositive ? "#10b981" : "#f43f5e"}
                            stopOpacity={0}
                          />
                        </linearGradient>
                      </defs>
                      <Area
                        type="monotone"
                        dataKey="value"
                        stroke={isPositive ? "#10b981" : "#f43f5e"}
                        strokeWidth={1.5}
                        fill={`url(#kpi-grad-${kpi.id})`}
                        isAnimationActive={false}
                        dot={false}
                      />
                    </AreaChart>
                  </ResponsiveContainer>
                </div>
              )}
            </div>
          );
        })}
      </div>
    </TooltipProvider>
  );
});
