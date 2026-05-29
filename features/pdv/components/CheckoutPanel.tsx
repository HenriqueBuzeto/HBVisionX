"use client";

import { Button } from "@/components/ui/button";

export function CheckoutPanel() {
  return (
    <section className="flex h-full flex-col gap-4 rounded-xl border border-border/70 bg-white p-6 shadow-sm">
      <header className="flex items-center justify-between gap-2">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Resumo do pedido
          </p>
          <h2 className="text-base font-semibold leading-tight">
            Total da venda
          </h2>
        </div>
        <div className="rounded-full bg-primary/10 px-3 py-1 text-[11px] font-medium text-primary">
          PDV Balcão
        </div>
      </header>

      <div className="space-y-1.5 text-sm">
        <Row label="Subtotal" value="R$ 1.310,00" />
        <Row label="Descontos" value="- R$ 0,00" />
        <Row label="Taxas / impostos" value="R$ 0,00" />
        <div className="mt-2 flex items-center justify-between text-base font-semibold">
          <span>Total a receber</span>
          <span className="text-primary">R$ 1.310,00</span>
        </div>
      </div>

      <div className="mt-2 grid grid-cols-2 gap-2 text-xs">
        <PayButton label="Dinheiro / Pix" />
        <PayButton label="Cartão crédito" />
        <PayButton label="Cartão débito" />
        <PayButton label="PIX" />
        <PayButton label="Convênio" />
        <PayButton label="Parcelado" />
      </div>

      <Button className="mt-1 h-11 w-full text-sm font-semibold">
        Finalizar venda (F8)
      </Button>

      <div className="mt-1 rounded-lg border border-dashed border-border/60 px-3 py-2 text-[11px] text-muted-foreground">
        <p className="mb-1 font-semibold uppercase tracking-wide">
          Atalhos do teclado
        </p>
        <p>F2 – Buscar cliente · F3 – Buscar produto · F4 – Aplicar desconto · F8 – Finalizar venda</p>
      </div>
    </section>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-center justify-between text-muted-foreground">
      <span>{label}</span>
      <span>{value}</span>
    </div>
  );
}

function PayButton({ label }: { label: string }) {
  return (
    <button className="rounded-lg border border-border bg-background/80 px-3 py-2 text-left text-[11px] text-foreground transition hover:border-primary/60 hover:bg-primary/5">
      {label}
    </button>
  );
}

