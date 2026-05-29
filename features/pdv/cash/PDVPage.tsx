"use client";

import { useEffect, useMemo, useRef, useState, Suspense, useCallback } from "react";
import { usePdvSale, type SaleItem } from "@/features/pdv/sale/PdvSaleContext";
import { computeOrderDiscount } from "@/lib/domain/pdv/nfce";
import { computeSaleLine, computeSaleTotals } from "@/lib/domain/pdv/saleMath";
import { safeSetJSON } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";
import { CustomerSearchModal, type CustomerRow } from "@/features/pdv/nfce/components/CustomerSearchModal";
import { ProductSearchModal, type ProductRow } from "@/features/pdv/cash/ProductSearchModal";
import { ProductSearchBar, type ProductSearchRow } from "@/features/pdv/components/ProductSearchBar";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { cn } from "@/utils/cn";
import { motion } from "framer-motion";
import { PDVRightPanel } from "@/features/pdv/cash/PDVRightPanel";
import { FiscalStatusModal } from "@/features/pdv/cash/FiscalStatusModal";
import { DiscountApprovalModal } from "@/components/pdv/discount-approval-modal";
import { toast } from "sonner";
import {
  CreditCard,
  Barcode,
  FileText,
  Minus,
  Plus,
  Receipt,
  Search,
  Trash2,
  UserRound
} from "lucide-react";
import type { NfcePayment, NfcePaymentMethod, NfceConsumer } from "@/lib/domain/pdv/nfce";

type DiscountMode = "value" | "percent";

type CheckoutPayment = NfcePayment & { methodLabel: string };

function digitsOnly(value: string) {
  return String(value ?? "").replace(/\D/g, "");
}

function maskCpfCnpj(value: string) {
  const v = digitsOnly(value);
  if (v.length <= 11) {
    const d = v.slice(0, 11);
    const p1 = d.slice(0, 3);
    const p2 = d.slice(3, 6);
    const p3 = d.slice(6, 9);
    const p4 = d.slice(9, 11);
    if (d.length <= 3) return p1;
    if (d.length <= 6) return `${p1}.${p2}`;
    if (d.length <= 9) return `${p1}.${p2}.${p3}`;
    return `${p1}.${p2}.${p3}-${p4}`;
  }

  const d = v.slice(0, 14);
  const p1 = d.slice(0, 2);
  const p2 = d.slice(2, 5);
  const p3 = d.slice(5, 8);
  const p4 = d.slice(8, 12);
  const p5 = d.slice(12, 14);
  if (d.length <= 2) return p1;
  if (d.length <= 5) return `${p1}.${p2}`;
  if (d.length <= 8) return `${p1}.${p2}.${p3}`;
  if (d.length <= 12) return `${p1}.${p2}.${p3}/${p4}`;
  return `${p1}.${p2}.${p3}/${p4}-${p5}`;
}

function nextLocalSaleNumber() {
  const key = storageKeys.pdvBalcaoDraftsCounter;
  const raw = (typeof window !== "undefined" ? window.localStorage.getItem(key) : null) || "0";
  const current = Number.parseInt(raw, 10);
  const next = Number.isFinite(current) ? current + 1 : 1;
  if (typeof window !== "undefined") window.localStorage.setItem(key, String(next));
  return next;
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

function parseMoney(raw: string) {
  const normalized = raw.replace(/[^\d,.-]/g, "").replace(/\./g, "").replace(",", ".");
  const n = Number.parseFloat(normalized);
  return Number.isFinite(n) ? Math.max(0, n) : 0;
}

export default function PDVPage() {
  const { state, actions, setState } = usePdvSale();

  const [commercialContext, setCommercialContext] = useState<any | null>(null);
  const [commercialContextError, setCommercialContextError] = useState<string | null>(null);

  const effectiveDiscountSummary = useMemo(() => {
    const d = commercialContext?.effectiveDiscount;
    if (!d) return null;

    const discountType = String(d.discountType ?? "");
    const discountValue = d.discountValue;

    let discountLabel: string | null = null;
    if (discountType === "percentage" && typeof discountValue === "number") {
      discountLabel = `${discountValue}%`;
    }
    if (discountType === "fixed_value" && typeof discountValue === "number") {
      discountLabel = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(discountValue);
    }

    return {
      message: String(d.message ?? "Desconto sugerido"),
      source: String(d.source ?? ""),
      specificity: String(d.specificity ?? "general"),
      discountLabel,
      requiresApproval: Boolean(d.requiresApproval)
    };
  }, [commercialContext?.effectiveDiscount]);

  const agreementSummary = useMemo(() => {
    const a = commercialContext?.agreement;
    if (!a) return null;
    const discountType = String(a.discountType ?? "");
    const discountValue = a.discountValue;

    let discountLabel: string | null = null;
    if (discountType === "percentage" && typeof discountValue === "number") {
      discountLabel = `${discountValue}%`;
    }
    if (discountType === "value" && typeof discountValue === "number") {
      discountLabel = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(discountValue);
    }

    return {
      name: String(a.name ?? ""),
      code: a.code ? String(a.code) : null,
      discountLabel,
      requiresAuthorization: Boolean(a.requiresAuthorization),
      requiresCardNumber: Boolean(a.requiresCardNumber),
      cardNumber: a.cardNumber ? String(a.cardNumber) : null,
      validUntil: a.validUntil ? String(a.validUntil) : null
    };
  }, [commercialContext?.agreement]);

  const [customerModalOpen, setCustomerModalOpen] = useState(false);
  const [customerCpfCnpj, setCustomerCpfCnpj] = useState("");
  const [customerLookupQuery, setCustomerLookupQuery] = useState("");
  const [customerNotes, setCustomerNotes] = useState("");

  const [operatorOptions, setOperatorOptions] = useState<Array<{ value: string; label: string; id?: string; sellerProfileId?: string | null }>>([]);
  const [agreementOptions, setAgreementOptions] = useState<Array<{ value: string; label: string }>>([
    { value: "", label: "—" }
  ]);

  const [searchValue, setSearchValue] = useState("");
  const searchRef = useRef<HTMLInputElement>(null);

  const [productModalOpen, setProductModalOpen] = useState(false);
  const [productModalQuery, setProductModalQuery] = useState<string | undefined>(undefined);

  const [fiscalModalOpen, setFiscalModalOpen] = useState(false);
  const [fiscalBootstrapError, setFiscalBootstrapError] = useState<string | null>(null);
  const finalizingRef = useRef(false);

  const [cashSessionError, setCashSessionError] = useState<string | null>(null);

  const [discountMode, setDiscountMode] = useState<DiscountMode>("value");
  const [orderDiscountValue, setOrderDiscountValue] = useState(0);
  const [orderDiscountPercent, setOrderDiscountPercent] = useState(0);
  const [coupon, setCoupon] = useState("");

  const [discountApprovalModalOpen, setDiscountApprovalModalOpen] = useState(false);
  const [discountApprovalLoading, setDiscountApprovalLoading] = useState(false);
  const [pendingDiscountInfo, setPendingDiscountInfo] = useState<{
    discountType: "percentage" | "fixed_value";
    discountValue: number;
    source: string;
    ruleId: string;
  } | null>(null);

  const baseTotals = useMemo(() => computeSaleTotals(state.items), [state.items]);
  const orderTotals = useMemo(() => {
    return computeOrderDiscount({
      baseTotal: baseTotals.total,
      discountValue: discountMode === "value" ? orderDiscountValue : undefined,
      discountPercent: discountMode === "percent" ? orderDiscountPercent : undefined
    });
  }, [baseTotals.total, discountMode, orderDiscountPercent, orderDiscountValue]);

  useEffect(() => {
    let cancelled = false;

    async function boot() {
      setCashSessionError(null);
      try {
        const res = await fetch("/api/finance/cash-sessions/current", { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Não foi possível resolver o caixa atual");

        const cashSessionId = String(payload?.id ?? "");
        const branchId = String(payload?.branchId ?? "");
        if (!cashSessionId) throw new Error("Caixa aberto não retornou id.");
        if (!branchId) throw new Error("Caixa aberto não retornou branchId.");

        let branchName: string | null = null;
        try {
          const bRes = await fetch("/api/branches", { method: "GET" });
          const bPayload = await bRes.json().catch(() => null);
          if (bRes.ok && Array.isArray(bPayload)) {
            const found = (bPayload as any[]).find((b) => String(b?.id ?? "") === branchId);
            branchName = found?.name ?? null;
          }
        } catch {
          // ignore
        }

        if (cancelled) return;
        setState((prev) => ({
          ...prev,
          branch: { ...prev.branch, id: branchId, name: branchName ?? prev.branch.name },
          backend: { ...prev.backend, cashSessionId }
        }));
      } catch (e: any) {
        if (cancelled) return;
        setCashSessionError(e?.message ?? "Abra o caixa antes de finalizar vendas.");
      }
    }

    void boot();
    return () => {
      cancelled = true;
    };
  }, [setState]);

  useEffect(() => {
    let cancelled = false;

    async function bootHeaderData() {
      try {
        const meRes = await fetch("/api/auth/me", { method: "GET" });
        const mePayload = await meRes.json().catch(() => null);
        const me = meRes.ok ? (mePayload?.data ?? mePayload) : null;

        const meId = String(me?.id ?? me?.userId ?? "");
        const meName = String(me?.name ?? me?.fullName ?? me?.username ?? "").trim();

        if (!cancelled && meName) {
          setState((prev) => ({
            ...prev,
            operator: { id: meId || prev.operator.id, name: meName }
          }));
        }

        const usersRes = await fetch("/api/pdv/operators", { method: "GET" });
        const usersPayload = await usersRes.json().catch(() => null);
        const rawItems = Array.isArray(usersPayload?.items)
          ? usersPayload.items
          : Array.isArray(usersPayload?.data?.items)
            ? usersPayload.data.items
            : [];

        const sellers = (rawItems as any[])
          .map((u) => {
            const id = String(u?.id ?? u?.userId ?? "");
            const name = String(u?.name ?? u?.label ?? "").trim();
            const sellerProfileId = u?.sellerProfileId ? String(u.sellerProfileId) : null;
            return { id, value: name, label: name, sellerProfileId };
          })
          .filter((o) => o.value);

        if (!cancelled) {
          const fallback = meName ? [{ id: meId, value: meName, label: meName }] : [];
          setOperatorOptions(sellers.length ? sellers : fallback);
        }
      } catch {
        // ignore
      }

      if (!cancelled) {
        setState((prev) => {
          if (prev.basket.number) return prev;
          const number = nextLocalSaleNumber();
          return { ...prev, basket: { ...prev.basket, number, status: "draft" } };
        });
      }
    }

    void bootHeaderData();
    return () => {
      cancelled = true;
    };
  }, [setState]);

  const [selectedPayments, setSelectedPayments] = useState<CheckoutPayment[]>([]);

  const paymentSummary = useMemo(() => {
    const totalToPay = orderTotals.total;
    const paid = selectedPayments.reduce((acc, p) => acc + (Number.isFinite(p.amount) ? p.amount : 0), 0);
    const remaining = Math.max(0, totalToPay - paid);
    const change = paid > totalToPay ? paid - totalToPay : 0;
    const isSettled = remaining === 0;
    return { totalToPay, paid, remaining, change, isSettled };
  }, [orderTotals.total, selectedPayments]);

  useEffect(() => {
    searchRef.current?.focus();
  }, []);

  useEffect(() => {
    // sincroniza o campo do cabeçalho quando a venda muda,
    // sem sobrescrever enquanto o modal de busca estiver aberto.
    if (customerModalOpen) return;
    setCustomerLookupQuery(state.customer?.name ?? "");
  }, [customerModalOpen, state.customer?.name]);

  useEffect(() => {
    let cancelled = false;

    async function loadCommercialContext() {
      const customerId = String(state.customer?.id ?? "");
      if (!customerId || customerId === "0") {
        if (!cancelled) {
          setCommercialContext(null);
          setCommercialContextError(null);
        }
        return;
      }

      try {
        if (!cancelled) setCommercialContextError(null);
        const res = await fetch(`/api/cadastros/clientes/${customerId}/commercial-context`, { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar regras do cliente");

        if (cancelled) return;
        setCommercialContext(payload);

        const canSell = payload?.canSell !== false;
        if (!canSell) {
          const alerts = Array.isArray(payload?.alerts) ? payload.alerts : [];
          const primary = alerts.find((a: any) => a?.type === "operation_blocked") ?? alerts[0];
          const msg = String(primary?.message ?? "Venda bloqueada para este cliente.");
          toast.error("Venda bloqueada", { description: msg });
        }
      } catch (e: any) {
        if (cancelled) return;
        setCommercialContext(null);
        setCommercialContextError(e?.message ?? "Falha ao carregar regras do cliente");
      }
    }

    void loadCommercialContext();
    return () => {
      cancelled = true;
    };
  }, [state.customer?.id]);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "F2") {
        e.preventDefault();
        setCustomerModalOpen(true);
      }
      if (e.key === "F12") {
        e.preventDefault();
        if (state.items.length > 0) handleFinalize();
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [state.items.length]); // eslint-disable-line react-hooks/exhaustive-deps

  const handleAddFromSearch = () => {
    const q = searchValue.trim();
    if (!q) return;
    void resolveQueryAndAdd(q);
  };

  const handleSelectProduct = (row: ProductRow) => {
    actions.addItemByProduct({
      code: row.id,
      barcode: row.barcode ?? "",
      description: row.name,
      unit: "UN",
      type: "accessory",
      unitPrice: row.price
    });
    setSearchValue("");
    searchRef.current?.focus();
  };

  const resolveQueryAndAdd = useCallback(async (queryRaw: string) => {
    const query = (queryRaw ?? "").trim();
    if (!query) return;

    const url = new URL("/api/stock/balances", window.location.origin);
    url.searchParams.set("page", "1");
    url.searchParams.set("pageSize", "5");
    url.searchParams.set("q", query);

    const res = await fetch(url.toString(), { method: "GET" });
    if (!res.ok) return;
    const data = (await res.json()) as {
      items?: Array<{
        productId: string;
        productName: string;
        sku?: string;
        barcode?: string;
        price?: number;
      }>;
    };

    const items = data.items ?? [];
    if (items.length === 1) {
      const p = items[0]!;
      handleSelectProduct({
        id: p.productId,
        code: p.sku ?? p.productId,
        name: p.productName,
        sku: p.sku,
        barcode: p.barcode,
        price: p.price ?? 0
      });
      return;
    }

    if (items.length > 1) {
      setProductModalQuery(query);
      setProductModalOpen(true);
      return;
    }
  }, [handleSelectProduct]);

  useEffect(() => {
    const bufferRef = { value: "" };
    let lastAt = 0;

    const isEditableTarget = (t: EventTarget | null) => {
      if (!t || !(t instanceof HTMLElement)) return false;
      if (t.isContentEditable) return true;
      const tag = t.tagName.toLowerCase();
      return tag === "input" || tag === "textarea" || tag === "select";
    };

    const onKeyDown = (e: KeyboardEvent) => {
      if (e.defaultPrevented) return;
      if (e.ctrlKey || e.metaKey || e.altKey) return;

      const target = e.target;
      if (isEditableTarget(target) && target !== searchRef.current) return;

      const now = Date.now();
      const delta = now - lastAt;
      lastAt = now;
      if (delta > 60) bufferRef.value = "";

      if (e.key === "Enter") {
        const scanned = bufferRef.value.trim();
        bufferRef.value = "";
        if (!scanned) return;
        e.preventDefault();
        setSearchValue(scanned);
        void resolveQueryAndAdd(scanned);
        return;
      }

      if (e.key === "Escape") {
        bufferRef.value = "";
        return;
      }

      if (e.key.length === 1) {
        bufferRef.value += e.key;
      }
    };

    window.addEventListener("keydown", onKeyDown, true);
    return () => window.removeEventListener("keydown", onKeyDown, true);
  }, [resolveQueryAndAdd]);

  useEffect(() => {
    if (productModalOpen) return;
    setProductModalQuery(undefined);
  }, [productModalOpen]);

  const fetchProductRows = async (q: string): Promise<ProductSearchRow[]> => {
    const term = (q ?? "").trim();
    if (!term) return [];

    const url = new URL("/api/stock/balances", window.location.origin);
    url.searchParams.set("page", "1");
    url.searchParams.set("pageSize", "3");
    url.searchParams.set("q", term);

    const res = await fetch(url.toString(), { method: "GET" });
    if (!res.ok) return [];
    const data = (await res.json()) as {
      items?: Array<{
        productId: string;
        productName: string;
        sku?: string;
        barcode?: string;
        price?: number;
      }>;
    };

    return (data.items ?? []).map((p) => ({
      id: p.productId,
      code: p.sku ?? "",
      barcode: p.barcode,
      name: p.productName,
      sku: p.sku,
      price: p.price ?? 0
    }));
  };

  const handleSelectCustomer = (row: CustomerRow) => {
    setState((prev) => ({
      ...prev,
      customer: { id: row.id, name: row.name }
    }));
    setCustomerCpfCnpj(row.cpf ?? "");
    setCustomerLookupQuery(row.name);
    setCustomerModalOpen(false);
  };

  const togglePayment = (method: NfcePaymentMethod, label: string) => {
    setSelectedPayments((prev) => {
      const exists = prev.some((p) => p.method === method && p.methodLabel === label);
      if (exists) {
        return prev.filter((p) => !(p.method === method && p.methodLabel === label));
      }
      const nextAmount = paymentSummary.remaining > 0 ? paymentSummary.remaining : orderTotals.total;
      return [...prev, { id: `pay_${Date.now()}`, method, amount: nextAmount, methodLabel: label }];
    });
  };

  const handleFinalize = async () => {
    if (finalizingRef.current) return;
    finalizingRef.current = true;
    setFiscalBootstrapError(null);

    if (commercialContext?.canSell === false) {
      const alerts = Array.isArray(commercialContext?.alerts) ? commercialContext.alerts : [];
      const primary = alerts.find((a: any) => a?.type === "operation_blocked") ?? alerts[0];
      const msg = String(primary?.message ?? "Venda bloqueada para este cliente.");
      toast.error("Venda bloqueada", { description: msg });
      finalizingRef.current = false;
      return;
    }

    const consumer: NfceConsumer = {
      name: state.customer?.name ?? "Consumidor final",
      cpfCnpj: digitsOnly(customerCpfCnpj).trim() || undefined
    };

    const draftPayments: NfcePayment[] = selectedPayments.length
      ? selectedPayments.map((p) => ({ id: p.id, method: p.method, amount: p.amount }))
      : [{ id: "p1", method: "pix", amount: orderTotals.total }];

    safeSetJSON(storageKeys.nfceCheckoutDraft, {
      consumer,
      isConsumerFinal: !consumer.cpfCnpj,
      payments: draftPayments,
      coupon,
      discountValue: discountMode === "value" ? orderDiscountValue : 0,
      discountPercent: discountMode === "percent" ? orderDiscountPercent : 0,
      notes: customerNotes
    });

    try {
      const bId = state.branch.id;
      const cashSessionId = state.backend.cashSessionId;
      if (!cashSessionId) throw new Error("Abra o caixa antes de finalizar vendas.");
      if (!bId) throw new Error("Filial não encontrada para o usuário atual.");

      const idempotencyKey = state.backend.idempotencyKey ?? `pdv_${crypto.randomUUID()}`;

      const draftRes = await fetch("/api/sales/draft", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          branchId: bId,
          cashSessionId,
          customerId: state.customer?.id ? state.customer.id : null,
          sellerUserId: state.operator?.id ? state.operator.id : null,
          sellerProfileId: state.operator?.sellerProfileId ? state.operator.sellerProfileId : null,
          type: "sale",
          notes: customerNotes
        })
      });
      const draftPayload = await draftRes.json().catch(() => null);
      if (!draftRes.ok) throw new Error(draftPayload?.message ?? draftPayload?.error?.message ?? "Falha ao criar venda");
      const saleId = String(draftPayload?.id ?? draftPayload?.saleId ?? "");
      if (!saleId) throw new Error("Backend não retornou saleId.");

      for (const it of state.items) {
        const productId = it.productCode;
        const res = await fetch(`/api/sales/${saleId}/items`, {
          method: "POST",
          headers: { "content-type": "application/json" },
          body: JSON.stringify({
            productId,
            quantity: it.qty,
            unitPrice: it.unitPrice,
            description: it.description,
            discountValue: it.discountValue,
            discountPercent: it.discountPercent,
            discountSource: it.discountSource,
            discountRuleId: it.discountRuleId,
            discountApprovedByUserId: it.discountApprovedByUserId
          })
        });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao adicionar item");
      }

      const payRes = await fetch(`/api/sales/${saleId}/payments/set`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          payments: draftPayments.map((p) => ({ method: p.method, amount: p.amount }))
        })
      });
      const payPayload = await payRes.json().catch(() => null);
      if (!payRes.ok) throw new Error(payPayload?.message ?? payPayload?.error?.message ?? "Falha ao definir pagamentos");

      const completeRes = await fetch(`/api/sales/${saleId}/complete`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ idempotencyKey })
      });
      const completePayload = await completeRes.json().catch(() => null);
      if (!completeRes.ok)
        throw new Error(completePayload?.message ?? completePayload?.error?.message ?? "Falha ao finalizar venda");

      setState((prev) => ({
        ...prev,
        backend: {
          ...prev.backend,
          saleId,
          idempotencyKey,
          cashSessionId
        }
      }));

      setFiscalModalOpen(true);
    } catch (e: any) {
      setFiscalBootstrapError(e?.message ?? "Falha ao persistir venda no backend");
      setFiscalModalOpen(true);
    } finally {
      finalizingRef.current = false;
    }
  };

  const finalizeDisabled =
    Boolean(cashSessionError) ||
    !state.backend.cashSessionId ||
    !state.branch.id ||
    commercialContext?.canSell === false;

  const handleApproveDiscount = async (data: {
    managerIdentifier: string;
    password: string;
    reason: string;
  }) => {
    setDiscountApprovalLoading(true);
    try {
      const d = commercialContext?.effectiveDiscount;
      if (!d || !pendingDiscountInfo) throw new Error("Informações do desconto não encontradas");

      const res = await fetch("/api/discount-approvals/approve", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          managerIdentifier: data.managerIdentifier,
          password: data.password,
          reason: data.reason,
          saleId: state.backend.saleId || null,
          discountTableRuleId: d.discountRuleId || null,
          discountTableId: d.discountTableId || null,
          discountAmount: d.discountValue || null,
          discountType: d.discountType || null,
        }),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao aprovar desconto");

      // Aplicar desconto após aprovação
      actions.applySuggestedDiscount({
        discountType: pendingDiscountInfo.discountType,
        discountValue: pendingDiscountInfo.discountValue,
        source: pendingDiscountInfo.source,
        ruleId: pendingDiscountInfo.ruleId,
        approvedByUserId: payload.approvedByUserId,
      });

      toast.success("Desconto aprovado e aplicado aos itens");
    } catch (err: any) {
      toast.error(err?.message ?? "Erro ao aprovar desconto");
      throw err;
    } finally {
      setDiscountApprovalLoading(false);
    }
  };

  const handleRejectDiscount = async (data: {
    managerIdentifier: string;
    password: string;
    reason: string;
  }) => {
    setDiscountApprovalLoading(true);
    try {
      const d = commercialContext?.effectiveDiscount;
      if (!d || !pendingDiscountInfo) throw new Error("Informações do desconto não encontradas");

      const res = await fetch("/api/discount-approvals/reject", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          managerIdentifier: data.managerIdentifier,
          password: data.password,
          reason: data.reason,
          saleId: state.backend.saleId || null,
          discountTableRuleId: d.discountRuleId || null,
          discountTableId: d.discountTableId || null,
          discountAmount: d.discountValue || null,
          discountType: d.discountType || null,
        }),
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao reprovar desconto");

      // Não aplicar desconto após reprovação
      toast.error("Desconto reprovado");
    } catch (err: any) {
      toast.error(err?.message ?? "Erro ao reprovar desconto");
      throw err;
    } finally {
      setDiscountApprovalLoading(false);
    }
  };

  const nfStatus: "ready" | "waiting" | "pending" = customerCpfCnpj.trim() ? "ready" : "waiting";

  return (
    <div className="bg-background p-3 pl-1">
      <div
        className="grid w-full gap-4"
        style={{ gridTemplateColumns: "minmax(0,1fr) 420px" }}
      >
        {/* Centro */}
        <div className="flex min-w-0 flex-col gap-4">
          <SaleHeaderForm
            onOpenCustomer={() => setCustomerModalOpen(true)}
            customerLookupQuery={customerLookupQuery}
            onChangeCustomerLookupQuery={(v) => {
              setCustomerLookupQuery(v);
              setCustomerModalOpen(true);
            }}
            customerCpfCnpj={customerCpfCnpj}
            setCustomerCpfCnpj={setCustomerCpfCnpj}
            operatorOptions={operatorOptions}
            agreementOptions={agreementOptions}
          />

          {commercialContextError ? (
            <div className="rounded-2xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              {commercialContextError}
            </div>
          ) : effectiveDiscountSummary ? (
            <div className="rounded-2xl border border-border bg-white p-4 shadow-sm">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="inline-flex items-center rounded-full bg-primary/10 px-2.5 py-1 text-xs font-semibold text-primary">
                      Desconto sugerido
                    </span>
                    <p className="truncate text-sm font-semibold text-zinc-900">{effectiveDiscountSummary.message}</p>
                  </div>
                  <div className="mt-1 grid grid-cols-1 gap-1 text-xs text-zinc-600">
                    <p>
                      <span className="font-semibold text-zinc-900">Valor:</span> {effectiveDiscountSummary.discountLabel ?? "—"}
                    </p>
                    <p>
                      <span className="font-semibold text-zinc-900">Origem:</span> {effectiveDiscountSummary.source || "—"}
                      <span className="ml-2 text-zinc-500">({effectiveDiscountSummary.specificity})</span>
                    </p>
                  </div>
                </div>

                <div className="flex flex-col items-end gap-2">
                  {effectiveDiscountSummary.requiresApproval ? (
                    <span className="inline-flex items-center rounded-full bg-amber-500/15 px-2.5 py-1 text-xs font-semibold text-amber-700">
                      Requer aprovação
                    </span>
                  ) : null}
                  <Button
                    size="sm"
                    onClick={() => {
                      const d = commercialContext?.effectiveDiscount;
                      if (!d) return;
                      
                      if (effectiveDiscountSummary.requiresApproval) {
                        // Abrir modal de aprovação
                        setPendingDiscountInfo({
                          discountType: d.discountType === "percentage" ? "percentage" : "fixed_value",
                          discountValue: d.discountValue ?? 0,
                          source: d.source ?? "",
                          ruleId: d.discountRuleId ?? "",
                        });
                        setDiscountApprovalModalOpen(true);
                      } else {
                        // Aplicar direto
                        actions.applySuggestedDiscount({
                          discountType: d.discountType === "percentage" ? "percentage" : "fixed_value",
                          discountValue: d.discountValue ?? 0,
                          source: d.source ?? "",
                          ruleId: d.discountRuleId ?? "",
                          approvedByUserId: undefined
                        });
                        toast.success("Desconto aplicado aos itens");
                      }
                    }}
                    disabled={state.items.length === 0}
                  >
                    Aplicar desconto
                  </Button>
                </div>
              </div>
            </div>
          ) : agreementSummary ? (
            <div className="rounded-2xl border border-border bg-white p-4 shadow-sm">
              {agreementSummary.requiresCardNumber && !agreementSummary.cardNumber ? (
                <div className="mb-3 rounded-xl border border-amber-500/40 bg-amber-500/10 px-3 py-2 text-sm text-amber-800">
                  Carteirinha obrigatória não informada. A venda não será bloqueada por enquanto, mas recomendamos preencher antes de finalizar.
                </div>
              ) : null}
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="inline-flex items-center rounded-full bg-primary/10 px-2.5 py-1 text-xs font-semibold text-primary">
                      Convênio
                    </span>
                    <p className="truncate text-sm font-semibold text-zinc-900">
                      {agreementSummary.name}
                      {agreementSummary.code ? ` (${agreementSummary.code})` : ""}
                    </p>
                  </div>
                  <div className="mt-1 grid grid-cols-1 gap-1 text-xs text-zinc-600">
                    <p>
                      <span className="font-semibold text-zinc-900">Desconto sugerido:</span>{" "}
                      {agreementSummary.discountLabel ?? "—"}
                    </p>
                    <p>
                      <span className="font-semibold text-zinc-900">Carteirinha:</span>{" "}
                      {agreementSummary.cardNumber ?? "—"}
                      {agreementSummary.requiresCardNumber && !agreementSummary.cardNumber ? (
                        <span className="ml-2 inline-flex items-center rounded-full bg-amber-500/15 px-2 py-0.5 text-[11px] font-semibold text-amber-700">
                          Obrigatória
                        </span>
                      ) : null}
                    </p>
                    <p>
                      <span className="font-semibold text-zinc-900">Vigência:</span>{" "}
                      {agreementSummary.validUntil ?? "—"}
                    </p>
                  </div>
                </div>

                <div className="flex flex-col items-end gap-2">
                  {agreementSummary.requiresAuthorization ? (
                    <span className="inline-flex items-center rounded-full bg-amber-500/15 px-2.5 py-1 text-xs font-semibold text-amber-700">
                      Exige autorização
                    </span>
                  ) : null}
                  {agreementSummary.requiresCardNumber ? (
                    <span className="inline-flex items-center rounded-full bg-amber-500/15 px-2.5 py-1 text-xs font-semibold text-amber-700">
                      Exige carteirinha
                    </span>
                  ) : null}
                </div>
              </div>
            </div>
          ) : null}

          <ProductSearchBar
            value={searchValue}
            onChange={setSearchValue}
            onSubmit={handleAddFromSearch}
            inputRef={searchRef}
            onOpenProductSearch={() => setProductModalOpen(true)}
            onSelectProduct={(row: ProductSearchRow) => {
              handleSelectProduct({
                id: row.id,
                code: row.code,
                name: row.name,
                sku: row.sku,
                barcode: row.barcode,
                price: row.price
              });
            }}
            fetchProductRows={fetchProductRows}
          />

          <SaleItemsTable
            items={state.items}
            onInc={(id) => {
              const it = state.items.find((x) => x.id === id);
              if (!it) return;
              actions.updateItem(id, { qty: it.qty + 1 });
            }}
            onDec={(id) => {
              const it = state.items.find((x) => x.id === id);
              if (!it) return;
              actions.updateItem(id, { qty: Math.max(1, it.qty - 1) });
            }}
            onUpdateQty={(id, qty) => actions.updateItem(id, { qty })}
            onUpdateDiscount={(id, discountValue) => actions.updateItem(id, { discountValue })}
            onRemove={(id) => actions.removeItem(id)}
          />

          <SalesSummaryBar
            totals={baseTotals}
            orderTotal={orderTotals.total}
            orderDiscountAmount={orderTotals.discount}
            orderDiscount={{
              mode: discountMode,
              discountValue: orderDiscountValue,
              discountPercent: orderDiscountPercent
            }}
            coupon={coupon}
            setCoupon={setCoupon}
            discountMode={discountMode}
            setDiscountMode={setDiscountMode}
            setOrderDiscountValue={setOrderDiscountValue}
            setOrderDiscountPercent={setOrderDiscountPercent}
            notes={customerNotes}
            setNotes={setCustomerNotes}
          />
        </div>

        {/* Painel de pagamento (direito) */}
        <PDVRightPanel
          saleNumber={state.basket.number ? `#${state.basket.number}` : "—"}
          statusLabel={state.basket.status === "draft" ? "Em rascunho" : "Em andamento"}
          customerName={state.customer?.name ?? "Consumidor final"}
          customerCpfCnpj={customerCpfCnpj}
          nfStatus={nfStatus}
          saleTypeLabel={labelSaleType(state.saleType)}
          paymentConditionLabel={state.paymentCondition.label}
          operatorName={state.operator.name}
          items={state.items}
          orderTotal={orderTotals.total}
          orderDiscountAmount={orderTotals.discount}
          totals={baseTotals}
          coupon={coupon}
          paymentSummary={paymentSummary}
          selectedPayments={selectedPayments}
          togglePayment={togglePayment}
          setSelectedPayments={setSelectedPayments}
          onCancel={() => actions.clearItems()}
          onSuspend={() => actions.saveBasketDraft()}
          onSaveBudget={() => actions.saveBasketDraft()}
          onFinalize={handleFinalize}
          finalizeDisabled={finalizeDisabled}
        />
      </div>

      <CustomerSearchModal
        open={customerModalOpen}
        onOpenChange={setCustomerModalOpen}
        onSelect={handleSelectCustomer}
        initialQuery={customerLookupQuery}
      />

      <ProductSearchModal
        open={productModalOpen}
        onOpenChange={setProductModalOpen}
        onSelect={(row) => {
          handleSelectProduct(row);
          setProductModalOpen(false);
        }}
        initialQuery={productModalQuery ?? searchValue}
      />

      <FiscalStatusModal
        open={fiscalModalOpen}
        onOpenChange={setFiscalModalOpen}
        saleId={state.backend.saleId}
        bootstrapError={fiscalBootstrapError}
        onRetry={() => {
          if (cashSessionError) {
            toast.error("Não é possível finalizar", { description: cashSessionError });
            return;
          }
          void handleFinalize();
        }}
      />

      <DiscountApprovalModal
        open={discountApprovalModalOpen}
        onOpenChange={setDiscountApprovalModalOpen}
        onApprove={handleApproveDiscount}
        onReject={handleRejectDiscount}
        isLoading={discountApprovalLoading}
        discountInfo={{
          value: commercialContext?.effectiveDiscount?.discountValue ?? null,
          percentage: commercialContext?.effectiveDiscount?.discountType === "percentage" 
            ? commercialContext?.effectiveDiscount?.discountValue ?? null 
            : null,
          ruleOrigin: commercialContext?.effectiveDiscount?.source ?? "",
          discountType: commercialContext?.effectiveDiscount?.discountType ?? "",
        }}
      />
    </div>
  );
}

function SaleHeaderForm({
  onOpenCustomer,
  customerLookupQuery,
  onChangeCustomerLookupQuery,
  customerCpfCnpj,
  setCustomerCpfCnpj,
  operatorOptions,
  agreementOptions
}: {
  onOpenCustomer: () => void;
  customerLookupQuery: string;
  onChangeCustomerLookupQuery: (v: string) => void;
  customerCpfCnpj: string;
  setCustomerCpfCnpj: (v: string) => void;
  operatorOptions: Array<{ value: string; label: string; id?: string; sellerProfileId?: string | null }>;
  agreementOptions: Array<{ value: string; label: string }>;
}) {
  const { state, setState } = usePdvSale();
  const saleTypeOptions = [
    { value: "cash", label: "Venda à vista" },
    { value: "pix", label: "PIX" },
    { value: "credit", label: "Crédito" },
    { value: "debit", label: "Débito" },
    { value: "agreement", label: "Convênio" }
  ];

  const fieldClass = "h-11 rounded-full bg-zinc-100 border-0 text-zinc-800 placeholder:text-zinc-400";
  const searchFieldClass = `${fieldClass} pr-10`;
  const labelClass = "text-[11px] font-semibold uppercase tracking-wide text-zinc-600";

  return (
    <section className="rounded-2xl border border-zinc-200/80 bg-white p-5 shadow-sm">
      <div className="grid grid-cols-2 gap-4 md:grid-cols-4 lg:grid-cols-6">
        <SearchableSelect
          label="Operador"
          value={state.operator.name}
          options={operatorOptions}
          placeholder="Selecionar operador"
          onChange={(next) => {
            const found = operatorOptions.find((o) => o.value === next) ?? null;
            setState((prev) => ({
              ...prev,
              operator: { id: found?.id ?? prev.operator.id, name: next, sellerProfileId: found?.sellerProfileId ?? null }
            }));
          }}
          inputClassName={searchFieldClass}
          labelClassName={labelClass}
        />
        <SearchableSelect
          label="Empresa"
          value={state.optional?.agreement?.label ?? ""}
          options={agreementOptions}
          placeholder="Opcional"
          onChange={(next) => {
            const selected = agreementOptions.find((o) => o.value === next) ?? null;
            const label = selected?.label ?? next;
            setState((prev) => ({
              ...prev,
              optional: {
                ...prev.optional,
                agreement: next ? { id: next, label } : undefined
              }
            }));
          }}
          inputClassName={searchFieldClass}
          labelClassName={labelClass}
        />
        <label className="block">
          <span className={labelClass}>Nº venda</span>
          <Input
            inputMode="numeric"
            value={state.basket.number ? String(state.basket.number) : ""}
            placeholder="—"
            readOnly
            className={`mt-1 ${fieldClass} cursor-not-allowed bg-zinc-50`}
          />
        </label>
        <label className="block">
          <span className={labelClass}>Cliente</span>
          <div className="relative mt-1">
            <Input
              value={customerLookupQuery}
              onChange={(e) => onChangeCustomerLookupQuery(e.target.value)}
              onFocus={onOpenCustomer}
              placeholder="Buscar cliente"
              className={`${fieldClass} pr-10`}
            />
            <div className="absolute right-3 top-1/2 -translate-y-1/2 text-zinc-400">
              <Search className="h-4 w-4" />
            </div>
          </div>
        </label>
        <SearchableSelect
          label="Tipo de venda"
          value={state.saleType}
          options={saleTypeOptions}
          placeholder="Selecionar tipo"
          onChange={(next) => setState((prev) => ({ ...prev, saleType: next as typeof state.saleType }))}
          inputClassName={searchFieldClass}
          labelClassName={labelClass}
        />
        <label className="block">
          <span className={labelClass}>CPF/CNPJ</span>
          <Input
            value={customerCpfCnpj}
            onChange={(e) => setCustomerCpfCnpj(maskCpfCnpj(e.target.value))}
            placeholder="Ex.: 000.000.000-00"
            className={`mt-1 ${fieldClass}`}
          />
        </label>
      </div>
    </section>
  );
}

function SearchableSelect({
  label,
  value,
  options,
  placeholder,
  onChange,
  inputClassName = "h-11 rounded-2xl pr-10",
  labelClassName = "text-[11px] font-semibold uppercase tracking-wide text-zinc-500"
}: {
  label: string;
  value: string;
  options: Array<{ value: string; label: string }>;
  placeholder?: string;
  onChange: (next: string) => void;
  inputClassName?: string;
  labelClassName?: string;
}) {
  const selected = options.find((o) => o.value === value) ?? null;
  const selectedLabel = selected?.label ?? value;
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState(selectedLabel);
  const wrapRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (!open) setQuery(selectedLabel);
  }, [open, selectedLabel]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return options.slice(0, 8);
    return options.filter((o) => o.label.toLowerCase().includes(q)).slice(0, 8);
  }, [options, query]);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => {
      if (!wrapRef.current) return;
      if (wrapRef.current.contains(e.target as Node)) return;
      setOpen(false);
    };
    document.addEventListener("mousedown", onDown);
    return () => document.removeEventListener("mousedown", onDown);
  }, [open]);

  return (
    <label className="block">
      <span className={labelClassName}>{label}</span>
      <div ref={wrapRef} className="relative mt-1">
        <Input
          value={query}
          onChange={(e) => {
            setQuery(e.target.value);
            setOpen(true);
          }}
          onFocus={() => setOpen(true)}
          placeholder={placeholder}
          autoComplete="off"
          className={inputClassName}
          onKeyDown={(e) => {
            if (e.key === "Enter") {
              const first = filtered[0];
              if (!first) return;
              e.preventDefault();
              onChange(first.value);
              setOpen(false);
              setQuery(first.label);
            }
          }}
        />
        <div className="absolute right-3 top-1/2 -translate-y-1/2 text-zinc-400">
          <Search className="h-4 w-4" />
        </div>
        {open ? (
          <div className="absolute left-0 right-0 z-20 mt-2 overflow-hidden rounded-2xl border border-zinc-200 bg-white shadow-lg">
            {filtered.length === 0 ? (
              <div className="px-3 py-3 text-sm font-semibold text-zinc-500">Nenhum resultado</div>
            ) : (
              <div className="max-h-56 overflow-auto">
                {filtered.map((o) => (
                  <button
                    key={o.value}
                    type="button"
                    className="flex w-full items-center justify-between gap-3 px-3 py-2 text-left text-sm font-semibold transition hover:bg-amber-50"
                    onClick={() => {
                      onChange(o.value);
                      setOpen(false);
                      setQuery(o.label);
                    }}
                  >
                    <span className="truncate">{o.label}</span>
                    {o.value === value ? <span className="h-2 w-2 rounded-full bg-amber-500" /> : null}
                  </button>
                ))}
              </div>
            )}
          </div>
        ) : null}
      </div>
    </label>
  );
}

function SaleItemsTable({
  items,
  onInc,
  onDec,
  onUpdateQty,
  onUpdateDiscount,
  onRemove,
  onRemoveAppliedDiscount
}: {
  items: SaleItem[];
  onInc: (id: string) => void;
  onDec: (id: string) => void;
  onUpdateQty: (id: string, qty: number) => void;
  onUpdateDiscount: (id: string, discountValue: number) => void;
  onRemove: (id: string) => void;
  onRemoveAppliedDiscount?: (id: string) => void;
}) {
  const totals = useMemo(() => computeSaleTotals(items), [items]);
  const [discountMode, setDiscountMode] = useState<"value" | "percent">("value");

  return (
    <section className="flex min-h-[420px] flex-col rounded-[26px] bg-white shadow-sm ring-1 ring-border">
      <div className="flex items-center justify-between gap-3 p-4">
        <div>
          <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Itens da venda</p>
          <p className="mt-1 text-sm font-semibold text-zinc-900">
            {items.length} item(ns) · Subtotal <span className="text-amber-600">{formatCurrency(totals.subtotal)}</span>
          </p>
        </div>
        <span className="rounded-full bg-amber-500/10 px-3 py-1 text-[11px] font-semibold text-amber-700 ring-1 ring-amber-500/20">
          Total {formatCurrency(totals.total)}
        </span>
      </div>

      <div className="min-h-0 flex-1 overflow-auto">
        <table className="w-full border-collapse">
          <thead className="sticky top-0 z-10 bg-white">
            <tr className="border-b border-zinc-200">
              <th className="w-[56px] px-4 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Foto</th>
              <th className="px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Item</th>
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Categoria</th>
              <th className="w-[70px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Olho</th>
              <th className="w-[90px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Qtd</th>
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
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Vlr un.</th>
              <th className="w-[120px] px-2 py-3 text-left text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Subtotal</th>
              <th className="w-[64px] px-4 py-3 text-right text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Ação</th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={9} className="px-4 py-8 text-center text-sm font-semibold text-muted-foreground">
                  Nenhum item lançado. Use o campo de busca para adicionar.
                </td>
              </tr>
            ) : (
              items.map((i) => {
                const cat = productCategoryFromItem(i);
                return (
                  <tr key={i.id} className="border-b border-zinc-100 hover:bg-amber-50/20">
                    <td className="px-4 py-3">
                      <motion.div
                        whileHover={{ scale: 1.03 }}
                        transition={{ duration: 0.15 }}
                        className={cn(
                          "h-11 w-11 rounded-2xl bg-gradient-to-b ring-1 flex items-center justify-center",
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
                            const n = Math.max(1, parseInt(e.target.value.replace(/[^\d]/g, ""), 10) || 1);
                            onUpdateQty(i.id, n);
                          }}
                          className="h-9 w-[66px] rounded-2xl text-center font-semibold"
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
                        {i.discountSource && onRemoveAppliedDiscount ? (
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
                        return <span className="text-sm font-semibold text-amber-700">{formatCurrency(line.total)}</span>;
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
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}

function SalesSummaryBar({
  totals,
  orderTotal,
  orderDiscountAmount,
  orderDiscount,
  coupon,
  setCoupon,
  discountMode,
  setDiscountMode,
  setOrderDiscountValue,
  setOrderDiscountPercent,
  notes,
  setNotes
}: {
  totals: ReturnType<typeof computeSaleTotals>;
  orderTotal: number;
  orderDiscountAmount: number;
  orderDiscount: { mode: DiscountMode; discountValue: number; discountPercent: number };
  coupon: string;
  setCoupon: (v: string) => void;
  discountMode: DiscountMode;
  setDiscountMode: (m: DiscountMode) => void;
  setOrderDiscountValue: (n: number) => void;
  setOrderDiscountPercent: (n: number) => void;
  notes: string;
  setNotes: (v: string) => void;
}) {
  return (
    <section className="rounded-[26px] bg-white p-4 shadow-sm ring-1 ring-border">
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[1fr_280px]">
        <div>
          <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
            <Metric label="Subtotal" value={formatCurrency(totals.subtotal)} accent="text-foreground" />
            <Metric
              label="Desconto total"
              value={formatCurrency(totals.discountTotal + orderDiscountAmount)}
              accent="text-primary"
            />
            <Metric label="Taxas" value={formatCurrency(0)} muted />
            <Metric label="Total geral" value={formatCurrency(orderTotal)} accent="text-primary" big />
          </div>

          <label className="mt-4 block">
            <span className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Observações da venda</span>
            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              rows={3}
              placeholder="Ex.: cliente pediu entrega com ajuste da armação"
              className="mt-1 min-h-[88px] w-full resize-none rounded-2xl border border-border bg-white px-3 py-2 text-sm shadow-sm outline-none focus:ring-2 focus:ring-primary/30"
            />
          </label>
        </div>

        <div className="rounded-[22px] bg-white px-4 py-4 shadow-sm ring-1 ring-border">
          <div className="flex items-center justify-between">
            <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Cupom / Desconto</p>
            <span className="rounded-full bg-primary/15 px-2.5 py-1 text-[11px] font-semibold text-primary ring-1 ring-primary/25">
              Laranja
            </span>
          </div>

          <div className="mt-3 flex gap-2">
            <Toggle
              active={discountMode === "value"}
              onClick={() => setDiscountMode("value")}
              label="Valor (R$)"
            />
            <Toggle
              active={discountMode === "percent"}
              onClick={() => setDiscountMode("percent")}
              label="%"
            />
          </div>

          <div className="mt-3">
            <Input
              value={coupon}
              onChange={(e) => setCoupon(e.target.value)}
              placeholder="Cupom promocional"
              className="h-10 rounded-2xl border-border bg-white text-foreground placeholder:text-zinc-400"
            />
          </div>

          <div className="mt-3">
            {discountMode === "value" ? (
              <Input
                inputMode="decimal"
                value={orderDiscount.discountValue ? String(orderDiscount.discountValue).replace(".", ",") : ""}
                onChange={(e) => setOrderDiscountValue(parseMoney(e.target.value))}
                placeholder="Desconto em valor (R$)"
                className="h-10 rounded-2xl border-border bg-white text-foreground placeholder:text-zinc-400 text-center"
              />
            ) : (
              <Input
                inputMode="decimal"
                value={orderDiscount.discountPercent ? String(orderDiscount.discountPercent) : ""}
                onChange={(e) => setOrderDiscountPercent(parseMoney(e.target.value))}
                placeholder="Desconto em %"
                className="h-10 rounded-2xl border-border bg-white text-foreground placeholder:text-zinc-400 text-center"
              />
            )}
          </div>
        </div>
      </div>
    </section>
  );
}

function Metric({ label, value, accent, muted, big }: { label: string; value: string; accent?: string; muted?: boolean; big?: boolean }) {
  return (
    <div className="rounded-2xl bg-white p-3 ring-1 ring-zinc-200/70">
      <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">{label}</p>
      <p
        className={cn(
          "mt-2 font-semibold",
          big ? "text-lg" : "text-sm",
          muted ? "text-zinc-500" : accent ?? "text-zinc-900"
        )}
      >
        {value}
      </p>
    </div>
  );
}

function Toggle({ active, onClick, label }: { active: boolean; onClick: () => void; label: string }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className={cn(
        "flex-1 rounded-2xl px-3 py-2 text-sm font-semibold ring-1",
        active ? "bg-amber-500 text-black ring-amber-500/30" : "bg-zinc-50 text-zinc-700 ring-zinc-200 hover:bg-zinc-100"
      )}
    >
      {label}
    </button>
  );
}

function PaymentCheckoutPanel({
  items,
  orderTotal,
  orderDiscountAmount,
  totals,
  coupon,
  paymentSummary,
  selectedPayments,
  togglePayment,
  setSelectedPayments,
  customerName,
  saleNumber,
  operatorName,
  statusLabel,
  onCancel,
  onSuspend,
  onSaveBudget,
  onFinalize
}: {
  items: SaleItem[];
  orderTotal: number;
  orderDiscountAmount: number;
  totals: ReturnType<typeof computeSaleTotals>;
  coupon: string;
  paymentSummary: { totalToPay: number; paid: number; remaining: number; change: number; isSettled: boolean };
  selectedPayments: CheckoutPayment[];
  togglePayment: (method: NfcePaymentMethod, label: string) => void;
  setSelectedPayments: React.Dispatch<React.SetStateAction<CheckoutPayment[]>>;
  customerName: string;
  saleNumber: string;
  operatorName: string;
  statusLabel: string;
  onCancel: () => void;
  onSuspend: () => void;
  onSaveBudget: () => void;
  onFinalize: () => void;
}) {
  return (
    <aside className="flex min-w-0 flex-col gap-4">
      <div className="rounded-[26px] bg-card p-4 shadow-sm ring-1 ring-border">
        <div className="flex items-start justify-between gap-3">
          <div>
            <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Venda</p>
            <p className="mt-1 text-sm font-semibold text-zinc-900">Resumo & Pagamento</p>
            <p className="mt-1 text-sm text-zinc-500">{saleNumber}</p>
            <p className="mt-1 text-[11px] text-zinc-600">
              Cliente: <span className="font-semibold text-zinc-900">{customerName}</span>
            </p>
            <p className="mt-1 text-[11px] text-zinc-600">
              Vendedor: <span className="font-semibold text-zinc-900">{operatorName}</span>
            </p>
          </div>
          <span className="rounded-full bg-primary/10 px-3 py-1 text-[11px] font-semibold text-primary ring-1 ring-primary/20">
            {statusLabel} · {paymentSummary.isSettled ? "Pagamento ok" : "Aguardando"}
          </span>
        </div>

        <div className="mt-4 grid grid-cols-1 gap-3">
          <div className="rounded-2xl bg-white p-3 ring-1 ring-zinc-200/80">
            <Row label="Subtotal" value={formatCurrency(totals.subtotal)} />
            <Row label="Desconto" value={`- ${formatCurrency(totals.discountTotal + orderDiscountAmount)}`} />
            <Row label="Acréscimos" value={formatCurrency(0)} />
            <div className="mt-3 flex items-center justify-between">
              <span className="text-sm font-semibold text-zinc-900">TOTAL</span>
              <span className="text-lg font-extrabold text-primary">{formatCurrency(orderTotal)}</span>
            </div>
          </div>

          <div className="rounded-2xl bg-white p-3 ring-1 ring-zinc-200/80">
            <Row label="Pago" value={formatCurrency(paymentSummary.paid)} />
            <Row label="Restante" value={formatCurrency(paymentSummary.remaining)} />
            <Row label="Troco" value={formatCurrency(paymentSummary.change)} />
          </div>
        </div>

        <div className="rounded-[22px] bg-white p-3 ring-1 ring-zinc-200">
          <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Itens</p>
          <div className="mt-2 max-h-[18vh] space-y-2 overflow-auto pr-1">
            {items.length === 0 ? (
              <p className="text-sm font-semibold text-zinc-500">—</p>
            ) : (
              items.slice(0, 8).map((i) => (
                <div key={i.id} className="flex items-start justify-between gap-2">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-zinc-900">
                      {i.qty}x {i.description}
                    </p>
                    <p className="mt-1 truncate text-[11px] font-semibold text-zinc-500">{productCategoryFromItem(i).category}</p>
                  </div>
                  <p className="whitespace-nowrap text-sm font-semibold text-amber-700">{formatCurrency(computeSaleLine(i).total)}</p>
                </div>
              ))
            )}
          </div>
          {items.length > 8 ? <p className="mt-2 text-[11px] font-semibold text-zinc-500">+{items.length - 8} outros</p> : null}
        </div>

        {coupon ? (
          <div className="mt-3 rounded-2xl bg-amber-500/10 p-3 ring-1 ring-amber-500/20">
            <p className="text-[11px] font-semibold uppercase tracking-wide text-amber-800">Cupom</p>
            <p className="mt-1 text-sm font-semibold text-amber-800">{coupon}</p>
          </div>
        ) : null}
      </div>

      <div className="rounded-[26px] bg-card p-4 shadow-sm ring-1 ring-border">
        <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Formas de pagamento</p>

        <div className="mt-3 grid grid-cols-2 gap-2">
          {[
            { method: "cash" as const, label: "Dinheiro" },
            { method: "pix" as const, label: "PIX" },
            { method: "credit" as const, label: "Crédito" },
            { method: "debit" as const, label: "Débito" },
            { method: "other" as const, label: "Convênio" },
            { method: "other" as const, label: "Boleto" },
            { method: "store_credit" as const, label: "Fiado" },
            { method: "other" as const, label: "Cheque" }
          ].map((m) => {
            const active = selectedPayments.some((p) => p.method === m.method);
            return (
              <button
                key={m.label}
                type="button"
                onClick={() => togglePayment(m.method, m.label)}
                className={cn(
                  "flex items-center justify-between gap-2 rounded-2xl px-3 py-2 text-sm font-semibold ring-1 transition",
                  active ? "bg-primary text-primary-foreground ring-primary/30" : "bg-background text-foreground ring-border hover:bg-primary/5"
                )}
              >
                <span>{m.label}</span>
                <span className={cn("h-2 w-2 rounded-full", active ? "bg-primary" : "bg-primary/40")} />
              </button>
            );
          })}
        </div>

        {selectedPayments.length > 0 ? (
          <div className="mt-3 space-y-2">
            {selectedPayments.map((p) => (
              <div key={p.id} className="flex items-center justify-between gap-2">
                <span className="text-sm font-semibold text-zinc-700">{labelMethod(p.method)}</span>
                <Input
                  inputMode="decimal"
                  value={String(p.amount).replace(".", ",")}
                  onChange={(e) => {
                    const amount = parseMoney(e.target.value);
                    setSelectedPayments((prev) => prev.map((x) => (x.id === p.id ? { ...x, amount } : x)));
                  }}
                  className="h-10 w-[160px] rounded-2xl text-center font-semibold"
                />
              </div>
            ))}
          </div>
        ) : (
          <p className="mt-3 text-sm text-zinc-500">Selecione uma forma para começar.</p>
        )}
      </div>

      <div className="rounded-[26px] bg-card p-4 shadow-sm ring-1 ring-border">
        <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Ações</p>

        <div className="mt-3 grid grid-cols-2 gap-2">
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onCancel}>
            Cancelar
          </Button>
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onSuspend}>
            Suspender Venda
          </Button>
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onSaveBudget}>
            Salvar Orçamento
          </Button>
          <Button
            className="h-11 rounded-2xl bg-primary text-primary-foreground hover:bg-primary/90"
            onClick={onFinalize}
            disabled={orderTotal <= 0}
          >
            Finalizar Venda
          </Button>
        </div>
      </div>
    </aside>
  );
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex items-center justify-between text-sm">
      <span className="text-zinc-600">{label}</span>
      <span className="font-semibold text-zinc-900">{value}</span>
    </div>
  );
}

function labelMethod(method: NfcePaymentMethod) {
  switch (method) {
    case "cash":
      return "Dinheiro";
    case "pix":
      return "PIX";
    case "debit":
      return "Cartão Débito";
    case "credit":
      return "Cartão Crédito";
    case "store_credit":
      return "Crédito Loja";
    default:
      return "Outros";
  }
}

function labelSaleType(type: string) {
  switch (type) {
    case "cash":
      return "Venda à vista";
    case "credit":
      return "Crédito";
    case "debit":
      return "Débito";
    case "pix":
      return "PIX";
    case "agreement":
      return "Convênio";
    default:
      return type;
  }
}

function formatCurrency(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

