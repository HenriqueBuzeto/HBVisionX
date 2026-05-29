"use client";

import { Button } from "@/components/ui/button";
import { usePdvSale } from "@/features/pdv/sale/PdvSaleContext";
import { ChevronDown, ExternalLink, Hash, Search, Send, Trash2 } from "lucide-react";
import { useEffect, useRef, useState } from "react";

export function ProductEntryBar() {
  const { state, setState, actions } = usePdvSale();
  const [value, setValue] = useState("");
  const [open, setOpen] = useState(false);
  const inputRef = useRef<HTMLInputElement | null>(null);
  const wrapperRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  useEffect(() => {
    const onMouseDown = (e: MouseEvent) => {
      const el = wrapperRef.current;
      if (!el) return;
      if (!el.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener("mousedown", onMouseDown);
    return () => document.removeEventListener("mousedown", onMouseDown);
  }, []);

  const submit = () => {
    actions.addItemByQuery(value);
    setValue("");
    inputRef.current?.focus();
  };

  return (
    <section
      ref={wrapperRef}
      className="rounded-xl border border-border/60 bg-white p-4 shadow-sm md:p-5"
    >
      <div className="flex flex-col gap-3 md:flex-row md:items-end">
        <div className="flex-1">
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Lançamento de produto
          </p>

          <div className="relative mt-1">
            <input
              ref={inputRef}
              value={value}
              onChange={(e) => setValue(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === "Enter") submit();
              }}
              placeholder="Digite ou bipa o código de barras, código interno, referência ou descrição do produto"
              className="h-12 w-full rounded-full border-2 border-transparent bg-muted/60 px-5 pr-24 text-sm text-foreground shadow-inner placeholder:text-muted-foreground transition-colors hover:border-border/70 hover:bg-background focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
            />

            <div className="absolute right-2 top-1/2 flex -translate-y-1/2 items-center gap-1">
              <button
                type="button"
                className="grid h-9 w-9 place-items-center rounded-full bg-primary text-primary-foreground shadow-sm transition hover:opacity-95"
                onClick={submit}
                aria-label="Lançar produto"
              >
                <Search className="h-4 w-4" />
              </button>

              <div className="relative">
                <button
                  type="button"
                  className="grid h-9 w-9 place-items-center rounded-full border border-border bg-background text-foreground shadow-sm transition hover:bg-muted/50"
                  onClick={() => setOpen((v) => !v)}
                  aria-label="Opções do balcão"
                >
                  <ChevronDown
                    className={[
                      "h-4 w-4 transition-transform",
                      open ? "rotate-180" : ""
                    ].join(" ")}
                  />
                </button>

                {open ? (
                  <div className="absolute right-0 top-11 z-50 w-[360px] overflow-hidden rounded-2xl border border-border bg-background shadow-lg">
                    <div className="border-b border-border/60 bg-gradient-to-b from-background to-background/60 px-4 py-3">
                      <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                        Opções do balcão
                      </p>
                      <p className="text-sm font-semibold text-foreground">Cesta / Operação</p>
                    </div>

                    <div className="px-4 py-3">
                      <div className="grid grid-cols-2 gap-3">
                        <div className="rounded-xl border border-border/60 bg-background p-3">
                          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                            Status
                          </p>
                          <p className="mt-1 text-sm font-semibold text-foreground">
                            {state.basket.status === "sent"
                              ? "Enviada p/ NFC-e"
                              : state.basket.status === "loaded_from_draft"
                                ? "Carregada"
                                : "Rascunho"}
                          </p>
                        </div>

                        <div className="rounded-xl border border-border/60 bg-background p-3">
                          <div className="flex items-center justify-between">
                            <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                              Nº cesta
                            </p>
                            <Hash className="h-4 w-4 text-muted-foreground" />
                          </div>

                          <input
                            inputMode="numeric"
                            value={state.basket.number ?? ""}
                            onChange={(e) => {
                              const raw = e.target.value;
                              const next = raw === "" ? undefined : Number.parseInt(raw, 10);
                              setState((prev) => ({
                                ...prev,
                                basket: {
                                  ...prev.basket,
                                  number: Number.isFinite(next as number) ? (next as number) : undefined
                                }
                              }));
                            }}
                            placeholder="—"
                            className="mt-2 h-9 w-full rounded-lg border border-border bg-background px-3 text-sm text-foreground outline-none ring-primary/20 focus:ring-2"
                          />
                          <p className="mt-1 text-[11px] text-muted-foreground">
                            Usado para identificação interna do balcão.
                          </p>
                        </div>
                      </div>

                      <div className="mt-3 grid grid-cols-2 gap-2">
                        <Button
                          className="h-10"
                          onClick={() => {
                            setOpen(false);
                            actions.saveBasketDraft();
                          }}
                        >
                          Salvar cesta
                        </Button>

                        <Button
                          variant="outline"
                          className="h-10"
                          onClick={() => {
                            setOpen(false);
                            actions.saveBasketDraft();
                            window.alert("Fluxo NFC-e desativado. Finalize a venda pelo PDV.");
                          }}
                        >
                          <span className="mr-2 inline-flex items-center">
                            <Send className="h-4 w-4" />
                          </span>
                          Enviar p/ NFC-e
                        </Button>

                        <Button
                          variant="outline"
                          className="h-10"
                          onClick={() => {
                            setOpen(false);
                            setState((prev) => ({
                              ...prev,
                              items: [],
                              basket: { status: "draft" }
                            }));
                            inputRef.current?.focus();
                          }}
                        >
                          <span className="mr-2 inline-flex items-center">
                            <Trash2 className="h-4 w-4" />
                          </span>
                          Nova cesta
                        </Button>

                        <Button
                          variant="outline"
                          className="h-10"
                          onClick={() => {
                            setOpen(false);
                            window.alert("Fluxo NFC-e desativado.");
                          }}
                        >
                          <span className="mr-2 inline-flex items-center">
                            <ExternalLink className="h-4 w-4" />
                          </span>
                          Ver cestas
                        </Button>
                      </div>
                    </div>
                  </div>
                ) : null}
              </div>
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2 md:pb-[1px]">
          <Button className="h-12 rounded-full px-6" onClick={submit}>
            Lançar
          </Button>
          <Button
            variant="outline"
            className="h-12 rounded-full px-5"
            onClick={() => {
              setValue("");
              inputRef.current?.focus();
            }}
          >
            Limpar
          </Button>
        </div>
      </div>

      <div className="mt-3 flex flex-wrap gap-2 text-[11px] text-muted-foreground">
        <span className="rounded-full border border-border bg-background px-2 py-1">
          F3: focar busca
        </span>
        <span className="rounded-full border border-border bg-background px-2 py-1">
          Enter: lançar item
        </span>
        <span className="rounded-full border border-border bg-background px-2 py-1">
          Dica: leitor de código de barras funciona direto no campo
        </span>
      </div>
    </section>
  );
}

