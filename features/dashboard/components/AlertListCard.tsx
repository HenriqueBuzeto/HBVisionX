"use client";

import { AlertCircle, Info, ShieldAlert, CheckCircle2 } from "lucide-react";
import { motion } from "motion/react";
import type { AlertItem } from "../types";
import { cn } from "@/lib/utils";

function iconFor(level: AlertItem["level"]) {
  if (level === "danger") return <ShieldAlert className="h-4 w-4 text-[hsl(var(--destructive))]" />;
  if (level === "warning") return <AlertCircle className="h-4 w-4 text-[hsl(var(--warning))]" />;
  if (level === "success") return <CheckCircle2 className="h-4 w-4 text-[hsl(var(--success))]" />;
  return <Info className="h-4 w-4 text-[hsl(var(--info))]" />;
}

export function AlertListCard({ title, items }: { title: string; items: AlertItem[] }) {
  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: 0.2, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200 flex flex-col h-full"
    >
      <div className="px-6 pt-6 pb-4">
        <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{title}</h3>
        <p className="mt-1 text-[13px] text-muted-foreground">Itens que precisam de atenção hoje.</p>
      </div>
      <div className="space-y-2 px-6 pb-6 flex-1">
        {items.length === 0 ? (
          <p className="text-[13px] text-muted-foreground">Sem alertas no momento.</p>
        ) : (
          items.map((item) => (
            <div
              key={item.id}
              className="flex items-start gap-3 rounded-[14px] border border-border/80 dark:border-white/[0.06] bg-muted/25 dark:bg-white/[0.03] px-4 py-3 transition-colors duration-200 hover:bg-muted/45 dark:hover:bg-white/[0.05]"
            >
              {iconFor(item.level)}
              <div>
                <p className="text-[13.5px] font-semibold text-foreground">{item.title}</p>
                {item.subtitle && <p className="mt-0.5 text-[12.5px] text-muted-foreground">{item.subtitle}</p>}
              </div>
            </div>
          ))
        )}
      </div>
    </motion.div>
  );
}
