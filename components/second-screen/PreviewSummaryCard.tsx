"use client";

import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export function PreviewSummaryCard({
  title,
  icon,
  items,
  hint,
  className,
}: {
  title: string;
  icon?: ReactNode;
  items: Array<{ label: string; value: ReactNode }>; 
  hint?: { title: string; description: string };
  className?: string;
}) {
  return (
    <aside className={cn("rounded-2xl border border-slate-200/70 bg-white p-5 shadow-sm", className)}>
      <div className="flex items-start gap-3">
        {icon ? (
          <div className="flex size-11 items-center justify-center rounded-2xl border border-slate-200 bg-slate-50 text-slate-700">
            {icon}
          </div>
        ) : null}
        <div>
          <h3 className="text-sm font-semibold text-slate-900">{title}</h3>
          <p className="mt-1 text-xs text-slate-500">Resumo</p>
        </div>
      </div>

      <dl className="mt-5 space-y-3">
        {items.map((it) => (
          <div key={it.label} className="grid grid-cols-[120px,1fr] gap-3">
            <dt className="text-xs text-slate-500">{it.label}</dt>
            <dd className="text-xs font-medium text-slate-900 truncate">{it.value}</dd>
          </div>
        ))}
      </dl>

      {hint ? (
        <div className="mt-5 rounded-2xl border border-orange-200 bg-orange-50 p-4">
          <div className="text-xs font-semibold text-orange-900">{hint.title}</div>
          <div className="mt-1 text-xs leading-relaxed text-orange-700">{hint.description}</div>
        </div>
      ) : null}
    </aside>
  );
}
