"use client";

import { Button } from "@/components/ui/button";
import {
  TicketCheckout,
  TicketDivider,
  TicketFooter,
  TicketFooterPill,
  TicketHeader,
  TicketItems,
  TicketSummary
} from "@/features/pdv";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import { Minus, Plus, Receipt } from "lucide-react";
import * as React from "react";
import type { SaleItem } from "@/features/pdv/sale/PdvSaleContext";

export function SalesSummaryTicket({
  items,
  cutoutBgClassName,
  onFinalize,
  onIncQty,
  onDecQty,
  className
}: {
  items: SaleItem[];
  cutoutBgClassName: string;
  onFinalize: () => void;
  onIncQty: (id: string) => void;
  onDecQty: (id: string) => void;
  className?: string;
}) {
  const totals = React.useMemo(() => computeSaleTotals(items), [items]);

  return (
    <TicketCheckout
      cutoutBgClassName={cutoutBgClassName}
      className={cn("w-[400px] max-w-full", className)}
    >
      <TicketHeader>
        <p className="text-[11px] font-semibold uppercase tracking-wide text-white/70">
          Resumo da venda
        </p>
        <p className="mt-1 text-sm font-semibold text-white">
          {totals.itemsCount} itens · {totals.qtyTotal} un
        </p>
      </TicketHeader>

      <TicketItems className="px-6">
        {items.length === 0 ? (
          <p className="py-10 text-center text-sm text-white/70">Nenhum item.</p>
        ) : (
          <div className="space-y-3">
            {items.map((i) => {
              const line = computeSaleLine(i);
              return (
                <div key={i.id} className="flex items-start justify-between gap-4">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-white">
                      {i.description}
                    </p>
                    <p className="truncate text-[11px] text-white/65">
                      {i.productCode} {i.barcode ? `• ${i.barcode}` : ""}
                    </p>
                    {line.discount > 0 ? (
                      <p className="text-[11px] font-medium text-white/65">
                        desc. -{formatCurrency(line.discount)}
                      </p>
                    ) : null}
                    <div className="mt-2 flex items-center gap-2">
                      <button
                        type="button"
                        className="grid h-9 w-9 place-items-center rounded-2xl bg-white/5 text-white ring-1 ring-white/10 hover:bg-white/10"
                        onClick={() => onDecQty(i.id)}
                        aria-label="Diminuir"
                      >
                        <Minus className="h-4 w-4" />
                      </button>
                      <span className="min-w-[54px] rounded-2xl bg-black/20 px-3 py-2 text-center text-sm font-semibold text-white ring-1 ring-white/10">
                        {i.qty}x
                      </span>
                      <button
                        type="button"
                        className="grid h-9 w-9 place-items-center rounded-2xl bg-white/5 text-white ring-1 ring-white/10 hover:bg-white/10"
                        onClick={() => onIncQty(i.id)}
                        aria-label="Aumentar"
                      >
                        <Plus className="h-4 w-4" />
                      </button>
                    </div>
                  </div>
                  <div className="shrink-0 text-right">
                    <p className="text-sm font-semibold text-white">{formatCurrency(line.total)}</p>
                    <p className="text-[11px] text-white/65">{formatCurrency(i.unitPrice)} un.</p>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </TicketItems>

      <TicketDivider className="px-10" />

      <TicketSummary className="px-6">
        <Row label="Subtotal" value={formatCurrency(totals.subtotal)} />
        <div className="mt-2">
          <Row label="Descontos" value={`- ${formatCurrency(totals.discountTotal)}`} />
        </div>
      </TicketSummary>

      <TicketFooter>
        <TicketFooterPill>
          <div className="flex items-center justify-between">
            <div>
              <p className="text-[11px] font-semibold uppercase tracking-wide text-white/70">Total</p>
              <p className="mt-1 text-2xl font-semibold text-white">{formatCurrency(totals.total)}</p>
            </div>
          </div>

          <motion.div className="mt-4" whileHover={{ y: -1 }} whileTap={{ scale: 0.99 }}>
            <Button
              className="h-12 w-full justify-center text-base"
              onClick={onFinalize}
              disabled={items.length === 0}
            >
              <Receipt className="mr-2 h-5 w-5" />
              Finalizar venda
            </Button>
          </motion.div>
        </TicketFooterPill>
      </TicketFooter>
    </TicketCheckout>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-center justify-between text-sm">
      <span className="text-white/75">{label}</span>
      <span className="font-semibold text-white">{value}</span>
    </div>
  );
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

