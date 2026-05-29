"use client";

export function PDVShortcutsFooter() {
  return (
    <footer className="mt-4 flex items-center justify-between rounded-xl border border-dashed border-border/70 bg-white px-4 py-2 text-[11px] text-muted-foreground md:px-6">
      <span className="font-semibold uppercase tracking-wide text-muted-foreground">
        Atalhos do PDV
      </span>
      <div className="flex flex-wrap items-center gap-2">
        <Shortcut label="F2" description="Selecionar cliente" />
        <Shortcut label="F3" description="Buscar produto" />
        <Shortcut label="F4" description="Aplicar desconto" />
        <Shortcut label="F8" description="Finalizar venda" />
      </div>
    </footer>
  );
}

function Shortcut({ label, description }: { label: string; description: string }) {
  return (
    <div className="flex items-center gap-1 rounded-full border border-border bg-background px-2 py-1">
      <span className="rounded bg-muted px-1.5 py-0.5 text-[10px] font-semibold text-foreground">
        {label}
      </span>
      <span className="text-[11px]">{description}</span>
    </div>
  );
}

