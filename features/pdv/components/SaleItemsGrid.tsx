"use client";

import { Button } from "@/components/ui/button";
import { usePdvSale, type SaleItem } from "@/features/pdv/sale/PdvSaleContext";
import { cn } from "@/utils/cn";
import { safeGetJSON, safeSetJSON } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import { MessageSquareText, Trash2 } from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";

type ColumnKey =
  | "code"
  | "barcode"
  | "description"
  | "qty"
  | "unitPrice"
  | "discount"
  | "total"
  | "actions";

type ColumnDef = {
  key: ColumnKey;
  label: string;
  defaultWidth: number;
  minWidth: number;
  align?: "left" | "right";
};

const COLUMNS: ColumnDef[] = [
  { key: "code", label: "Código", defaultWidth: 90, minWidth: 72, align: "left" },
  { key: "barcode", label: "Barras", defaultWidth: 130, minWidth: 60, align: "left" },
  { key: "description", label: "Nome", defaultWidth: 520, minWidth: 180, align: "left" },
  { key: "qty", label: "Qtd", defaultWidth: 130, minWidth: 70, align: "left" },
  { key: "unitPrice", label: "Vlr un.", defaultWidth: 120, minWidth: 80, align: "left" },
  { key: "discount", label: "Desconto", defaultWidth: 140, minWidth: 90, align: "left" },
  { key: "total", label: "Total", defaultWidth: 120, minWidth: 90, align: "left" },
  { key: "actions", label: "", defaultWidth: 76, minWidth: 60, align: "left" }
];

const STORAGE_KEY = storageKeys.pdvSaleGridColumns;

export function SaleItemsGrid() {
  const { state, actions } = usePdvSale();
  const [noteItem, setNoteItem] = useState<SaleItem | null>(null);

  const totals = useMemo(() => computeSaleTotals(state.items), [state.items]);
  const headerRef = useRef<HTMLDivElement | null>(null);
  const { gridTemplateColumns, widths, startResize } = useResizableColumns(
    COLUMNS,
    headerRef
  );

  return (
    <section className="flex h-full flex-col rounded-xl border border-border/60 bg-white shadow-sm">
      <header className="flex items-center justify-between gap-3 border-b border-border/60 p-4 md:p-5">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Itens da venda
          </p>
          <h2 className="text-sm font-semibold text-foreground">
            {state.items.length} itens · Subtotal{" "}
            <span className="text-primary">{formatCurrency(totals.subtotal)}</span>
          </h2>
        </div>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={actions.clearItems}>
            Limpar venda
          </Button>
        </div>
      </header>

      {/* Área scrollável (mantém a grid dentro da box) */}
      <div className="min-h-0 flex-1 overflow-auto">
        <div
          className="sticky top-0 z-10 relative grid select-none gap-2 border-b border-border/60 bg-muted/40 px-4 py-2 text-[11px] font-semibold uppercase tracking-wide text-muted-foreground md:px-5"
          ref={headerRef}
          style={{ gridTemplateColumns, minWidth: totalWidthPx(widths, COLUMNS) }}
        >
          {COLUMNS.map((col, idx) => (
            <div
              key={col.key}
              className={cn(
                "relative overflow-hidden text-ellipsis whitespace-nowrap",
                col.align === "right" ? "text-right" : "text-left"
              )}
              title={col.label}
            >
              <span>{col.label}</span>

              {/* Handle de resize entre colunas */}
              {idx < COLUMNS.length - 1 ? (
                <div
                  role="separator"
                  aria-label={`Redimensionar coluna ${col.label}`}
                  className="absolute -right-2 top-0 h-full w-4 cursor-col-resize touch-none"
                  onPointerDown={(e) => startResize(e, col.key)}
                >
                  <div className="mx-auto h-full w-px bg-border/70 opacity-70" />
                </div>
              ) : null}
            </div>
          ))}
        </div>

        <div className="px-2 py-2 md:px-3">
        {state.items.length === 0 ? (
          <div className="flex h-full items-center justify-center px-6 py-10 text-center text-sm text-muted-foreground">
            Nenhum item lançado. Use o campo de lançamento para bipar/digitar um produto.
          </div>
        ) : (
          <div className="space-y-2">
            {state.items.map((item) => (
              <Row
                key={item.id}
                item={item}
                gridTemplateColumns={gridTemplateColumns}
                onChange={(patch) => actions.updateItem(item.id, patch)}
                onRemove={() => actions.removeItem(item.id)}
                onNote={() => setNoteItem(item)}
              />
            ))}
          </div>
        )}
        </div>
      </div>

      <footer className="border-t border-border/60 bg-card p-4 text-xs text-muted-foreground md:p-5">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <span>
            Desconto total:{" "}
            <span className="font-semibold text-foreground">
              {formatCurrency(totals.discountTotal)}
            </span>
          </span>
          <span>
            Total:{" "}
            <span className="text-sm font-semibold text-primary">
              {formatCurrency(totals.total)}
            </span>
          </span>
        </div>
      </footer>

      {noteItem ? (
        <NoteModal
          item={noteItem}
          onClose={() => setNoteItem(null)}
          onSave={(note) => actions.updateItem(noteItem.id, { note })}
        />
      ) : null}
    </section>
  );
}

function Row({
  item,
  gridTemplateColumns,
  onChange,
  onRemove,
  onNote
}: {
  item: SaleItem;
  gridTemplateColumns: string;
  onChange: (patch: Partial<SaleItem>) => void;
  onRemove: () => void;
  onNote: () => void;
}) {
  const line = computeSaleLine(item);

  return (
    <div
      className="grid items-center gap-2 rounded-xl border border-border/60 bg-white px-3 py-2 shadow-sm"
      style={{ gridTemplateColumns }}
    >
      <span className="text-xs font-medium text-foreground">{item.productCode}</span>
      <span className="truncate text-xs text-muted-foreground">{item.barcode}</span>
      <div className="min-w-0">
        <p className="truncate text-sm font-medium text-foreground">{item.description}</p>
        {item.note ? (
          <p className="truncate text-[11px] text-muted-foreground">{item.note}</p>
        ) : null}
      </div>

      <div className="flex items-center justify-end gap-2">
        <button
          type="button"
          className="h-7 w-7 rounded-full border border-border bg-background text-xs text-foreground transition hover:border-primary hover:text-primary"
          onClick={() => onChange({ qty: Math.max(1, item.qty - 1) })}
        >
          -
        </button>
        <input
          value={String(item.qty)}
          onChange={(e) => onChange({ qty: clampInt(e.target.value, 1, 999) })}
          className="h-8 w-12 rounded-lg border border-border bg-background px-2 text-right text-xs font-semibold text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
        />
        <button
          type="button"
          className="h-7 w-7 rounded-full border border-border bg-background text-xs text-foreground transition hover:border-primary hover:text-primary"
          onClick={() => onChange({ qty: Math.min(999, item.qty + 1) })}
        >
          +
        </button>
      </div>

      <MoneyInput value={item.unitPrice} onChange={(v) => onChange({ unitPrice: v })} />
      <MoneyInput value={item.discountValue} onChange={(v) => onChange({ discountValue: v })} />
      <div className="text-right text-xs font-semibold text-foreground">
        {formatCurrency(line.total)}
      </div>

      <div className="flex items-center justify-end gap-1">
        <button
          type="button"
          className={cn(
            "flex h-8 w-8 items-center justify-center rounded-lg border border-border bg-background text-muted-foreground transition hover:border-primary/60 hover:text-primary"
          )}
          onClick={onNote}
          aria-label="Observação"
        >
          <MessageSquareText className="h-4 w-4" />
        </button>
        <button
          type="button"
          className="flex h-8 w-8 items-center justify-center rounded-lg border border-border bg-background text-muted-foreground transition hover:border-rose-300 hover:bg-rose-50 hover:text-rose-700"
          onClick={onRemove}
          aria-label="Remover item"
        >
          <Trash2 className="h-4 w-4" />
        </button>
      </div>

      <div className="col-span-full -mt-1 flex items-center justify-between text-[11px] text-muted-foreground">
        <span>Subtotal: {formatCurrency(line.subtotal)}</span>
        <span>Desc.: {formatCurrency(line.discount)}</span>
      </div>
    </div>
  );
}

function useResizableColumns(
  columns: ColumnDef[],
  headerRef: React.RefObject<HTMLDivElement | null>
) {
  const [widths, setWidths] = useState<Record<ColumnKey, number>>(() => {
    const stored = safeGetJSON<Record<ColumnKey, number>>(STORAGE_KEY);
    if (stored) return stored;
    // fallback inicial (será ajustado no effect para caber na box)
    return Object.fromEntries(columns.map((c) => [c.key, c.defaultWidth])) as Record<
      ColumnKey,
      number
    >;
  });

  useEffect(() => {
    const el = headerRef.current;
    if (!el) return;

    const gapPx = 8; // gap-2
    const colsCount = columns.length;
    const totalGaps = (colsCount - 1) * gapPx;

    const fit = () => {
      const available = Math.max(0, el.clientWidth - totalGaps);

      const minMap = Object.fromEntries(columns.map((c) => [c.key, c.minWidth])) as Record<
        ColumnKey,
        number
      >;

      // ponto de partida: larguras atuais (ou default), mas nunca abaixo do mínimo
      const current = Object.fromEntries(
        columns.map((c) => [
          c.key,
          Math.max(c.minWidth, widths[c.key] ?? c.defaultWidth)
        ])
      ) as Record<ColumnKey, number>;

      const minTotal = Object.values(minMap).reduce((a, b) => a + b, 0);
      if (available <= minTotal) {
        setWidths(minMap);
        return;
      }

      const total = Object.values(current).reduce((a, b) => a + b, 0);

      // colunas flexíveis para expandir/encolher (prioridade em descrição)
      const flexOrder: Array<{ key: ColumnKey; weight: number }> = [
        { key: "description", weight: 6 },
        { key: "barcode", weight: 2 },
        { key: "code", weight: 1 },
        { key: "qty", weight: 1 },
        { key: "unitPrice", weight: 1 },
        { key: "discount", weight: 1 },
        { key: "total", weight: 1 }
      ];

      // Se estiver maior que o espaço, reduz proporcionalmente nas flexíveis até caber
      if (total > available) {
        let overflow = total - available;
        const next = { ...current };

        const reducibleTotal = flexOrder.reduce((acc, f) => {
          const reducible = Math.max(0, next[f.key] - minMap[f.key]);
          return acc + reducible;
        }, 0);

        if (reducibleTotal <= 0) {
          setWidths(minMap);
          return;
        }

        for (const f of flexOrder) {
          const reducible = Math.max(0, next[f.key] - minMap[f.key]);
          if (reducible === 0) continue;
          const cut = Math.min(reducible, Math.ceil((overflow * reducible) / reducibleTotal));
          next[f.key] = next[f.key] - cut;
          overflow -= cut;
          if (overflow <= 0) break;
        }

        setWidths(next);
        return;
      }

      // Se sobrar espaço, joga principalmente em descrição
      if (total < available) {
        const extra = available - total;
        setWidths((prev) => ({
          ...prev,
          description: Math.max(
            columns.find((c) => c.key === "description")!.minWidth,
            (prev.description ?? current.description) + extra
          )
        }));
      }
    };

    fit();

    const ro = new ResizeObserver(() => fit());
    ro.observe(el);
    return () => ro.disconnect();
  }, [columns, headerRef, widths]);

  useEffect(() => {
    safeSetJSON(STORAGE_KEY, widths);
  }, [widths]);

  const dragRef = useRef<{
    key: ColumnKey;
    startX: number;
    startWidth: number;
    pointerId: number;
  } | null>(null);

  const gridTemplateColumns = useMemo(() => {
    return columns
      .map((c) => `${Math.max(c.minWidth, widths[c.key] ?? c.defaultWidth)}px`)
      .join(" ");
  }, [columns, widths]);

  const startResize = (e: React.PointerEvent, key: ColumnKey) => {
    e.preventDefault();
    e.stopPropagation();
    const col = columns.find((c) => c.key === key);
    if (!col) return;
    (e.currentTarget as HTMLElement).setPointerCapture(e.pointerId);
    dragRef.current = {
      key,
      startX: e.clientX,
      startWidth: widths[key] ?? col.defaultWidth,
      pointerId: e.pointerId
    };

    const onMove = (ev: PointerEvent) => {
      const drag = dragRef.current;
      if (!drag) return;
      if (ev.pointerId !== drag.pointerId) return;
      const currentCol = columns.find((c) => c.key === drag.key);
      if (!currentCol) return;
      const delta = ev.clientX - drag.startX;
      const next = Math.max(currentCol.minWidth, drag.startWidth + delta);
      setWidths((prev) => ({ ...prev, [drag.key]: next }));
    };

    const onUp = (ev: PointerEvent) => {
      const drag = dragRef.current;
      if (!drag) return;
      if (ev.pointerId !== drag.pointerId) return;
      dragRef.current = null;
      window.removeEventListener("pointermove", onMove);
      window.removeEventListener("pointerup", onUp);
      window.removeEventListener("pointercancel", onUp);
    };

    window.addEventListener("pointermove", onMove);
    window.addEventListener("pointerup", onUp);
    window.addEventListener("pointercancel", onUp);
  };

  return { widths, gridTemplateColumns, startResize };
}

function totalWidthPx(widths: Record<ColumnKey, number>, columns: ColumnDef[]) {
  return columns.reduce((acc, c) => acc + Math.max(c.minWidth, widths[c.key] ?? c.defaultWidth), 0);
}

function MoneyInput({
  value,
  onChange
}: {
  value: number;
  onChange: (value: number) => void;
}) {
  return (
    <input
      value={formatMoneyInput(value)}
      onChange={(e) => onChange(parseMoneyInput(e.target.value))}
      className="h-8 w-full rounded-lg border border-border bg-background px-2 text-right text-xs font-semibold text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
    />
  );
}


function NoteModal({
  item,
  onClose,
  onSave
}: {
  item: SaleItem;
  onClose: () => void;
  onSave: (note: string) => void;
}) {
  const [note, setNote] = useState(item.note ?? "");
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 px-4 py-6 backdrop-blur-sm">
      <div className="w-full max-w-lg rounded-2xl border border-border bg-card p-4 shadow-2xl md:p-6">
        <header className="mb-3">
          <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
            Observação do item
          </p>
          <h3 className="text-sm font-semibold text-foreground">{item.description}</h3>
        </header>
        <textarea
          value={note}
          onChange={(e) => setNote(e.target.value)}
          className="min-h-28 w-full rounded-xl border border-border bg-background p-3 text-sm text-foreground placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
          placeholder="Digite uma observação curta para este item..."
        />
        <footer className="mt-4 flex items-center justify-end gap-2">
          <Button variant="outline" onClick={onClose}>
            Cancelar
          </Button>
          <Button
            onClick={() => {
              onSave(note.trim());
              onClose();
            }}
          >
            Salvar
          </Button>
        </footer>
      </div>
    </div>
  );
}

function clampInt(value: string, min: number, max: number) {
  const n = parseInt(value.replace(/[^\d]/g, ""), 10);
  if (Number.isNaN(n)) return min;
  return Math.max(min, Math.min(max, n));
}

function clampNumber(value: number, min: number, max: number) {
  if (!Number.isFinite(value)) return min;
  return Math.max(min, Math.min(max, value));
}

function parseMoneyInput(value: string) {
  const normalized = value
    .replace(/[^\d,.-]/g, "")
    .replace(/\./g, "")
    .replace(",", ".");
  const n = parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

function formatMoneyInput(value: number) {
  return String(value.toFixed(2)).replace(".", ",");
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

