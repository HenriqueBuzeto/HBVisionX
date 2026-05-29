"use client";

import { Button } from "@/components/ui/button";
import { useState } from "react";

export function PdvPrescriptionModal() {
  const [open, setOpen] = useState(false);

  return (
    <>
      <Button
        size="sm"
        variant="outline"
        className="h-8 text-xs"
        onClick={() => setOpen(true)}
      >
        Receita oftalmológica
      </Button>

      {open && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 px-3 py-6 backdrop-blur-sm">
          <div className="max-h-[90vh] w-full max-w-3xl overflow-y-auto rounded-2xl border border-border/70 bg-card/95 p-4 shadow-2xl md:p-6">
            <header className="mb-3 flex items-center justify-between gap-3">
              <div>
                <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                  Receita oftalmológica
                </p>
                <h2 className="text-base font-semibold">
                  Parâmetros da prescrição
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

            <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
              <div className="space-y-2 rounded-xl border border-border/60 bg-background/60 p-3 text-xs">
                <p className="mb-1 text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                  Olho direito (OD)
                </p>
                <div className="grid grid-cols-3 gap-2">
                  <Field label="Esfera" placeholder="-1,50" />
                  <Field label="Cilindro" placeholder="-0,75" />
                  <Field label="Eixo" placeholder="90º" />
                </div>
                <div className="grid grid-cols-3 gap-2">
                  <Field label="Adição" placeholder="+2,00" />
                  <Field label="DNP" placeholder="31,5" />
                  <Field label="Altura" placeholder="18" />
                </div>
              </div>

              <div className="space-y-2 rounded-xl border border-border/60 bg-background/60 p-3 text-xs">
                <p className="mb-1 text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                  Olho esquerdo (OE)
                </p>
                <div className="grid grid-cols-3 gap-2">
                  <Field label="Esfera" placeholder="-1,25" />
                  <Field label="Cilindro" placeholder="-0,50" />
                  <Field label="Eixo" placeholder="85º" />
                </div>
                <div className="grid grid-cols-3 gap-2">
                  <Field label="Adição" placeholder="+2,00" />
                  <Field label="DNP" placeholder="31,0" />
                  <Field label="Altura" placeholder="18" />
                </div>
              </div>
            </div>

            <footer className="mt-4 flex flex-wrap items-center justify-between gap-3 text-xs text-muted-foreground">
              <span>Exemplo estático apenas para layout do PDV.</span>
              <div className="flex gap-2">
                <Button
                  size="sm"
                  variant="outline"
                  onClick={() => setOpen(false)}
                >
                  Cancelar
                </Button>
                <Button size="sm">Aplicar na OS</Button>
              </div>
            </footer>
          </div>
        </div>
      )}
    </>
  );
}

function Field({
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
        className="h-8 w-full rounded-md border border-border bg-background/80 px-2 text-[11px] text-foreground placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-primary"
      />
    </label>
  );
}

