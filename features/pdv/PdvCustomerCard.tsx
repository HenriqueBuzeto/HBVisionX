"use client";

import { Button } from "@/components/ui/button";

export function PdvCustomerCard() {
  return (
    <section className="flex flex-col gap-3 rounded-xl border border-border/60 bg-card/95 p-4 shadow-sm">
      <header className="flex items-center justify-between gap-2">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
            Cliente
          </p>
          <h2 className="text-base font-semibold leading-tight">Selecione o cliente</h2>
        </div>
        <Button size="sm" variant="outline">
          Novo cliente
        </Button>
      </header>

      <div className="relative">
        <input
          type="text"
          placeholder="Buscar por nome, CPF ou telefone..."
          className="h-10 w-full rounded-lg border border-border bg-background/60 px-3 text-sm text-foreground shadow-inner placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
        />
      </div>

      <div className="rounded-lg border border-dashed border-border/60 bg-background/40 p-3 text-xs text-muted-foreground">
        Nenhum cliente selecionado. Busque um cliente existente ou cadastre um novo.
      </div>
    </section>
  );
}

