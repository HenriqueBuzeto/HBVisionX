"use client";

import { Button } from "@/components/ui/button";

type Product = {
  id: number;
  name: string;
  category: string;
  price: string;
};

const MOCK_PRODUCTS: Product[] = [
  {
    id: 1,
    name: "Armação acetato premium",
    category: "Armações",
    price: "R$ 420,00"
  },
  {
    id: 2,
    name: "Lente multifocal digital",
    category: "Lentes",
    price: "R$ 890,00"
  },
  {
    id: 3,
    name: "Tratamento antirreflexo HD",
    category: "Tratamentos",
    price: "R$ 180,00"
  },
  {
    id: 4,
    name: "Estojo luxo em couro",
    category: "Acessórios",
    price: "R$ 95,00"
  }
];

export function ProductGrid() {
  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
        <div className="flex flex-wrap gap-2">
          <TagButton label="Armação" />
          <TagButton label="Lentes" />
          <TagButton label="Tratamentos" />
          <TagButton label="Acessórios" />
        </div>
        <span className="text-[11px] text-muted-foreground">
          Exemplo estático para composição do layout.
        </span>
      </div>

      <div className="grid grid-cols-2 gap-3 md:grid-cols-3">
        {MOCK_PRODUCTS.map((product) => (
          <article
            key={product.id}
            className="group flex flex-col justify-between rounded-2xl border border-border/70 bg-card/95 p-3 text-xs shadow-sm transition hover:-translate-y-[1px] hover:border-primary/60 hover:shadow-md"
          >
            <div>
              <div className="mb-2 h-16 rounded-xl bg-gradient-to-br from-slate-100 via-slate-50 to-slate-200 dark:from-slate-800 dark:via-slate-900 dark:to-slate-800" />
              <p className="text-[11px] font-medium uppercase tracking-wide text-muted-foreground">
                {product.category}
              </p>
              <h3 className="mt-1 text-sm font-semibold text-foreground">
                {product.name}
              </h3>
            </div>
            <div className="mt-3 flex items-center justify-between">
              <span className="text-sm font-semibold text-primary">
                {product.price}
              </span>
              <Button size="sm" className="h-8 px-3 text-xs">
                Adicionar
              </Button>
            </div>
          </article>
        ))}
      </div>
    </div>
  );
}

function TagButton({ label }: { label: string }) {
  return (
    <button className="rounded-full border border-border bg-background/80 px-3 py-1 text-[11px] text-muted-foreground transition hover:border-primary/60 hover:bg-primary/5 hover:text-primary">
      {label}
    </button>
  );
}

