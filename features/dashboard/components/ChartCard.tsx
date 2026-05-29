"use client";

import { motion } from "motion/react";
import type { ReactNode } from "react";

export function ChartCard({
  title,
  subtitle,
  children,
  action,
  index = 0
}: {
  title: string;
  subtitle?: string;
  children: ReactNode;
  action?: ReactNode;
  index?: number;
}) {
  return (
    <motion.div
      initial={{ opacity: 0, y: 12 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: index * 0.05, ease: [0.25, 0.46, 0.45, 0.94] }}
      className="group card-premium rounded-[20px] overflow-hidden transition-all duration-200 flex flex-col h-full"
    >
      <div className="flex flex-row items-start justify-between gap-4 px-6 pt-6 pb-4">
        <div>
          <h3 className="text-[15px] font-semibold tracking-tight text-foreground">{title}</h3>
          {subtitle && <p className="mt-0.5 text-[13px] text-muted-foreground">{subtitle}</p>}
        </div>
        {action}
      </div>
      <div className="px-6 pb-6 flex-1 flex">{children}</div>
    </motion.div>
  );
}
