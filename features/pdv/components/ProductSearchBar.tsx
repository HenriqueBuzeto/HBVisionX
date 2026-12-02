"use client";

import { useEffect, useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ChevronDown, FileText, Search } from "lucide-react";
import type { BasketDraft } from "@/features/pdv/sale/PdvSaleContext";

export type ProductSearchRow = {
  id: string;
  code: string;
  barcode?: string;
  name: string;
  sku?: string;
  price: number;
  unit?: string;
};

type ProductSearchBarProps = {
  value: string;
  onChange: (v: string) => void;
  onSubmit: () => void;
  inputRef: React.RefObject<HTMLInputElement | null>;
  onOpenProductSearch: () => void;
  onSelectProduct: (row: ProductSearchRow) => void;
  fetchProductRows: (q: string) => Promise<ProductSearchRow[]>;
  disabled?: boolean;
  /** NFC-e: exibe dropdown para carregar cesta do balcão */
  drafts?: BasketDraft[];
  onLoadDraft?: (id: string) => void;
  /** NFC-e: exibe botão para ver últimos cupons */
  issuedCount?: number;
  onOpenCupons?: () => void;
};

export function ProductSearchBar({
  value,
  onChange,
  onSubmit,
  inputRef,
  onOpenProductSearch,
  onSelectProduct,
  fetchProductRows,
  disabled = false,
  drafts = [],
  onLoadDraft,
  issuedCount = 0,
  onOpenCupons
}: ProductSearchBarProps) {
  const [cestasOpen, setCestasOpen] = useState(false);
  const cestasRef = useRef<HTMLDivElement>(null);
  const wrapRef = useRef<HTMLDivElement>(null);

  const [suggestionsOpen, setSuggestionsOpen] = useState(false);
  const [suggestions, setSuggestions] = useState<ProductSearchRow[]>([]);
  const [suggestionsLoading, setSuggestionsLoading] = useState(false);
  const [activeIdx, setActiveIdx] = useState(0);

  useEffect(() => {
    if (!suggestionsOpen) return;
    const onDown = (e: MouseEvent) => {
      if (!wrapRef.current) return;
      if (wrapRef.current.contains(e.target as Node)) return;
      setSuggestionsOpen(false);
    };
    document.addEventListener("mousedown", onDown);
    return () => document.removeEventListener("mousedown", onDown);
  }, [suggestionsOpen]);

  useEffect(() => {
    const q = value.trim();
    if (!q) {
      setSuggestions([]);
      setSuggestionsOpen(false);
      setSuggestionsLoading(false);
      return;
    }

    let alive = true;
    setSuggestionsLoading(true);
    const t = window.setTimeout(() => {
      fetchProductRows(q)
        .then((rows) => {
          if (!alive) return;
          setSuggestions(rows);
          setActiveIdx(0);
          setSuggestionsOpen(rows.length > 0);
        })
        .catch(() => {
          if (!alive) return;
          setSuggestions([]);
          setSuggestionsOpen(false);
        })
        .finally(() => {
          if (!alive) return;
          setSuggestionsLoading(false);
        });
    }, 180);

    return () => {
      alive = false;
      window.clearTimeout(t);
    };
  }, [fetchProductRows, value]);

  return (
    <section className="rounded-2xl bg-white p-4 shadow-sm ring-1 ring-zinc-200/80">
      <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
        <div className="relative flex-1" ref={wrapRef}>
          <Input
            autoFocus
            ref={inputRef}
            value={value}
            onChange={(e) => onChange(e.target.value)}
            disabled={disabled}
            placeholder="Escaneie ou digite o produto (código, nome ou código de barras)"
            className="h-14 rounded-2xl pr-16 text-base font-medium shadow-[inset_0_1px_2px_rgba(0,0,0,0.06)] focus-visible:ring-orange-500/30 focus-visible:border-orange-400/40"
            onKeyDown={(e) => {
              if (e.key === "ArrowDown" && suggestionsOpen) {
                e.preventDefault();
                setActiveIdx((v) => Math.min(suggestions.length - 1, v + 1));
                return;
              }
              if (e.key === "ArrowUp" && suggestionsOpen) {
                e.preventDefault();
                setActiveIdx((v) => Math.max(0, v - 1));
                return;
              }
              if (e.key === "Enter") {
                if (suggestionsOpen) {
                  const row = suggestions[activeIdx];
                  if (row) {
                    e.preventDefault();
                    onSelectProduct(row);
                    setSuggestionsOpen(false);
                    onChange("");
                    return;
                  }
                }

                e.preventDefault();
                onSubmit();
              }
            }}
            onFocus={() => {
              if (suggestions.length > 0) setSuggestionsOpen(true);
            }}
          />
          <button
            type="button"
            onClick={onSubmit}
            disabled={disabled}
            className="absolute right-2 top-1/2 grid h-11 w-11 -translate-y-1/2 place-items-center rounded-full bg-primary text-primary-foreground shadow-sm hover:bg-primary/90"
            aria-label="Lançar"
          >
            <Search className="h-4 w-4" />
          </button>

          {suggestionsOpen ? (
            <div className="absolute left-0 right-0 top-full z-30 mt-2 overflow-hidden rounded-2xl border border-zinc-200 bg-white shadow-lg">
              {suggestionsLoading ? (
                <div className="px-4 py-3 text-sm font-semibold text-zinc-500">Buscando...</div>
              ) : suggestions.length === 0 ? (
                <div className="px-4 py-3 text-sm font-semibold text-zinc-500">Nenhum resultado</div>
              ) : (
                <div className="max-h-72 overflow-auto">
                  {suggestions.map((r, idx) => (
                    <button
                      key={r.id}
                      type="button"
                      className={`flex w-full items-start justify-between gap-3 px-4 py-3 text-left transition ${
                        idx === activeIdx ? "bg-amber-50" : "hover:bg-zinc-50"
                      }`}
                      onMouseEnter={() => setActiveIdx(idx)}
                      onClick={() => {
                        onSelectProduct(r);
                        setSuggestionsOpen(false);
                        onChange("");
                        inputRef.current?.focus();
                      }}
                    >
                      <span className="min-w-0">
                        <span className="block truncate text-sm font-semibold text-zinc-900">{r.name}</span>
                        <span className="mt-0.5 block truncate text-xs text-zinc-500">
                          {r.barcode ? `Barras: ${r.barcode}` : "Sem código de barras"}
                          {r.sku ? ` · SKU: ${r.sku}` : ""}
                          {r.code ? ` · Cód: ${r.code}` : ""}
                        </span>
                      </span>
                      <span className="shrink-0 text-sm font-semibold tabular-nums text-zinc-900">
                        {r.price.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                      </span>
                    </button>
                  ))}

                  <button
                    type="button"
                    className="flex w-full items-center justify-between gap-3 border-t border-zinc-200 px-4 py-3 text-left text-sm font-semibold text-zinc-700 hover:bg-zinc-50"
                    onClick={() => {
                      setSuggestionsOpen(false);
                      onOpenProductSearch();
                    }}
                  >
                    <span>Ver todos os resultados</span>
                    <span className="text-xs text-zinc-500">Enter para lançar · Clique para selecionar</span>
                  </button>
                </div>
              )}
            </div>
          ) : null}
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onOpenProductSearch} type="button" disabled={disabled}>
            Buscar produtos
          </Button>
          {onOpenCupons ? (
            <Button
              variant="outline"
              className="h-11 rounded-2xl"
              onClick={onOpenCupons}
              type="button"
              disabled={disabled}
            >
              <FileText className="mr-2 h-4 w-4" />
              Cupons {issuedCount > 0 ? `(${issuedCount})` : ""}
            </Button>
          ) : null}
          {onLoadDraft && drafts.length > 0 ? (
            <div className="relative" ref={cestasRef}>
              <Button
                variant="outline"
                className="h-11 rounded-2xl"
                onClick={() => setCestasOpen((o) => !o)}
                type="button"
                disabled={disabled}
              >
                <ChevronDown className="mr-2 h-4 w-4" />
                Carregar cesta ({drafts.length})
              </Button>
              {cestasOpen ? (
                <>
                  <div
                    className="fixed inset-0 z-10"
                    aria-hidden
                    onClick={() => setCestasOpen(false)}
                  />
                  <div className="absolute left-0 top-full z-20 mt-2 max-h-56 w-72 overflow-auto rounded-xl border border-border bg-white py-2 shadow-lg">
                    {drafts.map((d) => (
                      <button
                        key={d.id}
                        type="button"
                        className="flex w-full flex-col items-start gap-1 px-4 py-3 text-left text-sm hover:bg-muted/60"
                        onClick={() => {
                          onLoadDraft(d.id);
                          setCestasOpen(false);
                        }}
                      >
                        <span className="font-semibold text-foreground">Balcão #{d.number}</span>
                        <span className="text-[11px] text-muted-foreground">
                          {d.items.length} itens · {d.context.customer.name}
                        </span>
                      </button>
                    ))}
                  </div>
                </>
              ) : null}
            </div>
          ) : null}

          <div className="h-7 w-px bg-zinc-200/80" aria-hidden />

          <Button className="h-11 rounded-2xl bg-primary text-primary-foreground hover:bg-primary/90" onClick={onSubmit} type="button" disabled={disabled}>
            Lançar
          </Button>
          <Button
            variant="outline"
            className="h-11 rounded-2xl border-rose-200 text-rose-700 hover:bg-rose-50 hover:text-rose-800"
            onClick={() => {
              const ok = window.confirm("Deseja limpar o campo de busca?");
              if (!ok) return;
              onChange("");
              inputRef.current?.focus();
            }}
            type="button"
            disabled={disabled}
          >
            Limpar
          </Button>
        </div>
      </div>
    </section>
  );
}
