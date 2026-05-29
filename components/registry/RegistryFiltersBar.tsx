"use client";

import type { ReactNode } from "react";

export function RegistryFiltersBar({ children }: { children: ReactNode }) {
  return (
    <section className="relative overflow-hidden rounded-[18px] border border-black/[0.06] dark:border-white/[0.07] bg-gradient-to-b from-white/[0.92] to-white/[0.78] dark:from-white/[0.05] dark:to-white/[0.03] shadow-[0_8px_30px_rgba(15,23,42,0.05)] dark:shadow-[0_18px_46px_-18px_rgba(0,0,0,0.62)] backdrop-blur-[10px] p-5">
      {children}
    </section>
  );
}

