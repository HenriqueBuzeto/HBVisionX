"use client";

import type { ReactNode } from "react";

export function RegistryFormGrid({ children }: { children: ReactNode }) {
  return (
    <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
      {children}
    </div>
  );
}

