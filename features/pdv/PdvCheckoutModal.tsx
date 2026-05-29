"use client";

import { Button } from "@/components/ui/button";
import { useState } from "react";

export function PdvCheckoutModal() {
  const [open, setOpen] = useState(false);

  return (
    <>
      <Button
        className="h-10 w-full text-sm font-semibold"
        onClick={() => setOpen(true)}
      >
        Finalizar venda
      </Button>

      {open && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-sm">
          <div className="w-full max-w-xl rounded-2xl border border-border/70 bg-card/95 p-4 shadow-2xl">
            <header className="mb-3 flex items-center justify-between gap-3">
              <div>
                <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                  Fechamento
                </p>
                <h2 className="text-base font-semibold leading-tight">
                  Confirme o recebimento
                </h2>
              </div>
              <button
                type="button"
                onClick={() => setOpen(false)}
                className="rounded-full bg-background/80 px-3 py-1 text-xs text-muted-foreground hover:bg-accent hover:text-accent-foreground"
              >
                Fechar
              </button>
            </header>

            <div className="space-y-3 text-sm">
              <div className="flex items-center justify-between rounded-lg border border-border/60 bg-background/60 px-3 py-2">
                <span className="text-muted-foreground">Total da venda</span>
                <span className="text-base font-semibold text-primary">
                  R$ 1.310,00
                </span>
              </div>

              <div className="grid grid-cols-2 gap-2 text-xs">
                <PaymentInput label="Dinheiro / Pix" placeholder="R$ 0,00" />
                <PaymentInput label="Cartão crédito" placeholder="R$ 0,00" />
                <PaymentInput label="Cartão débito" placeholder="R$ 0,00" />
                <PaymentInput label="Convênio" placeholder="R$ 0,00" />
              </div>
            </div>

            <footer className="mt-4 flex items-center justify-between text-xs text-muted-foreground">
              <span>Exemplo estático apenas para layout.</span>
              <Button size="sm">Confirmar recebimento</Button>
            </footer>
          </div>
        </div>
      )}
    </>
  );
}

function PaymentInput({
  label,
  placeholder
}: {
  label: string;
  placeholder: string;
}) {
  return (
    <label className="space-y-1 text-[11px]">
      <span className="block text-[11px] text-muted-foreground">{label}</span>
      <input
        placeholder={placeholder}
        className="h-9 w-full rounded-md border border-border bg-background/80 px-2 text-[11px] text-foreground placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-primary"
      />
    </label>
  );
}

