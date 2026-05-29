"use client";

const MOCK_ROWS = [
  {
    id: 1,
    name: "Armação acetato premium",
    qty: 1,
    unitPrice: "R$ 420,00",
    total: "R$ 420,00"
  },
  {
    id: 2,
    name: "Lente multifocal digital",
    qty: 1,
    unitPrice: "R$ 890,00",
    total: "R$ 890,00"
  }
];

export function PdvCartTable() {
  return (
    <section className="flex h-full flex-col rounded-xl border border-border/70 bg-card/95 p-3 shadow-sm">
      <header className="mb-2 flex items-center justify-between">
        <h2 className="text-sm font-semibold">Cesta de itens</h2>
        <p className="text-xs text-muted-foreground">
          {MOCK_ROWS.length} itens
        </p>
      </header>

      <div className="mb-1 grid grid-cols-[1fr_auto_auto] gap-2 px-2 text-[11px] font-medium uppercase tracking-wide text-muted-foreground">
        <span>Produto</span>
        <span className="text-right">Qtd.</span>
        <span className="text-right">Total</span>
      </div>

      <div className="flex-1 overflow-y-auto">
        <ul className="m-0 space-y-1 p-0">
          {MOCK_ROWS.map((row) => (
            <li
              key={row.id}
              className="group grid grid-cols-[1fr_auto_auto] items-center gap-2 rounded-lg border border-transparent bg-background/60 px-2 py-2 text-xs text-foreground transition hover:border-primary/40 hover:bg-primary/5"
            >
              <div className="flex flex-col">
                <span className="truncate text-[13px] font-medium">
                  {row.name}
                </span>
                <span className="text-[11px] text-muted-foreground">
                  {row.unitPrice}
                </span>
              </div>
              <span className="text-right text-[13px] font-medium">
                {row.qty}
              </span>
              <span className="text-right text-[13px] font-semibold text-primary">
                {row.total}
              </span>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

