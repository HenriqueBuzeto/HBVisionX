"use client";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { StatusBadge } from "@/components/optical/StatusBadge";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import {
  Clock3,
  Minus,
  Pencil,
  Plus,
  Receipt,
  Trash2,
  UserRound
} from "lucide-react";
import * as React from "react";
import type { SaleItem } from "@/features/pdv/sale/PdvSaleContext";

type CheckoutMode = "balcao" | "orcamento" | "condicional";

export function CheckoutTicketPanel({
  items,
  customerName,
  cashStatus,
  onIncQty,
  onDecQty,
  onRemove,
  onEdit,
  onFinalize,
  className
}: {
  items: SaleItem[];
  customerName: string;
  cashStatus: "open" | "closed";
  onIncQty: (id: string) => void;
  onDecQty: (id: string) => void;
  onRemove: (id: string) => void;
  onEdit: (id: string) => void;
  onFinalize: () => void;
  className?: string;
}) {
  const [mode, setMode] = React.useState<CheckoutMode>("balcao");
  const [coupon, setCoupon] = React.useState("");
  const totals = React.useMemo(() => computeSaleTotals(items), [items]);

  const time = React.useMemo(() => {
    const now = new Date();
    return now.toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" });
  }, []);

  return (
    <aside
      className={cn(
        "relative w-[380px] max-w-full",
        "rounded-[34px]",
        "bg-gradient-to-b from-white/[0.06] via-white/[0.035] to-white/[0.03]",
        "ring-1 ring-white/10",
        "shadow-[0_30px_80px_rgba(0,0,0,0.65)]",
        "overflow-hidden",
        className
      )}
    >
      <div
        aria-hidden
        className="pointer-events-none absolute inset-0 bg-[radial-gradient(520px_circle_at_20%_10%,rgba(245,158,11,0.16),transparent_60%),radial-gradient(520px_circle_at_90%_0%,rgba(244,63,94,0.10),transparent_60%)]"
      />

      {/* header “address-like” card */}
      <div className="relative z-10 p-4">
        <div className="rounded-[26px] bg-black/25 p-4 ring-1 ring-white/10">
          <div className="flex items-start justify-between gap-3">
            <div className="min-w-0">
              <p className="text-[11px] font-semibold uppercase tracking-wide text-white/60">
                Resumo da venda
              </p>
              <div className="mt-2 flex items-center gap-2 text-sm font-semibold text-white">
                <UserRound className="h-4 w-4 text-white/70" />
                <span className="truncate">{customerName}</span>
              </div>
              <div className="mt-2 flex flex-wrap items-center gap-2">
                <StatusBadge tone={cashStatus === "open" ? "success" : "danger"}>
                  {cashStatus === "open" ? "Caixa aberto" : "Caixa fechado"}
                </StatusBadge>
                <span className="inline-flex items-center gap-2 rounded-full bg-white/[0.04] px-2.5 py-1 text-[11px] font-semibold text-white/70 ring-1 ring-white/10">
                  <Clock3 className="h-4 w-4" />
                  {time}
                </span>
              </div>
            </div>

            <div className="text-right">
              <p className="text-[11px] font-semibold uppercase tracking-wide text-white/55">
                Itens
              </p>
              <p className="mt-1 text-sm font-semibold text-white">
                {totals.itemsCount} · {totals.qtyTotal} un
              </p>
            </div>
          </div>
        </div>

        {/* Tabs */}
        <div className="mt-4 rounded-[22px] bg-black/20 p-1 ring-1 ring-white/10">
          <div className="grid grid-cols-3 gap-1">
            <Tab label="Balcão" active={mode === "balcao"} onClick={() => setMode("balcao")} />
            <Tab label="Orçamento" active={mode === "orcamento"} onClick={() => setMode("orcamento")} />
            <Tab label="Condicional" active={mode === "condicional"} onClick={() => setMode("condicional")} />
          </div>
        </div>
      </div>

      {/* cart list */}
      <div className="relative z-10 px-4 pb-4">
        <div className="mb-3 flex items-center justify-between">
          <p className="text-sm font-semibold text-white/85">Cesta</p>
          <p className="text-[11px] font-semibold text-white/55">#PDV</p>
        </div>

        <div className="max-h-[340px] space-y-2 overflow-auto pr-1">
          {items.length === 0 ? (
            <div className="rounded-[22px] border border-white/10 bg-black/15 px-4 py-10 text-center text-sm text-white/65">
              Nenhum item na cesta.
            </div>
          ) : (
            items.map((i) => {
              const line = computeSaleLine(i);
              return (
                <motion.div
                  key={i.id}
                  whileHover={{ y: -1 }}
                  className="rounded-[22px] bg-black/20 p-3 ring-1 ring-white/10"
                >
                  <div className="flex items-start gap-3">
                    <div className="grid h-11 w-11 shrink-0 place-items-center rounded-2xl bg-white/[0.04] ring-1 ring-white/10">
                      <Receipt className="h-5 w-5 text-white/70" />
                    </div>

                    <div className="min-w-0 flex-1">
                      <div className="flex items-start justify-between gap-2">
                        <div className="min-w-0">
                          <p className="truncate text-sm font-semibold text-white">
                            {i.description}
                          </p>
                          <p className="truncate text-[11px] text-white/55">
                            {i.productCode} {i.barcode ? `• ${i.barcode}` : ""}
                          </p>
                        </div>
                        <div className="shrink-0 text-right">
                          <p className="text-sm font-semibold text-white">{formatCurrency(line.total)}</p>
                          <p className="text-[11px] text-white/55">{formatCurrency(i.unitPrice)} un.</p>
                        </div>
                      </div>

                      <div className="mt-3 flex items-center justify-between gap-2">
                        <div className="flex items-center gap-2">
                          <IconBtn ariaLabel="Diminuir" onClick={() => onDecQty(i.id)}>
                            <Minus className="h-4 w-4" />
                          </IconBtn>
                          <span className="min-w-[52px] rounded-2xl bg-white/[0.04] px-3 py-2 text-center text-sm font-semibold text-white ring-1 ring-white/10">
                            {i.qty}
                          </span>
                          <IconBtn ariaLabel="Aumentar" onClick={() => onIncQty(i.id)}>
                            <Plus className="h-4 w-4" />
                          </IconBtn>
                        </div>

                        <div className="flex items-center gap-2">
                          <IconBtn ariaLabel="Editar" onClick={() => onEdit(i.id)}>
                            <Pencil className="h-4 w-4" />
                          </IconBtn>
                          <IconBtn ariaLabel="Remover" danger onClick={() => onRemove(i.id)}>
                            <Trash2 className="h-4 w-4" />
                          </IconBtn>
                        </div>
                      </div>
                    </div>
                  </div>
                </motion.div>
              );
            })
          )}
        </div>

        {/* promo */}
        <div className="mt-4 rounded-[22px] bg-black/20 p-3 ring-1 ring-white/10">
          <p className="text-[11px] font-semibold uppercase tracking-wide text-white/55">
            Cupom promocional
          </p>
          <div className="mt-2 flex items-center gap-2">
            <Input
              value={coupon}
              onChange={(e) => setCoupon(e.target.value)}
              placeholder="Ex.: OTICA10"
              className="h-11 rounded-2xl border-0 bg-white/[0.04] text-white placeholder:text-white/45 ring-1 ring-white/10 focus-visible:ring-2 focus-visible:ring-amber-400/35"
            />
            <Button variant="outline" className="h-11 rounded-2xl border-white/10 bg-white/[0.03] text-white hover:bg-white/[0.06]">
              Aplicar
            </Button>
          </div>
        </div>

        {/* totals */}
        <div className="mt-4 rounded-[22px] bg-black/20 p-4 ring-1 ring-white/10">
          <Row label="Subtotal" value={formatCurrency(totals.subtotal)} />
          <Row label="Desconto" value={`- ${formatCurrency(totals.discountTotal)}`} className="mt-2" />
          <div className="mt-4 flex items-center justify-between">
            <span className="text-sm font-semibold text-white/85">TOTAL</span>
            <span className="text-lg font-semibold text-white">{formatCurrency(totals.total)}</span>
          </div>
        </div>

        <motion.div className="mt-4" whileHover={{ y: -1 }} whileTap={{ scale: 0.99 }}>
          <Button className="h-12 w-full rounded-[22px] text-base" onClick={onFinalize} disabled={items.length === 0}>
            Finalizar venda
          </Button>
        </motion.div>
      </div>
    </aside>
  );
}

function Tab({ label, active, onClick }: { label: string; active: boolean; onClick: () => void }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        "h-10 rounded-[18px] text-sm font-semibold transition",
        active ? "bg-amber-500/18 text-amber-100 ring-1 ring-amber-400/25" : "text-white/70 hover:bg-white/[0.04]"
      )}
    >
      {label}
    </button>
  );
}

function IconBtn({
  children,
  onClick,
  ariaLabel,
  danger
}: {
  children: React.ReactNode;
  onClick: () => void;
  ariaLabel: string;
  danger?: boolean;
}) {
  return (
    <button
      type="button"
      aria-label={ariaLabel}
      onClick={onClick}
      className={cn(
        "grid h-10 w-10 place-items-center rounded-2xl ring-1 transition",
        danger
          ? "bg-rose-500/10 text-rose-200 ring-rose-500/20 hover:bg-rose-500/15"
          : "bg-white/[0.04] text-white/80 ring-white/10 hover:bg-white/[0.07]"
      )}
    >
      {children}
    </button>
  );
}

function Row({ label, value, className }: { label: string; value: string; className?: string }) {
  return (
    <div className={cn("flex items-center justify-between text-sm", className)}>
      <span className="text-white/60">{label}</span>
      <span className="font-semibold text-white/90">{value}</span>
    </div>
  );
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

