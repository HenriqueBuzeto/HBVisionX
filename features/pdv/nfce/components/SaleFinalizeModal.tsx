"use client";

import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { computeSaleTotals, type SaleLineItemLike } from "@/lib/domain/pdv/saleMath";
import {
  computeOrderDiscount,
  computePaymentSummary,
  emitNfceMock,
  type NfceConsumer,
  type NfcePayment,
  type NfcePaymentMethod,
  validateNfceEmission
} from "@/lib/domain/pdv/nfce";
import { safeGetJSON, safeSetJSON } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";
import { cn } from "@/utils/cn";
import {
  ArrowLeft,
  ArrowRight,
  BadgeCheck,
  CreditCard,
  Percent,
  Plus,
  QrCode,
  Receipt,
  Search,
  Trash2
} from "lucide-react";
import { useEffect, useMemo, useRef, useState } from "react";
import { CustomerSearchModal, type CustomerRow } from "@/features/pdv/nfce/components/CustomerSearchModal";
import { useKeyboardFlow } from "@/features/pdv/nfce/components/useKeyboardFlow";
import { SefazTransmissionStatus, type TransmissionState } from "@/features/pdv/nfce/components/SefazTransmissionStatus";

type StepId = "customer" | "commercial" | "review";

export function SaleFinalizeModal({
  open,
  onOpenChange,
  items,
  context,
  onAfterAuthorized
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  items: SaleLineItemLike[];
  context?: Record<string, unknown>;
  onAfterAuthorized: () => void;
}) {
  const totals = useMemo(() => computeSaleTotals(items), [items]);

  const [step, setStep] = useState<StepId>("customer");
  const [consumer, setConsumer] = useState<NfceConsumer>({ name: "Consumidor final" });
  const [isConsumerFinal, setIsConsumerFinal] = useState(true);
  const [payments, setPayments] = useState<NfcePayment[]>([{ id: "p1", method: "pix", amount: 0 }]);
  const [discountValue, setDiscountValue] = useState(0);
  const [discountPercent, setDiscountPercent] = useState(0);
  const [coupon, setCoupon] = useState("");
  const [notes, setNotes] = useState("");
  const [customerModalOpen, setCustomerModalOpen] = useState(false);
  const [transmissionOpen, setTransmissionOpen] = useState(false);
  const [transmission, setTransmission] = useState<TransmissionState>({ status: "idle" });
  const [error, setError] = useState<string | null>(null);
  const didInitOnOpenRef = useRef(false);
  const [isTransmitting, setIsTransmitting] = useState(false);
  const isTransmittingRef = useRef(false);

  const order = useMemo(
    () => computeOrderDiscount({ baseTotal: totals.total, discountValue, discountPercent }),
    [discountPercent, discountValue, totals.total]
  );
  const paySummary = useMemo(
    () => computePaymentSummary(order.total, payments),
    [order.total, payments]
  );

  useEffect(() => {
    if (!open) {
      didInitOnOpenRef.current = false;
      return;
    }

    if (didInitOnOpenRef.current) return;
    didInitOnOpenRef.current = true;

    const nextConsumer = { name: "Consumidor final" };
    setCoupon("");
    setDiscountValue(0);
    setDiscountPercent(0);
    setConsumer(nextConsumer);
    setIsConsumerFinal(true);
    setNotes("");

    const nextOrder = computeOrderDiscount({ baseTotal: totals.total, discountValue: 0, discountPercent: 0 });
    setPayments([{ id: "p1", method: "pix", amount: Math.max(0, nextOrder.total) }]);
  }, [open, totals.total]);

  const flow = useKeyboardFlow();

  const canNext =
    step === "customer"
      ? true
      : step === "commercial"
        ? totals.total > 0
        : totals.total > 0;

  const nextStep = () => {
    if (!canNext) return;
    setError(null);
    setStep((s) => (s === "customer" ? "commercial" : s === "commercial" ? "review" : "review"));
  };

  const prevStep = () => {
    setError(null);
    setStep((s) => (s === "review" ? "commercial" : s === "commercial" ? "customer" : "customer"));
  };

  const applyCustomer = (row: CustomerRow) => {
    setIsConsumerFinal(false);
    setConsumer({
      name: row.name,
      cpfCnpj: row.cpf
    });
    // volta pro fluxo: próximo campo
    setTimeout(() => flow.focusNext(), 0);
  };

  const transmit = async () => {
    if (isTransmittingRef.current) return;
    isTransmittingRef.current = true;
    setIsTransmitting(true);
    setError(null);
    const validation = validateNfceEmission({
      items,
      consumer: isConsumerFinal ? { ...consumer, name: "Consumidor final" } : consumer,
      payments,
      orderDiscount: { value: discountValue, percent: discountPercent }
    });
    if (!validation.ok) {
      setError(validation.reason);
      isTransmittingRef.current = false;
      setIsTransmitting(false);
      return;
    }

    setTransmissionOpen(true);
    setTransmission({ status: "preparing" });
    await wait(500);
    setTransmission({ status: "validating" });
    await wait(600);

    setTransmission({ status: "transmitting" });
    try {
      const result = await emitNfceMock({
        items,
        consumer,
        payments,
        context: {
          ...context,
          notes,
          coupon,
          orderDiscount: validation.orderDiscount
        }
      });

      setTransmission({ status: "authorized", protocol: result.protocol, accessKey: result.accessKey });

      const current =
        safeGetJSON<
          Array<{
            id: string;
            issuedAt: string;
            total: number;
            consumer?: { cpfCnpj?: string; name?: string };
            accessKey: string;
            protocol: string;
          }>
        >(storageKeys.nfceIssued) ?? [];

      const next = [
        {
          id: `nfce_${Date.now()}`,
          issuedAt: result.issuedAt,
          total: validation.orderDiscount.total,
          consumer: { cpfCnpj: consumer.cpfCnpj, name: consumer.name },
          accessKey: result.accessKey,
          protocol: result.protocol
        },
        ...(Array.isArray(current) ? current : [])
      ];
      safeSetJSON(storageKeys.nfceIssued, next);

      onAfterAuthorized();
    } catch {
      setTransmission({ status: "error", reason: "Falha ao comunicar com a SEFAZ. Tente novamente." });
    } finally {
      isTransmittingRef.current = false;
      setIsTransmitting(false);
    }
  };

  return (
    <>
      <Dialog
        open={open}
        onOpenChange={(next) => {
          if (!next && isTransmitting) return;
          onOpenChange(next);
        }}
      >
        <DialogContent
          className="max-w-3xl"
          onEscapeKeyDown={(e) => {
            if (isTransmitting) e.preventDefault();
          }}
          onPointerDownOutside={(e) => {
            if (isTransmitting) e.preventDefault();
          }}
        >
          <DialogHeader>
            <DialogTitle>Finalizar venda (NFC-e)</DialogTitle>
            <DialogDescription>
              Enter avança · Shift+Enter volta · Esc fecha · Use busca de cliente quando necessário.
            </DialogDescription>
          </DialogHeader>

          <div className="flex items-center gap-2">
            <StepPill active={step === "customer"} index={1} label="Cliente / Nota" />
            <StepPill active={step === "commercial"} index={2} label="Pagamento / Descontos" />
            <StepPill active={step === "review"} index={3} label="Conferência" />
          </div>

          <div
            ref={flow.containerRef}
            onKeyDown={flow.onKeyDown}
            className="rounded-2xl border border-border bg-background p-4 md:p-5"
          >
            {step === "customer" ? (
              <section className="space-y-4">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <p className="text-sm font-semibold text-foreground">Identificação da nota</p>
                  <button
                    type="button"
                    onClick={() => setCustomerModalOpen(true)}
                    className="inline-flex items-center gap-2 rounded-xl border border-border bg-background px-3 py-2 text-sm font-semibold text-foreground transition hover:bg-muted/50"
                    disabled={isTransmitting}
                    data-flow={1}
                  >
                    <Search className="h-4 w-4" />
                    Buscar cliente (F2)
                  </button>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                  <label className="block">
                    <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                      Cliente da nota
                    </span>
                    <Input
                      value={isConsumerFinal ? "Consumidor final" : consumer.name ?? ""}
                      onChange={(e) => setConsumer((p) => ({ ...p, name: e.target.value }))}
                      disabled={isConsumerFinal || isTransmitting}
                      data-flow={2}
                    />
                  </label>

                  <label className="block">
                    <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                      CPF/CNPJ (opcional)
                    </span>
                    <Input
                      value={consumer.cpfCnpj ?? ""}
                      onChange={(e) => setConsumer((p) => ({ ...p, cpfCnpj: e.target.value }))}
                      placeholder="Somente números"
                      disabled={isTransmitting}
                      data-flow={3}
                    />
                  </label>
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  <Toggle
                    checked={isConsumerFinal}
                    onChange={(v) => {
                      setIsConsumerFinal(v);
                      if (v) setConsumer((p) => ({ ...p, name: "Consumidor final" }));
                    }}
                    label="Consumidor final"
                    disabled={isTransmitting}
                    dataFlow={4}
                  />
                  <Toggle
                    checked={!isConsumerFinal}
                    onChange={(v) => setIsConsumerFinal(!v ? true : false)}
                    label="Identificar cliente"
                    disabled={isTransmitting}
                    dataFlow={5}
                  />
                </div>

                <div className="rounded-xl border border-dashed border-border bg-muted/30 px-3 py-3 text-xs text-muted-foreground">
                  Dica: pressione <span className="font-semibold text-foreground">Enter</span> para ir para o próximo
                  campo. Use <span className="font-semibold text-foreground">Shift+Enter</span> para voltar.
                </div>
              </section>
            ) : null}

            {step === "commercial" ? (
              <section className="space-y-4">
                <div className="flex items-center justify-between gap-2">
                  <p className="text-sm font-semibold text-foreground">Condições comerciais</p>
                  <div className="text-xs text-muted-foreground">
                    Total: <span className="font-semibold text-foreground">{formatCurrency(order.total)}</span>
                  </div>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                  <label className="block">
                    <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                      Cupom promocional (opcional)
                    </span>
                    <Input
                      value={coupon}
                      onChange={(e) => setCoupon(e.target.value)}
                      placeholder="Ex.: OTICA10"
                      disabled={isTransmitting}
                      data-flow={1}
                    />
                  </label>
                  <div className="grid grid-cols-2 gap-2">
                    <label className="block">
                      <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                        Desconto (R$)
                      </span>
                      <Input
                        inputMode="decimal"
                        value={toMoneyInput(discountValue)}
                        onChange={(e) => setDiscountValue(parseMoney(e.target.value))}
                        disabled={isTransmitting}
                        data-flow={2}
                      />
                    </label>
                    <label className="block">
                      <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                        Desconto (%)
                      </span>
                      <div className="relative">
                        <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground">
                          <Percent className="h-4 w-4" />
                        </span>
                        <Input
                          inputMode="decimal"
                          value={String(discountPercent)}
                          onChange={(e) => setDiscountPercent(parseFloatSafe(e.target.value))}
                          className="pl-10"
                          disabled={isTransmitting}
                          data-flow={3}
                        />
                      </div>
                    </label>
                  </div>
                </div>

                <div className="rounded-xl border border-border bg-background p-3">
                  <div className="flex items-center justify-between text-sm">
                    <span className="text-muted-foreground">Base (itens)</span>
                    <span className="font-semibold">{formatCurrency(order.baseTotal)}</span>
                  </div>
                  <div className="mt-1 flex items-center justify-between text-sm">
                    <span className="text-muted-foreground">Desconto</span>
                    <span className="font-semibold">- {formatCurrency(order.discount)}</span>
                  </div>
                  <div className="mt-2 flex items-center justify-between">
                    <span className="text-sm font-semibold text-foreground">Total a pagar</span>
                    <span className="text-lg font-semibold text-primary">{formatCurrency(order.total)}</span>
                  </div>
                </div>

                <div className="rounded-2xl border border-border bg-background p-3">
                  <div className="flex items-center justify-between">
                    <p className="text-sm font-semibold text-foreground">Formas de pagamento</p>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() =>
                        setPayments((prev) => [
                          ...prev,
                          { id: `p${Date.now()}`, method: "cash", amount: 0 }
                        ])
                      }
                      disabled={isTransmitting}
                      data-flow={4}
                    >
                      <Plus className="mr-2 h-4 w-4" />
                      Adicionar
                    </Button>
                  </div>

                  <div className="mt-3 space-y-2">
                    {payments.map((p, idx) => (
                      <PaymentRow
                        key={p.id}
                        payment={p}
                        index={idx}
                        onChange={(patch) =>
                          setPayments((prev) => prev.map((x) => (x.id === p.id ? { ...x, ...patch } : x)))
                        }
                        onRemove={() => setPayments((prev) => prev.filter((x) => x.id !== p.id))}
                        disableRemove={payments.length === 1 || isTransmitting}
                        disabled={isTransmitting}
                        dataFlowBase={10 + idx * 3}
                      />
                    ))}
                  </div>

                  <div className="mt-3 grid grid-cols-3 gap-2">
                    <QuickPay
                      label="PIX"
                      icon={<QrCode className="h-4 w-4" />}
                      onClick={() => setPayments([{ id: "p1", method: "pix", amount: order.total }])}
                      disabled={isTransmitting}
                      dataFlow={100}
                    />
                    <QuickPay
                      label="Dinheiro"
                      icon={<Receipt className="h-4 w-4" />}
                      onClick={() => setPayments([{ id: "p1", method: "cash", amount: order.total }])}
                      disabled={isTransmitting}
                      dataFlow={101}
                    />
                    <QuickPay
                      label="Cartão"
                      icon={<CreditCard className="h-4 w-4" />}
                      onClick={() => setPayments([{ id: "p1", method: "debit", amount: order.total }])}
                      disabled={isTransmitting}
                      dataFlow={102}
                    />
                  </div>

                  <div className="mt-3 rounded-xl border border-border bg-muted/30 px-3 py-2 text-sm">
                    <div className="flex items-center justify-between">
                      <span className="text-muted-foreground">Pago</span>
                      <span className="font-semibold text-foreground">{formatCurrency(paySummary.paid)}</span>
                    </div>
                    <div className="mt-1 flex items-center justify-between">
                      <span className="text-muted-foreground">Falta</span>
                      <span className="font-semibold text-foreground">{formatCurrency(paySummary.remaining)}</span>
                    </div>
                    <div className="mt-1 flex items-center justify-between">
                      <span className="text-muted-foreground">Troco</span>
                      <span className="font-semibold text-foreground">{formatCurrency(paySummary.change)}</span>
                    </div>
                  </div>
                </div>
              </section>
            ) : null}

            {step === "review" ? (
              <section className="space-y-4">
                <div className="flex items-center justify-between gap-2">
                  <p className="text-sm font-semibold text-foreground">Confirmação</p>
                  <span className="inline-flex items-center gap-2 rounded-full border border-border bg-background px-3 py-1 text-[11px] font-semibold text-muted-foreground">
                    <BadgeCheck className="h-4 w-4" />
                    NFC-e
                  </span>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                  <Info label="Cliente">
                    {isConsumerFinal ? "Consumidor final" : consumer.name || "—"}
                  </Info>
                  <Info label="CPF/CNPJ">{(consumer.cpfCnpj ?? "").trim() || "—"}</Info>
                  <Info label="Pagamento">
                    {payments
                      .filter((p) => p.amount > 0)
                      .map((p) => `${labelPay(p.method)} ${formatCurrency(p.amount)}`)
                      .join(" · ") || "—"}
                  </Info>
                  <Info label="Desconto">{formatCurrency(order.discount)}</Info>
                </div>

                <div className="rounded-xl border border-border bg-background p-3">
                  <div className="flex items-center justify-between text-sm">
                    <span className="text-muted-foreground">Subtotal (itens)</span>
                    <span className="font-semibold">{formatCurrency(totals.total)}</span>
                  </div>
                  <div className="mt-1 flex items-center justify-between text-sm">
                    <span className="text-muted-foreground">Desconto adicional</span>
                    <span className="font-semibold">- {formatCurrency(order.discount)}</span>
                  </div>
                  <div className="mt-2 flex items-center justify-between">
                    <span className="text-sm font-semibold">Total a transmitir</span>
                    <span className="text-lg font-semibold text-primary">{formatCurrency(order.total)}</span>
                  </div>
                </div>

                <label className="block">
                  <span className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">
                    Observações (fiscal)
                  </span>
                  <textarea
                    value={notes}
                    onChange={(e) => setNotes(e.target.value)}
                    rows={3}
                    disabled={isTransmitting}
                    className={cn(
                      "mt-1 w-full rounded-xl border border-input bg-background px-3 py-2 text-sm text-foreground outline-none ring-ring/20 focus:ring-2",
                      "min-h-[86px] resize-none"
                    )}
                    data-flow={1}
                  />
                </label>

                {error ? (
                  <div className="rounded-xl border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">
                    {error}
                  </div>
                ) : null}
              </section>
            ) : null}
          </div>

          <DialogFooter className="flex items-center justify-between sm:justify-between">
            <div className="flex items-center gap-2">
              <Button variant="outline" onClick={() => onOpenChange(false)} disabled={isTransmitting}>
                Cancelar
              </Button>
            </div>

            <div className="flex items-center gap-2">
              <Button variant="outline" onClick={prevStep} disabled={step === "customer" || isTransmitting}>
                <ArrowLeft className="mr-2 h-4 w-4" />
                Voltar
              </Button>

              {step !== "review" ? (
                <Button onClick={nextStep} disabled={!canNext || isTransmitting}>
                  Avançar
                  <ArrowRight className="ml-2 h-4 w-4" />
                </Button>
              ) : (
                <Button onClick={transmit} disabled={items.length === 0 || isTransmitting}>
                  <Receipt className="mr-2 h-4 w-4" />
                  {isTransmitting ? "Transmitindo..." : "Confirmar e transmitir"}
                </Button>
              )}
            </div>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <CustomerSearchModal
        open={customerModalOpen}
        onOpenChange={(next) => {
          if (isTransmitting) return;
          setCustomerModalOpen(next);
        }}
        onSelect={applyCustomer}
        initialQuery={consumer.name ?? ""}
      />

      <SefazTransmissionStatus
        open={transmissionOpen}
        onOpenChange={setTransmissionOpen}
        state={transmission}
        onBackToEdit={() => {
          // se deu ruim, volta pra etapa comercial ou review
          setStep("review");
        }}
        onNewSale={() => {
          onOpenChange(false);
        }}
      />
    </>
  );
}

function StepPill({ active, index, label }: { active: boolean; index: number; label: string }) {
  return (
    <div
      className={cn(
        "inline-flex items-center gap-2 rounded-full border px-3 py-1 text-[11px] font-semibold",
        active ? "border-primary/30 bg-primary/10 text-primary" : "border-border bg-background text-muted-foreground"
      )}
    >
      <span
        className={cn(
          "grid h-5 w-5 place-items-center rounded-full text-[11px]",
          active ? "bg-primary text-primary-foreground" : "bg-muted text-muted-foreground"
        )}
      >
        {index}
      </span>
      {label}
    </div>
  );
}

function Toggle({
  checked,
  onChange,
  label,
  disabled,
  dataFlow
}: {
  checked: boolean;
  onChange: (v: boolean) => void;
  label: string;
  disabled?: boolean;
  dataFlow: number;
}) {
  return (
    <button
      type="button"
      onClick={() => onChange(!checked)}
      disabled={disabled}
      className={cn(
        "inline-flex items-center gap-2 rounded-xl border px-3 py-2 text-sm font-semibold transition",
        checked
          ? "border-primary/30 bg-primary/10 text-primary"
          : "border-border bg-background text-foreground hover:bg-muted/50"
      )}
      data-flow={dataFlow}
      aria-pressed={checked}
    >
      <span
        className={cn(
          "h-2.5 w-2.5 rounded-full",
          checked ? "bg-primary" : "bg-muted-foreground/30"
        )}
      />
      {label}
    </button>
  );
}

function PaymentRow({
  payment,
  index,
  onChange,
  onRemove,
  disableRemove,
  disabled,
  dataFlowBase
}: {
  payment: NfcePayment;
  index: number;
  onChange: (patch: Partial<NfcePayment>) => void;
  onRemove: () => void;
  disableRemove: boolean;
  disabled?: boolean;
  dataFlowBase: number;
}) {
  return (
    <div className="grid grid-cols-[140px_minmax(0,1fr)_40px] gap-2">
      <select
        value={payment.method}
        onChange={(e) => onChange({ method: e.target.value as NfcePaymentMethod })}
        disabled={disabled}
        className="h-10 w-full rounded-xl border border-input bg-background px-3 text-sm outline-none focus-visible:ring-2 focus-visible:ring-ring"
        data-flow={dataFlowBase}
        aria-label={`Forma de pagamento ${index + 1}`}
      >
        <option value="cash">Dinheiro</option>
        <option value="pix">PIX</option>
        <option value="debit">Débito</option>
        <option value="credit">Crédito</option>
        <option value="store_credit">Crediário</option>
        <option value="other">Outros</option>
      </select>

      <div className="relative">
        <span className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-xs text-muted-foreground">
          R$
        </span>
        <Input
          inputMode="decimal"
          value={toMoneyInput(payment.amount)}
          onChange={(e) => onChange({ amount: parseMoney(e.target.value) })}
          disabled={disabled}
          className="pl-9"
          data-flow={dataFlowBase + 1}
        />
      </div>

      <button
        type="button"
        className="grid h-10 w-10 place-items-center rounded-xl border border-border bg-background text-muted-foreground transition hover:bg-muted/50 disabled:opacity-50"
        onClick={onRemove}
        disabled={disableRemove || disabled}
        data-flow={dataFlowBase + 2}
        aria-label="Remover pagamento"
      >
        <Trash2 className="h-4 w-4" />
      </button>
    </div>
  );
}

function QuickPay({
  label,
  icon,
  onClick,
  disabled,
  dataFlow
}: {
  label: string;
  icon: React.ReactNode;
  onClick: () => void;
  disabled?: boolean;
  dataFlow: number;
}) {
  return (
    <button
      type="button"
      className="flex h-10 items-center justify-center gap-2 rounded-xl border border-border bg-background text-sm font-semibold text-foreground transition hover:bg-muted/50"
      onClick={onClick}
      disabled={disabled}
      data-flow={dataFlow}
    >
      {icon}
      {label}
    </button>
  );
}

function Info({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="rounded-xl border border-border bg-background p-3">
      <p className="text-[11px] font-semibold uppercase tracking-wide text-muted-foreground">{label}</p>
      <p className="mt-1 truncate text-sm font-semibold text-foreground">{children}</p>
    </div>
  );
}

function labelPay(method: NfcePaymentMethod) {
  switch (method) {
    case "cash":
      return "Dinheiro";
    case "pix":
      return "PIX";
    case "debit":
      return "Débito";
    case "credit":
      return "Crédito";
    case "store_credit":
      return "Crediário";
    default:
      return "Outros";
  }
}

function parseMoney(raw: string) {
  const normalized = raw.replace(/[^\d,.-]/g, "").replace(/\./g, "").replace(",", ".");
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

function toMoneyInput(value: number) {
  const v = Number.isFinite(value) ? value : 0;
  return String(v.toFixed(2)).replace(".", ",");
}

function parseFloatSafe(value: string) {
  const normalized = value.replace(/[^\d,.-]/g, "").replace(",", ".");
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

async function wait(ms: number) {
  await new Promise((r) => setTimeout(r, ms));
}

