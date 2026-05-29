"use client";

import { useMemo, useState } from "react";
import { Input } from "@/components/ui/input";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import { Minus, Plus, Search, Trash2 } from "lucide-react";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import type { SaleItem } from "@/features/pdv/sale/PdvSaleContext";

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function parseMoney(raw: string) {
  const normalized = raw.replace(/[^\d,.-]/g, "").replace(/\./g, "").replace(",", ".");
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

function productCategoryFromItem(item: SaleItem) {
  switch (item.itemType) {
    case "frame":
      return { category: "Armações", side: "—" };
    case "lens":
      return { category: "Lentes", side: item.seq % 2 === 0 ? "OD" : "OE" };
    case "treatment":
      return { category: "Tratamentos", side: "—" };
    case "accessory":
      return { category: "Acessórios", side: "—" };
    case "service":
      return { category: "Serviços", side: "—" };
    default:
      return { category: "—", side: "—" };
  }
}

function thumbColor(item: SaleItem) {
  switch (item.itemType) {
    case "frame":
      return "from-amber-500/25 to-amber-500/5 ring-amber-400/20";
    case "lens":
      return "from-sky-500/25 to-sky-500/5 ring-sky-400/20";
    case "treatment":
      return "from-emerald-500/25 to-emerald-500/5 ring-emerald-400/20";
    case "accessory":
      return "from-rose-500/25 to-rose-500/5 ring-rose-400/20";
    case "service":
      return "from-amber-500/25 to-slate-500/5 ring-amber-400/20";
    default:
      return "from-white/10 to-transparent ring-white/10";
  }
}

type SaleItemsTableProps = {
  items: SaleItem[];
  highlightItemId?: string | null;
  onInc: (id: string) => void;
  onDec: (id: string) => void;
  onUpdateQty: (id: string, qty: number) => void;
  onUpdateDiscount: (id: string, discountValue: number) => void;
  onRemove: (id: string) => void;
  onRemoveAppliedDiscount: (id: string) => void;
};

export function SaleItemsTable({
  items,
  highlightItemId,
  onInc,
  onDec,
  onUpdateQty,
  onUpdateDiscount,
  onRemove,
  onRemoveAppliedDiscount
}: SaleItemsTableProps) {
  const totals = useMemo(() => computeSaleTotals(items), [items]);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [discountMode, setDiscountMode] = useState<"value" | "percent">("value");

  return (
    <section className="flex min-h-[420px] flex-col rounded-2xl bg-white shadow-sm ring-1 ring-zinc-200/80">
      <div className="flex items-center justify-between gap-3 border-b border-zinc-200/80 p-4">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Itens da venda</p>
          <p className="mt-1 text-sm font-semibold text-zinc-900">
            {items.length} item(ns) · Subtotal{" "}
            <span className="text-primary">{formatCurrency(totals.subtotal)}</span>
          </p>
        </div>
        <span className="rounded-full bg-primary/10 px-3 py-1 text-[11px] font-semibold text-primary ring-1 ring-primary/20">
          Total {formatCurrency(totals.total)}
        </span>
      </div>

      <div
        className="min-h-0 flex-1 overflow-auto"
        tabIndex={-1}
        onKeyDown={(e) => {
          if (e.key === "Delete" && selectedId) {
            e.preventDefault();
            onRemove(selectedId);
          }
        }}
      >
        <table className="w-full border-collapse">
          <thead className="sticky top-0 z-10 bg-white">
            <tr className="border-b border-zinc-200/80">
              <th className="w-[56px] px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Foto
              </th>
              <th className="px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Item
              </th>
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Categoria
              </th>
              <th className="w-[70px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Olho
              </th>
              <th className="w-[90px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Qtd
              </th>
              <th className="w-[150px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                <div className="flex items-center gap-2">
                  Desconto
                  <button
                    type="button"
                    onClick={() => setDiscountMode(discountMode === "value" ? "percent" : "value")}
                    className="inline-flex items-center rounded-md bg-zinc-100 px-2 py-0.5 text-[10px] font-semibold text-zinc-700 hover:bg-zinc-200"
                  >
                    {discountMode === "value" ? "R$" : "%"}
                  </button>
                </div>
              </th>
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Vlr un.
              </th>
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Subtotal
              </th>
              <th className="w-[64px] px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-zinc-500">
                Ação
              </th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={9} className="px-4 py-12 text-center text-sm font-medium text-zinc-500">
                  <div className="mx-auto flex max-w-md flex-col items-center gap-2">
                    <span className="grid h-10 w-10 place-items-center rounded-2xl bg-zinc-900/5 text-zinc-700 ring-1 ring-zinc-200">
                      <Search className="h-4 w-4" />
                    </span>
                    <p className="text-sm font-semibold text-zinc-800">Escaneie ou digite um produto para começar</p>
                    <p className="text-xs font-medium text-zinc-500">Pressione Enter para lançar o item.</p>
                  </div>
                </td>
              </tr>
            ) : (
              items.map((i) => {
                const cat = productCategoryFromItem(i);
                const isHighlight = highlightItemId === i.id;
                const isSelected = selectedId === i.id;
                return (
                  <motion.tr
                    key={i.id}
                    initial={isHighlight ? { opacity: 0, y: 6 } : false}
                    animate={{ opacity: 1, y: 0 }}
                    transition={{ duration: 0.16 }}
                    className={cn(
                      "border-b border-zinc-100 transition-colors hover:bg-zinc-50/50 focus-within:bg-primary/5",
                      isHighlight && "bg-primary/5",
                      isSelected && "bg-primary/10"
                    )}
                    onClick={() => setSelectedId(i.id)}
                    tabIndex={0}
                    onKeyDown={(e) => {
                      if (e.key === "Enter") {
                        e.preventDefault();
                        setSelectedId(i.id);
                      }
                      if (e.key === "Delete") {
                        e.preventDefault();
                        onRemove(i.id);
                      }
                    }}
                  >
                    <td className="px-4 py-3">
                      <motion.div
                        whileHover={{ scale: 1.03 }}
                        transition={{ duration: 0.15 }}
                        className={cn(
                          "flex h-11 w-11 items-center justify-center rounded-2xl bg-gradient-to-b ring-1",
                          thumbColor(i)
                        )}
                      />
                    </td>
                    <td className="px-2 py-3">
                      <p className="truncate text-sm font-semibold text-zinc-900">{i.description}</p>
                      <p className="mt-1 truncate text-[11px] font-semibold text-zinc-500">
                        {i.productCode}
                        {i.barcode ? ` • ${i.barcode}` : ""}
                      </p>
                    </td>
                    <td className="px-2 py-3">
                      <div className="flex flex-col gap-1">
                        <p className="text-sm font-semibold text-zinc-900">{cat.category}</p>
                        {i.discountSource ? (
                          <span className="inline-flex items-center rounded-full bg-emerald-500/10 px-2 py-0.5 text-[10px] font-semibold text-emerald-700 ring-1 ring-emerald-500/20">
                            Desconto aplicado ({i.discountSource})
                          </span>
                        ) : null}
                      </div>
                      <p className="mt-1 text-[11px] font-semibold text-zinc-500">{i.unit}</p>
                    </td>
                    <td className="px-2 py-3">
                      <span className="inline-flex rounded-full bg-zinc-900/5 px-3 py-1 text-[11px] font-semibold text-zinc-700 ring-1 ring-zinc-200">
                        {cat.side}
                      </span>
                    </td>
                    <td className="px-2 py-3">
                      <div className="flex items-center gap-2">
                        <button
                          type="button"
                          className="grid h-9 w-9 place-items-center rounded-2xl border border-zinc-200 text-zinc-800 hover:bg-zinc-50"
                          onClick={() => onDec(i.id)}
                        >
                          <Minus className="h-4 w-4" />
                        </button>
                        <Input
                          value={String(i.qty)}
                          onChange={(e) => {
                            const n = Math.max(1, parseInt(e.target.value.replace(/\D/g, ""), 10) || 1);
                            onUpdateQty(i.id, n);
                          }}
                          onFocus={() => setSelectedId(i.id)}
                          onKeyDown={(e) => {
                            if (e.key === "Enter") {
                              e.preventDefault();
                              (e.currentTarget as HTMLInputElement).blur();
                            }
                          }}
                          className="h-9 w-[66px] rounded-2xl text-center font-semibold focus-visible:ring-orange-500/30 focus-visible:border-orange-400/40"
                        />
                        <button
                          type="button"
                          className="grid h-9 w-9 place-items-center rounded-2xl border border-zinc-200 text-zinc-800 hover:bg-zinc-50"
                          onClick={() => onInc(i.id)}
                        >
                          <Plus className="h-4 w-4" />
                        </button>
                      </div>
                    </td>
                    <td className="px-2 py-3">
                      <div className="flex items-center gap-2">
                        <Input
                          value={discountMode === "value"
                            ? String(i.discountValue).replace(".", ",")
                            : String(i.discountPercent).replace(".", ",")
                          }
                          onChange={(e) => {
                            const value = parseMoney(e.target.value);
                            if (discountMode === "value") {
                              onUpdateDiscount(i.id, value);
                            } else {
                              // Quando em modo percentual, calcula o valor em reais baseado no percentual
                              const gross = i.qty * i.unitPrice;
                              const discountValue = (gross * value) / 100;
                              onUpdateDiscount(i.id, discountValue);
                            }
                          }}
                          className="h-9 rounded-2xl text-center font-semibold"
                        />
                        {i.discountSource ? (
                          <button
                            type="button"
                            className="grid h-9 w-9 place-items-center rounded-2xl border border-zinc-200 text-zinc-700 hover:bg-rose-50 hover:text-rose-700"
                            onClick={() => onRemoveAppliedDiscount(i.id)}
                            aria-label="Remover desconto aplicado"
                            title="Remover desconto aplicado"
                          >
                            <Trash2 className="h-3 w-3" />
                          </button>
                        ) : null}
                      </div>
                    </td>
                    <td className="px-2 py-3">
                      <span className="text-sm font-semibold text-zinc-900">{formatCurrency(i.unitPrice)}</span>
                    </td>
                    <td className="px-2 py-3">
                      {(() => {
                        const line = computeSaleLine(i);
                        return <span className="text-sm font-semibold text-primary">{formatCurrency(line.total)}</span>;
                      })()}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <button
                        type="button"
                        className="grid h-10 w-10 place-items-center rounded-2xl border border-zinc-200 text-zinc-700 hover:bg-rose-50 hover:text-rose-700"
                        onClick={() => onRemove(i.id)}
                        aria-label="Remover item"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </td>
                  </motion.tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}
