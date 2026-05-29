"use client";

import type { RegistryTabsProps } from "./registryTypes";
import { motion, AnimatePresence } from "motion/react";

export function RegistryTabs({
  items,
  value,
  onValueChange,
  panels
}: RegistryTabsProps) {
  return (
    <div className="space-y-4">
      <div>
        <div
          className="flex flex-wrap items-center gap-1 rounded-[18px] border border-black/[0.06] dark:border-white/[0.08] bg-white/70 dark:bg-white/[0.03] p-1 shadow-[0_8px_26px_rgba(15,23,42,0.04)] backdrop-blur-md"
          role="tablist"
          aria-label="Seções"
        >
          {items.map((t) => {
            const selected = t.id === value;
            return (
              <button
                key={t.id}
                type="button"
                role="tab"
                aria-selected={selected}
                aria-controls={`registry-tab-panel-${t.id}`}
                id={`registry-tab-${t.id}`}
                onClick={() => onValueChange(t.id)}
                className={[
                  "relative whitespace-nowrap rounded-2xl px-4 py-2 text-sm font-medium transition-[background-color,transform,box-shadow,color] duration-200 ease-out focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500/20 active:translate-y-[0.5px]",
                  selected
                    ? "bg-orange-500/10 text-orange-700 dark:text-orange-300 shadow-[0_10px_22px_rgba(249,115,22,0.10)]"
                    : "text-muted-foreground hover:bg-white/50 dark:hover:bg-white/[0.06] hover:text-foreground",
                  ""
                ].join(" ")}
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
            id={`registry-tab-panel-${t.id}`}
            aria-labelledby={`registry-tab-${t.id}`}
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

