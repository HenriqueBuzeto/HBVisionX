"use client";

import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export function FormField({
  label,
  required,
  hint,
  error,
  children,
  className,
}: {
  label: string;
  required?: boolean;
  hint?: string;
  error?: string;
  children: ReactNode;
  className?: string;
}) {
  return (
    <div className={cn("space-y-2", className)}>
      <div className="flex items-baseline justify-between gap-4">
        <label className="text-sm font-medium text-slate-900">
          {label}
          {required ? <span className="ml-1 text-orange-600">*</span> : null}
        </label>
        {hint ? <div className="text-xs text-slate-500">{hint}</div> : null}
      </div>

      <div>{children}</div>

      {error ? <p className="text-xs text-red-600">{error}</p> : null}
    </div>
  );
}
