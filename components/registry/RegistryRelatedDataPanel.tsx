"use client";

import type { ReactNode } from "react";

export function RegistryRelatedDataPanel({
  title = "Dados relacionados",
  children
}: {
  title?: string;
  children: ReactNode;
}) {
  return (
    <section className="rounded-xl border border-border/80 bg-card/70 p-5 shadow-card backdrop-blur-md">
      <header className="flex items-start justify-between gap-3">
        <div>
          <h2 className="text-sm font-semibold text-foreground">{title}</h2>
          <p className="mt-1 text-xs text-muted-foreground">
            Informações vinculadas ao registro (ex.: receitas, atendimentos, itens).
          </p>
        </div>
      </header>

      <div className="mt-4">{children}</div>
    </section>
  );
}

