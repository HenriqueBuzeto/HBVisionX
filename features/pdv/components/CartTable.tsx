"use client";

import { useState } from "react";

type CartItem = {
  id: number;
  name: string;
  qty: number;
  unitPrice: number;
};

const INITIAL_ITEMS: CartItem[] = [
  {
    id: 1,
    name: "Armação acetato premium",
    qty: 1,
    unitPrice: 420
  },
  {
    id: 2,
    name: "Lente multifocal digital",
    qty: 1,
    unitPrice: 890
  }
];

export function CartTable() {
  const [items, setItems] = useState<CartItem[]>(INITIAL_ITEMS);

  const handleQtyChange = (id: number, delta: 1 | -1) => {
    setItems((prev) =>
      prev
        .map((item) =>
          item.id === id
            ? { ...item, qty: Math.max(1, item.qty + delta) }
            : item
        )
        .filter((item) => item.qty > 0)
    );
  };

  const handleRemove = (id: number) => {
    setItems((prev) => prev.filter((item) => item.id !== id));
  };

  const subtotal = items.reduce(
    (acc, item) => acc + item.unitPrice * item.qty,
    0
  );

  return (
    <section className="mt-6 flex flex-col rounded-xl border border-border/70 bg-white p-4 shadow-sm md:mt-6 md:p-6">
      <header className="mb-3 flex items-center justify-between">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Itens da cesta
          </p>
          <h2 className="text-sm font-semibold leading-tight">
            Conferência antes do pagamento
          </h2>
        </div>
        <p className="text-xs text-muted-foreground">
          {items.length} itens · Subtotal{" "}
          <span className="font-semibold text-primary">
            {formatCurrency(subtotal)}
          </span>
        </p>
      </header>

      <div className="hidden grid-cols-[1.4fr_0.6fr_0.6fr_auto] gap-2 border-b border-border/60 pb-2 text-[11px] font-medium uppercase tracking-wide text-muted-foreground md:grid">
        <span>Produto</span>
        <span className="text-right">Quantidade</span>
        <span className="text-right">Subtotal</span>
        <span className="text-right">Ações</span>
      </div>

      <div className="mt-1 max-h-52 overflow-y-auto">
        <ul className="m-0 space-y-1 p-0 text-xs">
          {items.map((item) => {
            const lineTotal = item.unitPrice * item.qty;
            return (
              <li
                key={item.id}
                className="grid grid-cols-[1.3fr_0.6fr_0.6fr_auto] items-center gap-2 rounded-xl border border-transparent bg-background/60 px-2 py-2 text-foreground transition hover:border-primary/50 hover:bg-primary/5 md:px-3"
              >
                <div className="flex flex-col">
                  <span className="truncate text-[13px] font-medium">
                    {item.name}
                  </span>
                  <span className="text-[11px] text-muted-foreground">
                    {formatCurrency(item.unitPrice)} un.
                  </span>
                </div>

                <div className="flex items-center justify-end gap-2">
                  <button
                    type="button"
                    onClick={() => handleQtyChange(item.id, -1)}
                    className="flex h-7 w-7 items-center justify-center rounded-full border border-border bg-background text-xs hover:border-primary hover:text-primary"
                  >
                    -
                  </button>
                  <span className="min-w-[32px] text-center text-[13px] font-medium">
                    {item.qty}
                  </span>
                  <button
                    type="button"
                    onClick={() => handleQtyChange(item.id, 1)}
                    className="flex h-7 w-7 items-center justify-center rounded-full border border-border bg-background text-xs hover:border-primary hover:text-primary"
                  >
                    +
                  </button>
                </div>

                <span className="text-right text-[13px] font-semibold text-primary">
                  {formatCurrency(lineTotal)}
                </span>

                <button
                  type="button"
                  onClick={() => handleRemove(item.id)}
                  className="text-right text-[11px] text-muted-foreground hover:text-destructive"
                >
                  Remover
                </button>
              </li>
            );
          })}
        </ul>
      </div>
    </section>
  );
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", {
    style: "currency",
    currency: "BRL"
  });
}

