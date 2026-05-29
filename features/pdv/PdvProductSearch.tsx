"use client";

import { Search } from "lucide-react";

export function PdvProductSearch() {
  return (
    <div className="relative">
      <input
        type="text"
        placeholder="Buscar produto por código, referência ou descrição..."
        className="h-11 w-full rounded-xl border border-border bg-background/70 px-4 pr-10 text-sm text-foreground shadow-inner placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
      />
      <span className="pointer-events-none absolute right-3 top-1/2 flex h-7 w-7 -translate-y-1/2 items-center justify-center rounded-full bg-primary/10 text-primary">
        <Search className="h-4 w-4" />
      </span>
    </div>
  );
}

