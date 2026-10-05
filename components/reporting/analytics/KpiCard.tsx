"use client";

import React from "react";
import { ArrowUpRight, ArrowDownRight, HelpCircle, Lock } from "lucide-react";
import { KpiCardProps } from "./types";
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from "@/components/ui/tooltip";

export function KpiCard({
  label,
  value,
  prefix,
  suffix,
  deltaPercent,
  deltaLabel = "vs período ant.",
  deltaDirection = "positive",
  contextText,
  isSensitive = false,
  canViewSensitive = true,
  tooltip,
  badge,
  status = "normal",
  onClick
}: KpiCardProps) {
  // Tratamento de sigilo de acordo com RBAC
  const isMasked = isSensitive && !canViewSensitive;

  // Direção da cor do delta percentual
  let deltaColorClass = "text-muted-foreground";
  let DeltaIcon = null;

  if (deltaPercent != null && deltaPercent !== 0) {
    const isUp = deltaPercent > 0;
    DeltaIcon = isUp ? ArrowUpRight : ArrowDownRight;

    if (deltaDirection === "invert") {
      // Ex: Inadimplência subindo é ruim (vermelho), caindo é bom (verde)
      deltaColorClass = isUp ? "text-rose-600 dark:text-rose-400" : "text-emerald-600 dark:text-emerald-400";
    } else if (deltaDirection === "positive") {
      // Ex: Faturamento ou Margem subindo é bom (verde)
      deltaColorClass = isUp ? "text-emerald-600 dark:text-emerald-400" : "text-rose-600 dark:text-rose-400";
    } else if (deltaDirection === "neutral") {
      deltaColorClass = "text-foreground";
    }
  }

  const borderStatusClass =
    status === "critical"
      ? "border-rose-500/40 bg-rose-500/[0.02]"
      : status === "warning"
      ? "border-amber-500/40 bg-amber-500/[0.02]"
      : status === "positive"
      ? "border-emerald-500/40 bg-emerald-500/[0.02]"
      : "border-border/80 bg-card/60";

  return (
    <div
      onClick={onClick}
      className={`rounded-xl border p-4 transition-all duration-200 backdrop-blur-sm ${borderStatusClass} ${
        onClick ? "cursor-pointer hover:border-orange-500/50 hover:shadow-sm" : ""
      }`}
    >
      {/* Header do Card */}
      <div className="flex items-center justify-between gap-2">
        <div className="flex items-center gap-1.5 min-w-0">
          <span className="text-xs font-semibold text-muted-foreground tracking-tight truncate">
            {label}
          </span>
          {tooltip && (
            <TooltipProvider>
              <Tooltip>
                <TooltipTrigger asChild>
                  <HelpCircle className="h-3 w-3 text-muted-foreground/70 shrink-0 cursor-help" />
                </TooltipTrigger>
                <TooltipContent className="text-xs max-w-xs">{tooltip}</TooltipContent>
              </Tooltip>
            </TooltipProvider>
          )}
        </div>

        {badge && (
          <span className="text-[10px] font-bold px-1.5 py-0.5 rounded bg-muted text-muted-foreground border border-border/60 uppercase">
            {badge}
          </span>
        )}
      </div>

      {/* Valor Principal */}
      <div className="mt-2.5 flex items-baseline gap-1 overflow-hidden">
        {isMasked ? (
          <div className="flex items-center gap-1.5 text-muted-foreground py-1">
            <Lock className="h-4 w-4" />
            <span className="text-base font-semibold tracking-tight">Sigiloso</span>
          </div>
        ) : (
          <>
            {prefix && <span className="text-xs font-medium text-muted-foreground shrink-0">{prefix}</span>}
            <span className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-foreground tabular-nums truncate" title={String(value)}>
              {value}
            </span>
            {suffix && <span className="text-xs font-medium text-muted-foreground shrink-0">{suffix}</span>}
          </>
        )}
      </div>

      {/* Delta e Contexto */}
      <div className="mt-2 flex items-center justify-between gap-2 text-[11px]">
        {deltaPercent != null && !isMasked ? (
          <div className={`flex items-center gap-0.5 font-semibold ${deltaColorClass}`}>
            {DeltaIcon && <DeltaIcon className="h-3.5 w-3.5 shrink-0" />}
            <span>{Math.abs(deltaPercent).toFixed(1)}%</span>
            <span className="text-[10px] font-normal text-muted-foreground ml-1 truncate">
              {deltaLabel}
            </span>
          </div>
        ) : (
          contextText && (
            <span className="text-[10px] text-muted-foreground truncate" title={contextText}>
              {contextText}
            </span>
          )
        )}
      </div>
    </div>
  );
}

export function KpiGrid({ children, columns = 4 }: { children: React.ReactNode; columns?: 4 | 5 | 6 }) {
  const colClass =
    columns === 5
      ? "grid-cols-1 sm:grid-cols-2 lg:grid-cols-5"
      : columns === 6
      ? "grid-cols-1 sm:grid-cols-3 lg:grid-cols-6"
      : "grid-cols-1 sm:grid-cols-2 lg:grid-cols-4";

  return <div className={`grid gap-3 ${colClass}`}>{children}</div>;
}
