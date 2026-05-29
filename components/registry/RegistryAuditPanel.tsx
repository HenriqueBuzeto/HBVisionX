"use client";

import type { RegistryAuditEntry } from "./registryTypes";

function formatDateTime(iso?: string) {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return "—";
  return d.toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  });
}

export function RegistryAuditPanel({
  title = "Histórico / Auditoria",
  entries
}: {
  title?: string;
  entries: RegistryAuditEntry[];
}) {
  return (
    <section className="rounded-xl border border-border/80 bg-card/70 p-5 shadow-card backdrop-blur-md">
      <header>
        <h2 className="text-sm font-semibold text-foreground">{title}</h2>
        <p className="mt-1 text-xs text-muted-foreground">
          Eventos registrados para rastreabilidade.
        </p>
      </header>

      <div className="mt-4">
        {entries.length === 0 ? (
          <p className="text-sm text-muted-foreground">Nenhum evento registrado.</p>
        ) : (
          <div className="relative space-y-3">
            <div className="pointer-events-none absolute left-[10px] top-0 h-full w-px bg-border/70" />
            {entries.map((e) => (
              <div key={e.id} className="relative pl-8">
                <div className="absolute left-[4px] top-4 h-3.5 w-3.5 rounded-full border border-black/[0.10] dark:border-white/[0.14] bg-white dark:bg-neutral-900 shadow-[0_6px_16px_rgba(15,23,42,0.10)]" />
                <div className="rounded-xl border border-border/60 bg-background/30 p-4 transition-[transform,box-shadow] duration-200 hover:-translate-y-[1px] hover:shadow-[0_10px_24px_rgba(15,23,42,0.06)]">
                  <div className="flex flex-wrap items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="text-sm font-semibold text-foreground">{e.action}</p>
                      {e.note ? (
                        <p className="mt-1 line-clamp-3 text-xs text-muted-foreground">
                          {e.note}
                        </p>
                      ) : null}
                    </div>
                    <div className="shrink-0 text-right">
                      <p className="text-xs font-medium text-muted-foreground">
                        {e.userName}
                      </p>
                      <p className="mt-1 text-xs text-muted-foreground">
                        {formatDateTime(e.date)}
                      </p>
                    </div>
                  </div>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}

