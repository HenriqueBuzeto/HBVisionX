"use client";

import React from "react";
import { Layers } from "lucide-react";

export interface AnalyzeByOption {
  value: string;
  label: string;
  description?: string;
}

interface AnalyzeBySelectorProps {
  value: string;
  onChange: (val: string) => void;
  options: AnalyzeByOption[];
  label?: string;
}

export function AnalyzeBySelector({
  value,
  onChange,
  options,
  label = "Analisar por (Dimensão):"
}: AnalyzeBySelectorProps) {
  return (
    <div className="flex flex-wrap items-center gap-2 text-xs">
      <div className="flex items-center gap-1.5 font-semibold text-muted-foreground">
        <Layers className="h-3.5 w-3.5 text-orange-600 dark:text-orange-400" />
        <span>{label}</span>
      </div>

      <div className="flex flex-wrap gap-1">
        {options.map((opt) => {
          const isSelected = value === opt.value;
          return (
            <button
              key={opt.value}
              type="button"
              onClick={() => onChange(opt.value)}
              className={`px-2.5 py-1 rounded-lg text-xs font-medium transition-all ${
                isSelected
                  ? "bg-orange-600 text-white shadow-sm font-semibold"
                  : "bg-muted/60 text-muted-foreground hover:bg-muted hover:text-foreground border border-border/50"
              }`}
            >
              {opt.label}
            </button>
          );
        })}
      </div>
    </div>
  );
}
