"use client";

import { motion } from "motion/react";
import { Progress } from "@/components/ui/progress";
import { cn } from "@/lib/utils";

export function GoalProgressCard({
  label,
  current,
  target,
  unit = "R$"
}: {
  label: string;
  current: number;
  target: number;
  unit?: string;
}) {
  const percent = target <= 0 ? 0 : Math.min(100, Math.round((current / target) * 100));
  const remaining = Math.max(0, target - current);

  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: 0.15, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200 h-full"
    >
      <div className="p-6 flex h-full flex-col">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{label}</h3>
            <p className="mt-1 text-[13px] text-muted-foreground">Acompanhamento da meta do período.</p>
          </div>
          <span
            className={cn(
              "shrink-0 rounded-full px-2.5 py-1 text-[12px] font-semibold tabular-nums",
              "border border-black/[0.06] bg-white/70 text-zinc-900 shadow-[inset_0_1px_0_rgba(255,255,255,0.65)]",
              "dark:border-white/[0.10] dark:bg-white/[0.04] dark:text-zinc-100"
            )}
          >
            {percent}%
          </span>
        </div>

        <div className="mt-4">
          <div className="text-[1.85rem] font-bold tracking-tight text-foreground tabular-nums leading-none">
            {unit} {current.toLocaleString("pt-BR")}
          </div>
          <div className="mt-2 flex flex-wrap items-center justify-between gap-x-4 gap-y-1 text-[13px] text-muted-foreground">
            <span>
              Meta: {unit} {target.toLocaleString("pt-BR")}
            </span>
            <span>
              Restante: {unit} {remaining.toLocaleString("pt-BR")}
            </span>
          </div>
        </div>

        <div className="mt-auto pt-5">
          <Progress value={percent} className="h-2.5" />
          <p className="mt-3 text-[13px] text-muted-foreground">
            Faltam {unit} {remaining.toLocaleString("pt-BR")} para atingir a meta.
          </p>
        </div>
      </div>
    </motion.div>
  );
}
