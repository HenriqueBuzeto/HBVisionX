"use client";

import React from "react";
import { cn } from "@/lib/utils";

interface AnalyticsPanelProps {
  title: string;
  subtitle?: string;
  badge?: string;
  actions?: React.ReactNode;
  children: React.ReactNode;
  className?: string;
}

export function AnalyticsPanel({
  title,
  subtitle,
  badge,
  actions,
  children,
  className
}: AnalyticsPanelProps) {
  return (
    <div
      className={cn(
        "rounded-xl border border-border/80 bg-card/60 backdrop-blur-sm p-4 sm:p-5 shadow-sm space-y-4",
        className
      )}
    >
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2 border-b border-border/60 pb-3">
        <div>
          <div className="flex items-center gap-2">
            <h2 className="text-sm sm:text-base font-bold text-foreground tracking-tight">
              {title}
            </h2>
            {badge && (
              <span className="text-[10px] font-semibold px-2 py-0.5 rounded-full bg-orange-500/10 text-orange-600 dark:text-orange-400 border border-orange-500/20">
                {badge}
              </span>
            )}
          </div>
          {subtitle && (
            <p className="text-xs text-muted-foreground mt-0.5">{subtitle}</p>
          )}
        </div>

        {actions && <div className="flex items-center gap-2 self-start sm:self-center">{actions}</div>}
      </div>

      <div>{children}</div>
    </div>
  );
}

export function HorizontalBarRanking({
  items,
  maxRevenue,
  formatCurrency,
  onItemClick
}: {
  items: Array<{ key: string; label: string; value: number; share: number; subtext?: string }>;
  maxRevenue: number;
  formatCurrency: (val: number) => string;
  onItemClick?: (item: any) => void;
}) {
  return (
    <div className="space-y-2.5">
      {items.map((item, idx) => {
        const percentWidth = maxRevenue > 0 ? Math.min(100, (item.value / maxRevenue) * 100) : 0;
        return (
          <div
            key={item.key || idx}
            onClick={() => onItemClick && onItemClick(item)}
            className={`space-y-1 p-1.5 rounded-lg transition-colors ${
              onItemClick ? "cursor-pointer hover:bg-muted/40" : ""
            }`}
          >
            <div className="flex items-center justify-between text-xs">
              <div className="flex items-center gap-2 min-w-0">
                <span className="font-bold text-muted-foreground text-[10px] w-4">#{idx + 1}</span>
                <span className="font-medium text-foreground truncate" title={item.label}>
                  {item.label}
                </span>
                {item.subtext && (
                  <span className="text-[10px] text-muted-foreground hidden sm:inline">
                    ({item.subtext})
                  </span>
                )}
              </div>
              <div className="flex items-center gap-3 shrink-0">
                <span className="text-[11px] font-semibold text-foreground">
                  {formatCurrency(item.value)}
                </span>
                <span className="text-[10px] text-muted-foreground w-11 text-right">
                  {item.share.toFixed(1)}%
                </span>
              </div>
            </div>

            {/* Barra Horizontal */}
            <div className="h-2 w-full rounded-full bg-muted/70 overflow-hidden">
              <div
                className="h-full rounded-full bg-gradient-to-r from-orange-500 to-amber-500 transition-all duration-500"
                style={{ width: `${percentWidth}%` }}
              />
            </div>
          </div>
        );
      })}
    </div>
  );
}
