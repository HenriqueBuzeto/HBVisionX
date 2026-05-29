"use client";

import {
  ArrowDownRight,
  ArrowUpRight,
  Minus,
  Star,
  DollarSign,
  TrendingUp,
  Users,
  Percent,
  CreditCard,
  FileText,
  AlertTriangle,
  Package,
  Gift,
  Cake,
  Boxes
} from "lucide-react";
import { motion } from "motion/react";
import { cn } from "@/lib/utils";
import type { KpiItem } from "../types";

function iconForKpi(id: string): React.ReactNode {
  const lower = id.toLowerCase();
  if (lower.includes("products") || lower.includes("produtos") || lower.includes("catalog")) {
    if (lower.includes("low") || lower.includes("baixo")) return <AlertTriangle className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
    if (lower.includes("service") || lower.includes("servico")) return <Boxes className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
    return <Package className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  }
  if (lower.includes("nps") || lower.includes("satisf")) return <Star className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("bday") || lower.includes("anivers")) return <Cake className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("loy") || lower.includes("fidel")) return <Gift className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("ref") || lower.includes("indic")) return <Users className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("sales") || lower.includes("vendas") || lower.includes("open-cash")) return <DollarSign className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("ticket") || lower.includes("meta") || lower.includes("goal")) return <TrendingUp className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("conv") || lower.includes("rate")) return <Percent className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("att") || lower.includes("cliente") || lower.includes("portfolio")) return <Users className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("os") || lower.includes("ordem")) return <FileText className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("stock") || lower.includes("estoque")) return <Package className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("conditional") || lower.includes("condicional") || lower.includes("budget") || lower.includes("orcamento")) return <CreditCard className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  if (lower.includes("overdue") || lower.includes("vencida")) return <AlertTriangle className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
  return <TrendingUp className="h-4 w-4 text-muted-foreground/70 opacity-80" />;
}

function sparklinePoints(series: number[], width: number, height: number) {
  if (!series.length) return "";
  const min = Math.min(...series);
  const max = Math.max(...series);
  const range = Math.max(1e-9, max - min);
  return series
    .map((v, i) => {
      const x = (i / Math.max(1, series.length - 1)) * width;
      const y = height - ((v - min) / range) * height;
      return `${x.toFixed(2)},${y.toFixed(2)}`;
    })
    .join(" ");
}

function isMostlyNumeric(value: string) {
  const v = value.trim();
  if (!v) return false;
  const digits = v.replace(/[^0-9]/g, "");
  return digits.length >= Math.max(2, Math.floor(v.length * 0.4));
}

function periodHint(label: string) {
  const upper = label.toUpperCase();
  if (upper.includes("30D") || upper.includes("30 D")) return "Últimos 30 dias";
  if (upper.includes("7D") || upper.includes("7 D")) return "Últimos 7 dias";
  if (upper.includes("HOJE")) return "Hoje";
  return "Atual";
}

export function KpiCard({ item, compact = false, index = 0 }: { item: KpiItem; compact?: boolean; index?: number }) {
  const trendIcon =
    item.trend === "up" ? <ArrowUpRight className="h-3.5 w-3.5" /> : item.trend === "down" ? <ArrowDownRight className="h-3.5 w-3.5" /> : <Minus className="h-3.5 w-3.5" />;

  const toneClass =
    item.tone === "danger"
      ? "text-destructive"
      : item.tone === "warning"
        ? "text-[hsl(var(--warning))]"
        : item.tone === "success" || item.trend === "up"
          ? "text-[hsl(var(--kpi-up))]"
          : item.trend === "down"
            ? "text-destructive"
            : "text-muted-foreground";

  const deltaPillClass =
    item.tone === "danger" || item.trend === "down"
      ? "bg-destructive/10 text-destructive"
      : item.tone === "warning"
        ? "bg-[hsl(var(--warning))]/12 text-[hsl(var(--warning))]"
        : item.tone === "success" || item.trend === "up"
          ? "bg-[hsl(var(--kpi-up))]/12 text-[hsl(var(--kpi-up))]"
          : "bg-muted text-muted-foreground";

  const iconToneClass =
    item.tone === "danger" || item.trend === "down"
      ? "[&_svg]:text-destructive"
      : item.tone === "warning"
        ? "[&_svg]:text-orange-600 dark:[&_svg]:text-orange-300"
        : item.tone === "success" || item.trend === "up"
          ? "[&_svg]:text-emerald-600 dark:[&_svg]:text-emerald-300"
          : "[&_svg]:text-muted-foreground/70";

  const spark = item.sparkline && item.sparkline.length >= 2 ? item.sparkline : null;
  const sparkW = compact ? 72 : 88;
  const sparkH = compact ? 24 : 26;
  const points = spark ? sparklinePoints(spark, sparkW, sparkH) : "";

  const valueIsNumeric = isMostlyNumeric(String(item.value));

  return (
    <motion.div
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, delay: index * 0.04, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="h-full"
    >
      <div
        className="group relative h-full overflow-hidden rounded-2xl bg-white/70 dark:bg-neutral-900/60 backdrop-blur-md border border-black/[0.06] dark:border-white/10 shadow-[0_10px_30px_rgba(0,0,0,0.08)] transition-[transform,box-shadow] duration-200 ease-out will-change-transform hover:-translate-y-[1px] hover:shadow-[0_14px_40px_rgba(0,0,0,0.10)] before:absolute before:inset-x-0 before:top-0 before:h-[2px] before:bg-gradient-to-r before:from-transparent before:via-orange-500/25 before:to-transparent"
      >
        <div className={cn("p-6", compact && "p-5")}>
          <div className="flex items-start justify-between gap-3">
            <p className="text-[11px] font-semibold uppercase tracking-[0.16em] text-muted-foreground/70">{item.label}</p>
            <div
              className={cn(
                "grid place-items-center rounded-2xl border border-white/10 bg-white/60 dark:bg-white/[0.06] p-2.5 shadow-[0_1px_2px_rgba(15,23,42,0.05)] transition-[transform,box-shadow] duration-200",
                iconToneClass,
                "group-hover:shadow-[0_10px_22px_rgba(249,115,22,0.10)]"
              )}
            >
              {iconForKpi(item.id)}
            </div>
          </div>
          <div
            className={cn(
              "mt-3 text-2xl font-bold tracking-tight text-foreground tabular-nums leading-none",
              compact ? "text-[1.95rem]" : "text-[2.2rem]",
              !valueIsNumeric && (compact ? "text-[1.55rem]" : "text-[1.75rem]"),
              !valueIsNumeric && "tracking-[-0.02em]"
            )}
          >
            {item.value}
          </div>

          <div className="mt-3 flex items-end justify-between gap-3">
            <div className="min-w-0 flex-1 pr-2" style={{ minHeight: compact ? 42 : 46 }}>
              {item.delta ? (
                <div
                  className={cn(
                    "inline-flex max-w-full items-start gap-1.5 rounded-2xl px-2.5 py-1 text-[12px] font-semibold leading-tight",
                    deltaPillClass
                  )}
                >
                  {trendIcon}
                  <span className="min-w-0 whitespace-normal break-normal">{item.delta}</span>
                </div>
              ) : (
                <div className={cn("inline-flex items-center gap-1.5 text-[12px] font-medium", toneClass)}>
                  <span className="whitespace-normal break-normal">{item.comparisonLabel ?? ""}</span>
                </div>
              )}

              {item.comparisonValue ? (
                <div className="mt-2 text-[12px] text-muted-foreground">
                  {item.comparisonLabel ? `${item.comparisonLabel}: ` : ""}
                  <span className="inline-block max-w-full font-medium text-foreground/85 tabular-nums whitespace-normal break-normal align-bottom">{item.comparisonValue}</span>
                </div>
              ) : null}
            </div>

            <div className="shrink-0" style={{ width: sparkW, height: sparkH }}>
              {spark ? (
                <svg width={sparkW} height={sparkH} viewBox={`0 0 ${sparkW} ${sparkH}`} className="opacity-70">
                  <polyline
                    points={points}
                    fill="none"
                    stroke="currentColor"
                    strokeWidth={2}
                    className={cn("", toneClass)}
                    strokeLinecap="round"
                    strokeLinejoin="round"
                  />
                </svg>
              ) : (
                <div className="h-full w-full rounded-md flex items-center justify-end">
                  <span className="text-[11px] font-medium leading-none text-muted-foreground/70">
                    {periodHint(item.label)}
                  </span>
                </div>
              )}
            </div>
          </div>
        </div>
        <div className="absolute inset-x-0 bottom-0 h-px bg-gradient-to-r from-transparent via-primary/10 to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-200" />
      </div>
    </motion.div>
  );
}
