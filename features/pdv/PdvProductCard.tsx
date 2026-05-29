"use client";

type PdvProductCardProps = {
  name?: string;
  code?: string;
  price?: string;
};

export function PdvProductCard({
  name = "Selecione um produto",
  code = "—",
  price = "R$ 0,00"
}: PdvProductCardProps) {
  return (
    <div className="flex items-center justify-between rounded-xl border border-border/70 bg-card/90 px-4 py-3 text-sm shadow-sm">
      <div className="flex flex-col">
        <span className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
          Produto atual
        </span>
        <span className="text-sm font-semibold text-foreground">{name}</span>
        <span className="text-xs text-muted-foreground">Cód. {code}</span>
      </div>
      <span className="text-base font-semibold text-primary">{price}</span>
    </div>
  );
}

