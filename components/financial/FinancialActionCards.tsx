"use client";

import React from "react";
import { cn } from "@/lib/utils";
import { FinancialActionCard } from "./types";
import {
  Plus,
  Minus,
  RefreshCcw,
  Lock,
  Unlock,
  Send,
  ArrowLeftRight,
  Download,
  PiggyBank,
  FilePlus,
  HelpCircle,
  FileCheck2,
  Receipt
} from "lucide-react";

interface FinancialActionCardsProps {
  actions: FinancialActionCard[];
  className?: string;
}

const iconMap: Record<string, React.ComponentType<any>> = {
  plus: Plus,
  minus: Minus,
  refresh: RefreshCcw,
  lock: Lock,
  unlock: Unlock,
  send: Send,
  transfer: ArrowLeftRight,
  download: Download,
  piggy: PiggyBank,
  filePlus: FilePlus,
  verify: FileCheck2,
  receipt: Receipt
};

export function FinancialActionCards({ actions, className }: FinancialActionCardsProps) {
  const getVariantStyles = (variant: FinancialActionCard["variant"]) => {
    switch (variant) {
      case "cyan":
        return "bg-cyan-500/10 hover:bg-cyan-500/15 border-cyan-500/25 text-cyan-600 dark:text-cyan-400";
      case "secondary":
        return "bg-secondary text-secondary-foreground hover:bg-secondary/80 border-border/40";
      case "outline":
        return "bg-background hover:bg-muted text-foreground border-border/80";
      case "default":
      default:
        return "bg-primary text-primary-foreground hover:brightness-105 border-transparent shadow-sm";
    }
  };

  return (
    <div className={cn("grid gap-3 grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6", className)}>
      {actions.map((act) => {
        const Icon = iconMap[act.iconName] || HelpCircle;

        return (
          <button
            key={act.id}
            onClick={act.onClick}
            className={cn(
              "flex flex-col items-center justify-center p-3.5 rounded-xl border text-center transition-all active:scale-[0.97] hover:-translate-y-px duration-250 cursor-pointer min-h-[96px] group",
              getVariantStyles(act.variant)
            )}
          >
            <div className="rounded-lg bg-black/[0.04] dark:bg-white/[0.03] p-2 group-hover:scale-105 transition-transform mb-2">
              <Icon className="h-4.5 w-4.5" />
            </div>
            <span className="text-xs font-bold tracking-tight block truncate w-full">{act.label}</span>
            {act.description && (
              <span className="text-[9px] text-muted-foreground/80 mt-1 block truncate w-full max-w-[120px]">
                {act.description}
              </span>
            )}
          </button>
        );
      })}
    </div>
  );
}
