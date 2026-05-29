"use client";

import { Button } from "@/components/ui/button";
import { usePdvSale } from "@/features/pdv/sale/PdvSaleContext";
import { useMemo } from "react";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import {
  TicketCheckout,
  TicketDivider,
  TicketFooter,
  TicketFooterPill,
  TicketHeader,
  TicketItems,
  TicketSummary
} from "@/features/pdv/components/TicketCheckout";

export function SaleSummaryPanel() {
  const { state, actions } = usePdvSale();

  const totals = useMemo(() => computeSaleTotals(state.items), [state.items]);

  const meta = useMemo(() => {
    const itemsCount = state.items.length;
    const qtyTotal = state.items.reduce((acc, i) => acc + i.qty, 0);
    const basketLabel =
      state.basket.status === "sent"
        ? `Cesta #${state.basket.number ?? "-"} enviada`
        : state.basket.status === "loaded_from_draft"
          ? `Cesta #${state.basket.number ?? "-"} carregada`
          : "Cesta em rascunho";
    return { itemsCount, qtyTotal, basketLabel };
  }, [state.basket.number, state.basket.status, state.items]);

  return (
    <div className="w-full">
      <TicketCheckout cutoutBgClassName="bg-muted/40" className="w-full">
        <TicketHeader>
          <div className="flex items-start justify-between gap-3">
            <div className="min-w-0">
              <p className="text-[11px] font-semibold uppercase tracking-wide text-white/70">
                Cupom da venda
              </p>
              <p className="mt-1 truncate text-sm font-semibold text-white">
                {meta.itemsCount} itens · {meta.qtyTotal} un
              </p>
            </div>
            <span className="rounded-full bg-black/25 px-3 py-1 text-[11px] font-semibold text-white/80">
              {meta.basketLabel}
            </span>
          </div>
        </TicketHeader>

        <TicketItems className="px-6">
          {state.items.length === 0 ? (
            <p className="py-10 text-center text-sm text-white/70">
              Nenhum item lançado ainda.
            </p>
          ) : (
            <div className="space-y-3">
              {state.items.map((i) => {
                const line = computeSaleLine(i);
                return (
                  <div key={i.id} className="flex items-start justify-between gap-4">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold text-white">
                        {i.qty}x {i.description}
                      </p>
                      <p className="truncate text-[11px] text-white/65">
                        {i.productCode}
                        {i.barcode ? ` • ${i.barcode}` : ""}
                      </p>
                      {line.discount > 0 ? (
                        <p className="text-[11px] font-medium text-white/65">
                          desc. -{formatCurrency(line.discount)}
                        </p>
                      ) : null}
                    </div>

                    <div className="shrink-0 text-right">
                      <p className="text-sm font-semibold text-white">
                        {formatCurrency(line.total)}
                      </p>
                      <p className="text-[11px] text-white/65">
                        {formatCurrency(i.unitPrice)} un.
                      </p>
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </TicketItems>

        {/* linha de “corte” extra (para ficar idêntico) */}
        <TicketDivider className="px-10" />

        <TicketSummary className="px-6">
          <div className="space-y-2 text-sm">
            <RowDark label="Subtotal" value={formatCurrency(totals.subtotal)} />
            <RowDark label="Descontos" value={`- ${formatCurrency(totals.discountTotal)}`} />
          </div>
        </TicketSummary>

        <TicketFooter>
          <TicketFooterPill>
            <div className="flex items-center justify-between">
              <div>
                <p className="text-[11px] font-semibold uppercase tracking-wide text-white/70">
                  Total
                </p>
                <p className="mt-1 text-2xl font-semibold text-white">
                  {formatCurrency(totals.total)}
                </p>
              </div>
            </div>

            <div className="mt-4 grid grid-cols-2 gap-2">
              <Button
                variant="outline"
                className="h-11 w-full border-white/15 bg-white/5 text-white hover:bg-white/10"
                onClick={() => {
                  actions.saveBasketDraft();
                  window.open("/pdv/nfce", "_self");
                }}
              >
                Enviar p/ NFC-e
              </Button>
              <Button
                variant="outline"
                className="h-11 w-full border-white/15 bg-white/5 text-white hover:bg-white/10"
                onClick={actions.clearItems}
              >
                Limpar
              </Button>
              <Button className="h-11 w-full" onClick={() => actions.saveBasketDraft()}>
                Salvar cesta (F5)
              </Button>
              <Button variant="destructive" className="h-11 w-full" onClick={actions.clearItems}>
                Cancelar
              </Button>
            </div>
          </TicketFooterPill>
        </TicketFooter>
      </TicketCheckout>
    </div>
  );
}

function RowDark({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-center justify-between">
      <span className="text-white/75">{label}</span>
      <span className="font-semibold text-white">{value}</span>
    </div>
  );
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

