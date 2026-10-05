"use client";

import React from "react";
import { cn } from "@/lib/utils";
import { FinancialInsight } from "./types";
import { AlertCircle, AlertTriangle, CheckCircle2, Info, ArrowRight } from "lucide-react";
import { Button } from "@/components/ui/button";

interface FinancialInsightPanelProps {
  insights: FinancialInsight[];
  title?: string;
  className?: string;
}

export function FinancialInsightPanel({
  insights,
  title = "Painel de Insights & Recomendações",
  className
}: FinancialInsightPanelProps) {
  if (insights.length === 0) return null;

  const renderIcon = (type: FinancialInsight["type"]) => {
    switch (type) {
      case "error":
        return <AlertCircle className="h-4.5 w-4.5 text-rose-500 shrink-0" />;
      case "warning":
        return <AlertTriangle className="h-4.5 w-4.5 text-amber-500 shrink-0" />;
      case "success":
        return <CheckCircle2 className="h-4.5 w-4.5 text-emerald-500 shrink-0" />;
      case "info":
      default:
        return <Info className="h-4.5 w-4.5 text-cyan-500 shrink-0" />;
    }
  };

  const getBorderColor = (type: FinancialInsight["type"]) => {
    switch (type) {
      case "error":
        return "border-rose-500/20 bg-rose-500/[0.02]";
      case "warning":
        return "border-amber-500/20 bg-amber-500/[0.02]";
      case "success":
        return "border-emerald-500/20 bg-emerald-500/[0.02]";
      case "info":
      default:
        return "border-cyan-500/20 bg-cyan-500/[0.02]";
    }
  };

  return (
    <div className={cn("rounded-2xl border border-border/60 dark:border-white/[0.04] bg-card p-5 space-y-4 shadow-sm", className)}>
      <div className="flex items-center justify-between border-b border-border/40 dark:border-white/[0.03] pb-3">
        <h3 className="text-xs font-bold text-foreground/80 uppercase tracking-widest flex items-center gap-2">
          <Info className="h-4 w-4 text-primary" />
          {title}
        </h3>
        <span className="text-[10px] text-muted-foreground/60 font-medium font-mono">
          {insights.length} recomendações
        </span>
      </div>

      <div className="grid gap-3">
        {insights.map((insight) => (
          <div
            key={insight.id}
            className={cn(
              "p-3 rounded-xl border flex items-start justify-between gap-3 text-xs leading-relaxed transition-all",
              getBorderColor(insight.type)
            )}
          >
            <div className="flex items-start gap-2.5 min-w-0">
              {renderIcon(insight.type)}
              <span className="text-foreground/90 font-medium">{insight.message}</span>
            </div>

            {insight.actionLabel && insight.onAction && (
              <Button
                variant="ghost"
                size="xs"
                onClick={insight.onAction}
                className="gap-1 rounded-full px-3 text-[10px] font-bold text-primary hover:bg-primary/10 hover:text-primary hover:-translate-y-0.5"
              >
                {insight.actionLabel}
                <ArrowRight className="h-3 w-3" />
              </Button>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}
