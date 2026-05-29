"use client";

import type { ReactNode } from "react";

export function RegistryNotesPanel({
  title = "Observações internas",
  value,
  onChange,
  placeholder,
  footer
}: {
  title?: string;
  value?: string;
  onChange?: (next: string) => void;
  placeholder?: string;
  footer?: ReactNode;
}) {
  const isReadOnly = !onChange;

  return (
    <section className="rounded-xl border border-border/80 bg-card/70 p-5 shadow-card backdrop-blur-md">
      <header>
        <h2 className="text-sm font-semibold text-foreground">{title}</h2>
        <p className="mt-1 text-xs text-muted-foreground">
          Notas para rastreabilidade e histórico operacional.
        </p>
      </header>

      {isReadOnly ? (
        <div className="mt-4 rounded-lg border border-border/60 bg-background/30 p-3 text-sm text-foreground whitespace-pre-wrap">
          {value?.trim() ? value : "—"}
        </div>
      ) : (
        <div className="mt-4">
          <textarea
            value={value ?? ""}
            onChange={(e) => onChange(e.target.value)}
            placeholder={placeholder ?? "Digite as observações..."}
            rows={6}
            className="w-full resize-none rounded-lg border border-border/60 bg-background px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
          />
        </div>
      )}

      {footer ? <div className="mt-4">{footer}</div> : null}
    </section>
  );
}

