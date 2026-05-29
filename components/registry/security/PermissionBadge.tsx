"use client";

import type { ReactNode } from "react";

export function PermissionBadge({
  kind,
  children
}: {
  kind: "readonly" | "approval" | "sensitive" | "denied";
  children: ReactNode;
}) {
  const cls =
    kind === "readonly"
      ? "border-zinc-300/70 bg-zinc-200/40 text-zinc-700 dark:border-zinc-700 dark:bg-zinc-800/40 dark:text-zinc-300"
      : kind === "approval"
        ? "border-amber-400/50 bg-amber-500/10 text-amber-700 dark:text-amber-300"
        : kind === "sensitive"
          ? "border-purple-400/50 bg-purple-500/10 text-purple-700 dark:text-purple-300"
          : "border-destructive/50 bg-destructive/10 text-destructive";

  return (
    <span className={`inline-flex items-center rounded-full border px-2 py-0.5 text-[11px] font-medium ${cls}`}>
      {children}
    </span>
  );
}

