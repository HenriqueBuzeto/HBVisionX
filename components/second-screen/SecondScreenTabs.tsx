"use client";

import type { ReactNode } from "react";
import { motion, AnimatePresence } from "motion/react";
import { cn } from "@/lib/utils";

export type SecondScreenTabItem = {
  id: string;
  label: string;
};

export function SecondScreenTabs({
  items,
  value,
  onValueChange,
  panels,
  className,
}: {
  items: SecondScreenTabItem[];
  value: string;
  onValueChange: (value: string) => void;
  panels: Record<string, ReactNode>;
  className?: string;
}) {
  return (
    <div className={cn("space-y-5", className)}>
      <div className="rounded-2xl border border-slate-200/70 bg-white p-1 shadow-sm">
        <div className="flex flex-wrap items-center gap-1" role="tablist" aria-label="Seções">
          {items.map((t) => {
            const selected = t.id === value;
            return (
              <button
                key={t.id}
                type="button"
                role="tab"
                aria-selected={selected}
                aria-controls={`second-screen-tab-panel-${t.id}`}
                id={`second-screen-tab-${t.id}`}
                onClick={() => onValueChange(t.id)}
                className={cn(
                  "relative whitespace-nowrap rounded-xl px-4 py-2 text-sm font-medium transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500/30",
                  selected
                    ? "bg-orange-50 text-orange-700"
                    : "text-slate-600 hover:bg-slate-50 hover:text-slate-900"
                )}
              >
                {t.label}
              </button>
            );
          })}
        </div>
      </div>

      {items.map((t) => {
        const selected = t.id === value;
        return (
          <div
            key={t.id}
            role="tabpanel"
            id={`second-screen-tab-panel-${t.id}`}
            aria-labelledby={`second-screen-tab-${t.id}`}
            hidden={!selected}
          >
            <AnimatePresence mode="wait">
              {selected ? (
                <motion.div
                  key={t.id}
                  initial={{ opacity: 0, y: 6 }}
                  animate={{ opacity: 1, y: 0 }}
                  exit={{ opacity: 0, y: -6 }}
                  transition={{ duration: 0.18, ease: "easeOut" }}
                >
                  {panels[t.id]}
                </motion.div>
              ) : null}
            </AnimatePresence>
          </div>
        );
      })}
    </div>
  );
}
