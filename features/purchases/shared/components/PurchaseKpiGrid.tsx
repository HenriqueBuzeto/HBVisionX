import { ReactNode } from "react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { Skeleton } from "@/components/ui/skeleton";
import * as LucideIcons from "lucide-react";

export interface PurchaseKpi {
  id: string;
  title: string;
  value: number;
  format: "number" | "currency" | "percent";
  iconName: string;
  changeLabel?: string;
  trend?: "up" | "down" | "neutral";
  color?: "default" | "orange" | "emerald" | "rose" | "blue";
  onClick?: () => void;
}

interface PurchaseKpiCardProps {
  kpi: PurchaseKpi;
  loading?: boolean;
}

export function PurchaseKpiCard({ kpi, loading }: PurchaseKpiCardProps) {
  // @ts-ignore
  const Icon = LucideIcons[kpi.iconName.split('-').map(part => part.charAt(0).toUpperCase() + part.slice(1)).join('')] || LucideIcons.Activity;

  const colorStyles = {
    default: "text-foreground bg-muted/50",
    orange: "text-orange-600 bg-orange-100 dark:text-orange-400 dark:bg-orange-500/10",
    emerald: "text-emerald-600 bg-emerald-100 dark:text-emerald-400 dark:bg-emerald-500/10",
    rose: "text-rose-600 bg-rose-100 dark:text-rose-400 dark:bg-rose-500/10",
    blue: "text-blue-600 bg-blue-100 dark:text-blue-400 dark:bg-blue-500/10",
  };

  const selectedColor = colorStyles[kpi.color || "default"];

  if (loading) {
    return (
      <div className="bg-card border rounded-2xl p-5 space-y-4 shadow-sm">
        <div className="flex items-center justify-between">
          <Skeleton className="h-4 w-24" />
          <Skeleton className="h-8 w-8 rounded-full" />
        </div>
        <Skeleton className="h-8 w-32" />
        <Skeleton className="h-3 w-40" />
      </div>
    );
  }

  return (
    <div 
      className={cn(
        "bg-card border rounded-2xl p-5 shadow-sm transition-all duration-200",
        kpi.onClick && "cursor-pointer hover:border-orange-500/50 hover:shadow-md"
      )}
      onClick={kpi.onClick}
    >
      <div className="flex items-center justify-between mb-4">
        <h3 className="text-sm font-medium text-muted-foreground">{kpi.title}</h3>
        <div className={cn("p-2 rounded-full", selectedColor)}>
          <Icon className="w-4 h-4" />
        </div>
      </div>
      
      <div className="space-y-1">
        <h2 className="text-2xl font-bold tracking-tight text-foreground">
          {kpi.format === "currency" ? formatBRL(kpi.value * 100) : 
           kpi.format === "percent" ? `${kpi.value}%` : 
           kpi.value.toLocaleString('pt-BR')}
        </h2>
        {kpi.changeLabel && (
          <p className="text-xs text-muted-foreground flex items-center gap-1">
            {kpi.trend === "up" && <LucideIcons.ArrowUpRight className="w-3 h-3 text-emerald-500" />}
            {kpi.trend === "down" && <LucideIcons.ArrowDownRight className="w-3 h-3 text-rose-500" />}
            {kpi.changeLabel}
          </p>
        )}
      </div>
    </div>
  );
}

export function PurchaseKpiGrid({ kpis, loading }: { kpis: PurchaseKpi[], loading?: boolean }) {
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
      {kpis.map((kpi) => (
        <PurchaseKpiCard key={kpi.id} kpi={kpi} loading={loading} />
      ))}
    </div>
  );
}
