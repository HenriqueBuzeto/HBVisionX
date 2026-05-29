"use client";

import { Button } from "@/components/ui/button";
import { cn } from "@/utils/cn";
import { useState } from "react";

type Method = "cash" | "pix" | "credit" | "debit" | "agreement" | "installments";

export function PaymentPanel() {
  const [method, setMethod] = useState<Method>("cash");

  return (
    <section className="rounded-xl border border-border/60 bg-white p-4 shadow-sm md:p-5">
      <header className="mb-3">
        <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
          Pagamento
        </p>
        <h2 className="text-sm font-semibold text-foreground">
          Selecione a forma de pagamento
        </h2>
      </header>

      <div className="grid grid-cols-2 gap-2 text-xs">
        <MethodButton label="Dinheiro" active={method === "cash"} onClick={() => setMethod("cash")} />
        <MethodButton label="PIX" active={method === "pix"} onClick={() => setMethod("pix")} />
        <MethodButton label="Crédito" active={method === "credit"} onClick={() => setMethod("credit")} />
        <MethodButton label="Débito" active={method === "debit"} onClick={() => setMethod("debit")} />
        <MethodButton label="Convênio" active={method === "agreement"} onClick={() => setMethod("agreement")} />
        <MethodButton label="Parcelado" active={method === "installments"} onClick={() => setMethod("installments")} />
      </div>

      {method === "installments" ? (
        <div className="mt-3 grid grid-cols-2 gap-2 text-xs">
          <label className="space-y-1">
            <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
              Parcelas
            </span>
            <input className="h-9 w-full rounded-lg border border-border bg-background px-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary" placeholder="Ex.: 3" />
          </label>
          <label className="space-y-1">
            <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
              Valor/Parcela
            </span>
            <input className="h-9 w-full rounded-lg border border-border bg-background px-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary" placeholder="R$ 0,00" />
          </label>
        </div>
      ) : null}

      <div className="mt-4">
        <Button className="h-11 w-full text-sm font-semibold">
          Confirmar pagamento
        </Button>
      </div>
    </section>
  );
}

function MethodButton({
  label,
  active,
  onClick
}: {
  label: string;
  active: boolean;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        "rounded-xl border px-3 py-2 text-left text-[11px] font-medium transition",
        active
          ? "border-primary bg-primary/5 text-primary"
          : "border-border bg-background text-foreground hover:border-primary/60 hover:bg-primary/5"
      )}
    >
      {label}
    </button>
  );
}

