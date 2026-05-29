"use client";

import { useMemo } from "react";
import { AlertCircle, CheckCircle2, Clock, Info, ShieldAlert, User, Building2 } from "lucide-react";
import { motion } from "motion/react";
import type { AlertRow } from "../alerts-types";
import { areaLabels } from "../alerts-mock";
import { cn } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

function iconFor(level: AlertRow["level"]) {
  if (level === "danger") return <ShieldAlert className="h-4 w-4 text-[hsl(var(--destructive))]" />;
  if (level === "warning") return <AlertCircle className="h-4 w-4 text-[hsl(var(--warning))]" />;
  if (level === "success") return <CheckCircle2 className="h-4 w-4 text-[hsl(var(--success))]" />;
  return <Info className="h-4 w-4 text-[hsl(var(--info))]" />;
}

function levelBadge(level: AlertRow["level"]) {
  if (level === "danger") return "bg-rose-500/15 text-rose-700 border border-rose-500/20 dark:bg-rose-500/20 dark:text-rose-200 dark:border-rose-500/25";
  if (level === "warning") return "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25";
  if (level === "success") return "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25";
  return "bg-sky-500/12 text-sky-700 border border-sky-500/20 dark:bg-sky-500/18 dark:text-sky-200 dark:border-sky-500/25";
}

function levelLabel(level: AlertRow["level"]) {
  if (level === "danger") return "Crítico";
  if (level === "warning") return "Atenção";
  if (level === "success") return "OK";
  return "Info";
}

function statusBadge(status: AlertRow["status"]) {
  if (status === "resolved") return "bg-emerald-500/12 text-emerald-700 border border-emerald-500/20 dark:bg-emerald-500/18 dark:text-emerald-200 dark:border-emerald-500/25";
  if (status === "snoozed") return "bg-slate-500/10 text-slate-700 border border-slate-500/15 dark:bg-white/[0.04] dark:text-zinc-200 dark:border-white/[0.10]";
  return "bg-amber-500/15 text-amber-700 border border-amber-500/20 dark:bg-amber-500/20 dark:text-amber-200 dark:border-amber-500/25";
}

function statusLabel(status: AlertRow["status"]) {
  if (status === "resolved") return "Resolvido";
  if (status === "snoozed") return "Adiado";
  return "Aberto";
}

export function AlertsCenterList({
  title,
  subtitle,
  rows
}: {
  title: string;
  subtitle?: string;
  rows: AlertRow[];
}) {
  const sorted = useMemo(() => {
    const weight: Record<AlertRow["level"], number> = { danger: 0, warning: 1, info: 2, success: 3 };
    return rows.slice().sort((a, b) => weight[a.level] - weight[b.level]);
  }, [rows]);

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: 0.2, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200 flex flex-col h-full"
    >
      <div className="px-6 pt-6 pb-4">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{title}</h3>
            {subtitle ? <p className="mt-1 text-[13px] text-muted-foreground">{subtitle}</p> : null}
          </div>
          <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2.5 py-1 text-xs font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
            {rows.length} itens
          </span>
        </div>
      </div>

      <div className="space-y-2 px-6 pb-6 flex-1">
        {sorted.length === 0 ? (
          <div className="rounded-[16px] border border-dashed border-black/[0.10] dark:border-white/[0.10] bg-muted/20 dark:bg-white/[0.02] p-4">
            <p className="text-[13px] text-muted-foreground">Sem alertas para os filtros selecionados.</p>
          </div>
        ) : (
          sorted.map((item) => (
            <div
              key={item.id}
              className="rounded-[16px] border border-border/80 dark:border-white/[0.06] bg-muted/25 dark:bg-white/[0.03] px-4 py-3 transition-colors duration-200 hover:bg-muted/45 dark:hover:bg-white/[0.05]"
            >
              <div className="flex items-start justify-between gap-3">
                <div className="flex items-start gap-3">
                  {iconFor(item.level)}
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <p className="text-[13.5px] font-semibold text-foreground">{item.title}</p>
                      <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", levelBadge(item.level))}>
                        {levelLabel(item.level)}
                      </Badge>
                      <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", statusBadge(item.status))}>
                        {statusLabel(item.status)}
                      </Badge>
                    </div>
                    {item.subtitle ? <p className="mt-0.5 text-[12.5px] text-muted-foreground">{item.subtitle}</p> : null}

                    <div className="mt-2 flex flex-wrap items-center gap-x-3 gap-y-1 text-[12px] text-muted-foreground">
                      <span className="inline-flex items-center gap-1">
                        <Clock className="h-3.5 w-3.5" />
                        {item.dueAt ? `Prazo: ${new Date(item.dueAt).toLocaleDateString("pt-BR")}` : "Sem prazo"}
                      </span>
                      <span className="inline-flex items-center gap-1">
                        <Building2 className="h-3.5 w-3.5" />
                        {item.branch ?? "Todas"}
                      </span>
                      <span className="inline-flex items-center gap-1">
                        <User className="h-3.5 w-3.5" />
                        {item.assignee ?? "—"}
                      </span>
                      <span className="inline-flex items-center rounded-full border border-black/[0.06] dark:border-white/[0.10] bg-white/70 dark:bg-white/[0.04] px-2 py-0.5 text-[11px] font-semibold text-foreground shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]">
                        {areaLabels[item.area]}
                      </span>
                    </div>
                  </div>
                </div>

                <div className="flex items-center gap-2">
                  <Button
                    variant="outline"
                    size="sm"
                    className="h-8 rounded-full px-3"
                    onClick={() => {
                      // UI-only
                    }}
                  >
                    Adiar
                  </Button>
                  <Button
                    size="sm"
                    className="h-8 rounded-full px-3"
                    onClick={() => {
                      // UI-only
                    }}
                  >
                    Resolver
                  </Button>
                </div>
              </div>
            </div>
          ))
        )}
      </div>
    </motion.div>
  );
}
