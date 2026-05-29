"use client";

import * as React from "react";
import { cn } from "@/utils/cn";

export function StatusBadge({
  tone,
  children,
  className
}: {
  tone: "success" | "warning" | "danger" | "info" | "neutral";
  children: React.ReactNode;
  className?: string;
}) {
  const cls =
    tone === "success"
      ? "bg-emerald-500/10 text-emerald-200 ring-emerald-500/20"
      : tone === "warning"
        ? "bg-amber-500/10 text-amber-200 ring-amber-500/20"
        : tone === "danger"
          ? "bg-rose-500/10 text-rose-200 ring-rose-500/20"
          : tone === "info"
            ? "bg-sky-500/10 text-sky-200 ring-sky-500/20"
            : "bg-white/5 text-white/70 ring-white/10";

  return (
    <span
      className={cn(
        "inline-flex items-center gap-2 rounded-full px-2.5 py-1 text-[11px] font-semibold ring-1",
        cls,
        className
      )}
    >
      {children}
    </span>
  );
}

