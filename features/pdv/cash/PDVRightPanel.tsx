"use client";

import { useEffect, useMemo, useState } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { cn } from "@/utils/cn";
import type { SaleItem } from "@/features/pdv/sale/PdvSaleContext";
import type { NfcePayment, NfcePaymentMethod } from "@/lib/domain/pdv/nfce";
import { CreditCard, FileText, Plus, QrCode, Receipt, Wallet } from "lucide-react";
import type { PdvModeConfig, PdvCapabilities } from "@/features/pdv/workspace/PdvWorkspace";

export type CheckoutPayment = NfcePayment & { methodLabel: string };

export type PaymentSummary = {
  totalToPay: number;
  paid: number;
  remaining: number;
  change: number;
  isSettled: boolean;
};

const PAYMENT_METHODS: { method: NfcePaymentMethod; label: string; icon: React.ReactNode }[] = [
  { method: "cash", label: "Dinheiro", icon: <Wallet className="h-4 w-4" /> },
  { method: "pix", label: "PIX", icon: <QrCode className="h-4 w-4" /> },
  { method: "credit", label: "Crédito", icon: <CreditCard className="h-4 w-4" /> },
  { method: "debit", label: "Débito", icon: <CreditCard className="h-4 w-4" /> },
  { method: "other", label: "Convênio", icon: <FileText className="h-4 w-4" /> },
  { method: "other", label: "Boleto", icon: <Receipt className="h-4 w-4" /> },
  { method: "store_credit", label: "Crediário", icon: <Receipt className="h-4 w-4" /> },
  { method: "other", label: "Cheque", icon: <FileText className="h-4 w-4" /> },
  
];

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function parseMoney(raw: string) {
  const normalized = raw.replace(/[^\d,.-]/g, "").replace(/\./g, "").replace(",", ".");
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

function initialsFromName(name: string) {
  const parts = (name ?? "").trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "CF";
  const a = parts[0]?.[0] ?? "";
  const b = parts.length > 1 ? parts[parts.length - 1]?.[0] ?? "" : "";
  return `${a}${b}`.toUpperCase();
}

function maskCpfCnpj(docRaw: string) {
  const digits = (docRaw ?? "").replace(/\D/g, "");
  if (digits.length === 11) {
    return `***.${digits.slice(3, 6)}.${digits.slice(6, 9)}-**`;
  }
  if (digits.length === 14) {
    return `**.${digits.slice(2, 5)}.${digits.slice(5, 8)}/${digits.slice(8, 12)}-**`;
  }
  return "—";
}

type NfStatus = "ready" | "waiting" | "pending";

function NfStatusBadge({ status }: { status: NfStatus }) {
  const meta =
    status === "ready"
      ? { label: "Pronta para emitir", dot: "bg-[#3dbb5d]", ring: "ring-[#3dbb5d]/25", bg: "bg-[#183020]", text: "text-[#76e29a]" }
      : status === "pending"
        ? { label: "Pendência fiscal", dot: "bg-[#e05555]", ring: "ring-[#e05555]/25", bg: "bg-[#321b1b]", text: "text-[#ff9b9b]" }
        : { label: "Aguardando dados", dot: "bg-[#e0b02a]", ring: "ring-[#e0b02a]/25", bg: "bg-[#2d2717]", text: "text-[#ffd46a]" };

  return (
    <span className={cn("inline-flex items-center gap-2 rounded-full px-3 py-1 text-[11px] font-semibold ring-1", meta.bg, meta.ring, meta.text)}>
      <span className={cn("relative h-2 w-2 rounded-full", meta.dot)}>
        <span className={cn("absolute inset-0 rounded-full opacity-70 animate-ping", meta.dot)} />
      </span>
      {meta.label}
    </span>
  );
}

function InfoCell({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-xl bg-[#2a2a2a] p-3 ring-1 ring-[#333]">
      <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">{label}</p>
      <p className="mt-1 truncate text-[13px] font-semibold text-[#e0e0e0]">{value}</p>
    </div>
  );
}

function PaymentButton({
  active,
  icon,
  label,
  onClick
}: {
  active: boolean;
  icon: React.ReactNode;
  label: string;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onClick}
      className="text-left transition-all duration-150 hover:-translate-y-[1px] active:translate-y-0"
    >
      <span
        className={cn(
          "inline-flex w-full items-center justify-between gap-3 rounded-xl px-4 py-3 ring-1 transition-all duration-150",
          active
            ? "bg-[#e07b2a18] text-[#e0e0e0] ring-[#e07b2a]"
            : "bg-white/5 text-[#e0e0e0] ring-white/10 hover:bg-white/10"
        )}
      >
        <span className="flex items-center gap-3 min-w-0">
          <span
            className={cn(
              "grid h-10 w-10 place-items-center rounded-xl ring-1",
              active ? "bg-[#e07b2a18] ring-[#e07b2a]/50" : "bg-black/30 ring-white/10"
            )}
          >
            {icon}
          </span>
          <span className="min-w-0">
            <span className="block truncate text-[13px] font-semibold">{label}</span>
            <span className={cn("block text-[10px] font-semibold uppercase tracking-[0.14em]", active ? "text-[#e07b2a]" : "text-[#666]")}> 
              {active ? "Selecionado" : "Atalho"}
            </span>
          </span>
        </span>
        <span className={cn("h-2 w-2 rounded-full", active ? "bg-[#e07b2a]" : "bg-[#444]")} />
      </span>
    </button>
  );
}

export function PDVRightPanel({
  modeConfig,
  capabilities,
  saleNumber,
  statusLabel,
  customerName,
  customerCpfCnpj,
  nfStatus,
  saleTypeLabel,
  paymentConditionLabel,
  operatorName,
  items,
  orderTotal,
  orderDiscountAmount,
  totals,
  coupon,
  paymentSummary,
  selectedPayments,
  togglePayment,
  setSelectedPayments,
  onCancel,
  onSuspend,
  onSaveBudget,
  onFinalize,
  finalizeDisabled = false
}: {
  modeConfig?: PdvModeConfig;
  capabilities?: PdvCapabilities;
  saleNumber: string;
  statusLabel: string;
  customerName: string;
  customerCpfCnpj?: string;
  nfStatus: NfStatus;
  saleTypeLabel: string;
  paymentConditionLabel: string;
  operatorName: string;
  items: SaleItem[];
  orderTotal: number;
  orderDiscountAmount: number;
  totals: { subtotal: number; discountTotal: number };
  coupon: string;
  paymentSummary: PaymentSummary;
  selectedPayments: CheckoutPayment[];
  togglePayment: (method: NfcePaymentMethod, label: string) => void;
  setSelectedPayments: React.Dispatch<React.SetStateAction<CheckoutPayment[]>>;
  onCancel: () => void;
  onSuspend: () => void;
  onSaveBudget: () => void;
  onFinalize: () => void;
  finalizeDisabled?: boolean;
}) {
  const [finalizing, setFinalizing] = useState(false);
  const discountTotal = useMemo(
    () => (totals.discountTotal ?? 0) + (orderDiscountAmount ?? 0),
    [totals.discountTotal, orderDiscountAmount]
  );
  const canFinalize = orderTotal > 0 && (selectedPayments.length === 0 || paymentSummary.isSettled);

  const [mounted, setMounted] = useState(false);
  const [now, setNow] = useState<Date | null>(null);

  useEffect(() => {
    setMounted(true);
    const tick = () => setNow(new Date());
    tick();
    const t = window.setInterval(tick, 1000);
    return () => window.clearInterval(t);
  }, []);

  const itemsSummary = useMemo(() => {
    const byType = {
      frame: 0,
      lens: 0,
      treatment: 0,
      accessory: 0,
      service: 0,
      other: 0
    };

    for (const it of items ?? []) {
      const qty = Number.isFinite(it.qty) ? it.qty : 0;
      switch (it.itemType) {
        case "frame":
          byType.frame += qty;
          break;
        case "lens":
          byType.lens += qty;
          break;
        case "treatment":
          byType.treatment += qty;
          break;
        case "accessory":
          byType.accessory += qty;
          break;
        case "service":
          byType.service += qty;
          break;
        default:
          byType.other += qty;
          break;
      }
    }

    const topLines = (items ?? [])
      .slice(0, 6)
      .map((it) => ({ id: it.id, label: `${it.qty}x ${it.description}` }));

    const totalQty = Object.values(byType).reduce((acc, v) => acc + v, 0);

    return { byType, topLines, totalQty };
  }, [items]);

  const isNfce = modeConfig?.mode === "NFCE";
  const accentBorder = isNfce ? "ring-emerald-500/50" : "ring-amber-500/50";
  const accentBg = isNfce ? "bg-emerald-500" : "bg-[#e07b2a]";
  const accentText = isNfce ? "text-emerald-500" : "text-[#e07b2a]";
  const accentBgLight = isNfce ? "bg-emerald-500/10" : "bg-[#e07b2a]/10";
  
  const finalFinalizeDisabled = finalizeDisabled || (capabilities && !capabilities.canFinalize);

  return (
    <aside
      className={cn(
        "w-full overflow-hidden rounded-2xl bg-[#222] text-[#e0e0e0] ring-1 ring-white/10 relative"
      )}
    >
      <div className="px-6 pb-6 pt-6">
        {/* 1) Cabeçalho */}
        <header className="flex items-start justify-between gap-4">
          <div className="min-w-0">
            <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Resumo da venda</p>
            <h2 className="mt-1 text-[16px] font-semibold tracking-tight text-[#e0e0e0]">
              {modeConfig?.label ?? "PDV · Balcão"}
            </h2>

            <div className="mt-3 flex flex-wrap items-center gap-2">
              <span className="rounded-full bg-white/5 px-3 py-1 text-[11px] font-semibold text-[#e0e0e0] ring-1 ring-white/10">
                {modeConfig?.mode === "COUNTER" ? `Pré-Venda: ${saleNumber}` : `Venda: ${saleNumber}`}
              </span>
              <NfStatusBadge status={nfStatus} />
            </div>
          </div>
          <div className="text-right">
            <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Data</p>
            <p className="mt-1 text-[13px] font-semibold text-[#e0e0e0]">
              {mounted && now ? now.toLocaleDateString("pt-BR") : ""}
            </p>
            <p className="mt-1 text-[11px] font-semibold text-[#666]">
              {mounted && now ? now.toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }) : ""}
            </p>
          </div>
        </header>

        <div className="mt-5 border-t border-white/10" />

        {/* 2) Itens da venda */}
        <section className="mt-5 rounded-2xl bg-white/5 p-5 ring-1 ring-white/10">
          <div className="flex items-start justify-between gap-4">
            <div className="min-w-0">
              <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Itens</p>
              <p className="mt-1 text-[13px] font-semibold text-[#e0e0e0]">
                {itemsSummary.totalQty > 0 ? `${itemsSummary.totalQty} item(ns)` : "Nenhum item"}
              </p>
            </div>
          </div>

          <div className="mt-4 grid grid-cols-2 gap-3">
            <InfoCell label="Armações" value={`${itemsSummary.byType.frame}x`} />
            <InfoCell label="Lentes" value={`${itemsSummary.byType.lens}x`} />
            <InfoCell label="Tratamentos" value={`${itemsSummary.byType.treatment}x`} />
            <InfoCell label="Acessórios" value={`${itemsSummary.byType.accessory}x`} />
          </div>

          {itemsSummary.topLines.length > 0 ? (
            <div className="mt-4 space-y-2">
              {itemsSummary.topLines.map((l) => (
                <p key={l.id} className="truncate text-[12px] font-semibold text-[#bdbdbd]">
                  {l.label}
                </p>
              ))}
            </div>
          ) : null}
        </section>

        {/* 3) Resumo financeiro */}
        <section className="mt-5 rounded-2xl bg-white/5 p-5 ring-1 ring-white/10">
          <div className="flex items-center justify-between gap-3">
            <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Financeiro</p>
          </div>

          <div className="mt-4 space-y-2">
            <div className="flex items-center justify-between gap-3">
              <span className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Desconto</span>
              <span className="text-[13px] font-semibold text-[#e0e0e0]">{formatCurrency(discountTotal)}</span>
            </div>
            <div className="flex items-center justify-between gap-3">
              <span className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Acréscimo</span>
              <span className="text-[13px] font-semibold text-[#e0e0e0]">{formatCurrency(0)}</span>
            </div>
            <div className="flex items-center justify-between gap-3">
              <span className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Subtotal</span>
              <span className="text-[13px] font-semibold text-[#e0e0e0]">{formatCurrency(totals.subtotal ?? 0)}</span>
            </div>
          </div>

          <div className="mt-4 flex items-end justify-between gap-3">
            <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Total</p>
            <p className="text-[28px] font-bold tracking-tight text-[#ffffff]">{formatCurrency(orderTotal)}</p>
          </div>
        </section>

        <div className="mt-7 border-t border-dashed border-white/10" />

        {/* 4) Formas de pagamento */}
        <section className="mt-8">
          <div className="flex items-center justify-between gap-3">
            <p className="text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Formas de pagamento</p>
            <p className="text-[10px] font-semibold text-[#666]">
              {selectedPayments.length ? `${selectedPayments.length} método(s)` : "selecione"}
            </p>
          </div>

          <div className="mt-3 grid grid-cols-2 gap-3">
            {PAYMENT_METHODS.map((p) => {
              const active = selectedPayments.some((x) => x.method === p.method && x.methodLabel === p.label);
              return (
                <PaymentButton
                  key={`${p.method}_${p.label}`}
                  active={active}
                  icon={p.icon}
                  label={p.label}
                  onClick={() => togglePayment(p.method, p.label)}
                />
              );
            })}
          </div>

          {selectedPayments.length > 0 ? (
            <div className="mt-4 space-y-2">
              {selectedPayments.map((p) => (
                <div
                  key={p.id}
                  className="flex items-center justify-between gap-3 rounded-2xl bg-black/20 p-3 ring-1 ring-white/10"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold">{p.methodLabel}</p>
                    <p className="mt-1 text-[10px] font-semibold uppercase tracking-[0.14em] text-[#666]">Valor</p>
                  </div>
                  <Input
                    inputMode="decimal"
                    value={p.amount.toFixed(2).replace(".", ",")}
                    onChange={(e) => {
                      const amount = parseMoney(e.target.value);
                      setSelectedPayments((prev) => prev.map((x) => (x.id === p.id ? { ...x, amount } : x)));
                    }}
                    className={cn(
                      "h-10 w-[160px] rounded-xl bg-white/5 text-[#e0e0e0] placeholder:text-[#666] text-center font-semibold",
                      "ring-1 ring-white/10 shadow-[inset_0_1px_2px_rgba(0,0,0,0.35)]",
                      "focus-visible:ring-1 focus-visible:ring-[#e07b2a]/40 focus-visible:border-[#e07b2a]"
                    )}
                  />
                </div>
              ))}
            </div>
          ) : null}
        </section>

        <div className="mt-6 flex flex-col gap-3">
          <Button
            variant="outline"
            className={cn(
              "h-11 w-full rounded-xl bg-transparent transition-all duration-150 hover:-translate-y-[1px] active:translate-y-0",
              isNfce 
                ? "border-emerald-500 text-emerald-500 hover:bg-emerald-500/10" 
                : "border-[#e07b2a] text-[#e07b2a] hover:bg-[#e07b2a18]"
            )}
            onClick={onSaveBudget}
          >
            Salvar Orçamento
          </Button>

          {modeConfig?.mode !== "QUOTE" && (
            <Button
              type="button"
              size="lg"
              className={cn(
                "h-14 w-full rounded-2xl text-white hover:opacity-90 transition-opacity",
                isNfce ? "bg-emerald-600 hover:bg-emerald-700" : "bg-primary hover:bg-primary/90",
                finalFinalizeDisabled && "opacity-50 cursor-not-allowed"
              )}
              onClick={() => {
                if (!canFinalize || finalizing || finalFinalizeDisabled) return;
                setFinalizing(true);
                window.setTimeout(() => {
                  setFinalizing(false);
                  onFinalize();
                }, 300);
              }}
              disabled={!canFinalize || finalizing || finalFinalizeDisabled}
            >
              <span className="flex w-full items-center justify-between">
                <span>{finalizing ? "Finalizando..." : "Finalizar Venda"}</span>
                <span className={cn("text-[11px] font-semibold", canFinalize ? "text-white/80" : "text-[#444]")}>
                  F10
                </span>
              </span>
            </Button>
          )}

          <div className="mt-1 grid grid-cols-2 gap-2">
            <Button
              variant="outline"
              className={cn(
                "h-10 rounded-xl border-red-500/30 bg-transparent text-[#e05555] hover:bg-red-500/10 hover:text-[#ff7a7a] hover:border-red-500/50",
                "transition-all duration-150 hover:-translate-y-[1px] active:translate-y-0"
              )}
              onClick={onCancel}
            >
              Cancelar
            </Button>
            <Button
              variant="outline"
              className={cn(
                "h-10 rounded-xl border-white/10 bg-transparent text-[#e0e0e0] hover:bg-white/5 hover:border-white/20",
                "transition-all duration-150 hover:-translate-y-[1px] active:translate-y-0"
              )}
              onClick={onSuspend}
            >
              Suspender
            </Button>
          </div>
        </div>
      </div>
    </aside>
  );
}

