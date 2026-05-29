"use client";

import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

export function SecondScreenCard({
  title,
  description,
  rightAction,
  children,
  className,
}: {
  title?: string;
  description?: string;
  rightAction?: ReactNode;
  children: ReactNode;
  className?: string;
}) {
  return (
    <section
      className={cn(
        "rounded-2xl border border-slate-200/70 bg-white p-5 shadow-sm",
        className
      )}
    >
      {title ? (
        <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
          <div>
            <h2 className="text-sm font-semibold tracking-wide text-slate-900">{title}</h2>
            {description ? (
              <p className="mt-1 text-xs leading-relaxed text-slate-500">{description}</p>
            ) : null}
          </div>
          {rightAction ? <div className="shrink-0">{rightAction}</div> : null}
        </div>
      ) : null}

      <div className={cn(title ? "mt-4" : "")}>{children}</div>
    </section>
  );
}
