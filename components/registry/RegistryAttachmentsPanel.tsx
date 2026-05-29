"use client";

import type { RegistryAttachment } from "./registryTypes";
import { Button } from "@/components/ui/button";

export function RegistryAttachmentsPanel({
  title = "Anexos / Documentos",
  attachments,
  onUpload,
  accept
}: {
  title?: string;
  attachments: RegistryAttachment[];
  onUpload?: (file: File) => void;
  accept?: string;
}) {
  return (
    <section className="rounded-xl border border-border/80 bg-card/70 p-5 shadow-card backdrop-blur-md">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h2 className="text-sm font-semibold text-foreground">{title}</h2>
          <p className="mt-1 text-xs text-muted-foreground">
            Uploads e documentos vinculados ao registro.
          </p>
        </div>
        {onUpload ? (
          <label className="inline-flex cursor-pointer items-center justify-center rounded-xl border border-border bg-background px-3 py-2 text-xs font-medium text-foreground hover:bg-muted/40 transition-colors">
            Selecionar arquivo
            <input
              className="hidden"
              type="file"
              accept={accept}
              onChange={(e) => {
                const file = e.target.files?.[0];
                if (!file) return;
                onUpload(file);
              }}
            />
          </label>
        ) : null}
      </div>

      <div className="mt-4 space-y-2">
        {attachments.length === 0 ? (
          <p className="text-sm text-muted-foreground">Nenhum anexo.</p>
        ) : (
          attachments.map((a) => (
            <div
              key={a.id}
              className="flex flex-col gap-1 rounded-lg border border-border/60 bg-background/30 p-3 sm:flex-row sm:items-center sm:justify-between"
            >
              <div className="min-w-0">
                <p className="truncate text-sm font-medium text-foreground">{a.name}</p>
                {a.createdAt ? (
                  <p className="text-xs text-muted-foreground">
                    {new Date(a.createdAt).toLocaleString("pt-BR")}
                  </p>
                ) : null}
              </div>
              {a.url ? (
                <a
                  href={a.url}
                  target="_blank"
                  rel="noreferrer"
                  className="text-xs font-medium text-primary hover:underline"
                >
                  Abrir
                </a>
              ) : (
                <span className="text-xs text-muted-foreground">—</span>
              )}
            </div>
          ))
        )}
      </div>
    </section>
  );
}

