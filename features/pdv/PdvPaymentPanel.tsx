"use client";

import { Button } from "@/components/ui/button";

export function PdvPaymentPanel() {
  return (
    <section className="flex flex-col gap-3 rounded-xl border border-border/70 bg-card/95 p-4 shadow-sm">
      <header className="flex items-center justify-between">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
            Resumo & Pagamento
          </p>
          <h2 className="text-base font-semibold leading-tight">Total da venda</h2>
        </div>
        <div className="rounded-full bg-primary/10 px-3 py-1 text-xs font-medium text-primary">
          PDV Balcão
        </div>
      </header>

      <div className="space-y-1.5 text-sm">
        <div className="flex items-center justify-between text-muted-foreground">
          <span>Subtotal</span>
          <span>R$ 1.310,00</span>
        </div>
        <div className="flex items-center justify-between text-muted-foreground">
          <span>Descontos</span>
          <span>- R$ 0,00</span>
        </div>
        <div className="flex items-center justify-between text-muted-foreground">
          <span>Outros acréscimos</span>
          <span>R$ 0,00</span>
        </div>
        <div className="mt-2 flex items-center justify-between text-base font-semibold">
          <span>Total a receber</span>
          <span className="text-primary">R$ 1.310,00</span>
        </div>
      </div>

      <div className="mt-2 grid grid-cols-2 gap-2 text-xs">
        <button className="rounded-lg border border-border bg-background/70 px-3 py-2 text-left text-foreground transition hover:border-primary/60 hover:bg-primary/5">
          Dinheiro / Pix
        </button>
        <button className="rounded-lg border border-border bg-background/70 px-3 py-2 text-left text-foreground transition hover:border-primary/60 hover:bg-primary/5">
          Cartão crédito
        </button>
        <button className="rounded-lg border border-border bg-background/70 px-3 py-2 text-left text-foreground transition hover:border-primary/60 hover:bg-primary/5">
          Cartão débito
        </button>
        <button className="rounded-lg border border-border bg-background/70 px-3 py-2 text-left text-foreground transition hover:border-primary/60 hover:bg-primary/5">
          Convênio
        </button>
      </div>

      <Button className="mt-1 h-10 w-full text-sm font-semibold">
        Finalizar venda
      </Button>
    </section>
  );
}

