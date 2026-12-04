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
import { LaboratorySelectionModal } from "@/features/pdv/components/LaboratorySelectionModal";
import { DiscountApprovalModal } from "@/components/pdv/discount-approval-modal";
import { toast } from "sonner";
import { apiFetch } from "@/lib/apiFetch";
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
  if (typeof window === "undefined") return 1;
  const activeKey = "pdv_balcao_active_draft_number";
  const activeVal = window.localStorage.getItem(activeKey);
  if (activeVal) {
    const num = Number.parseInt(activeVal, 10);
    if (Number.isFinite(num) && num > 0) {
      return num;
    }
  }

  const key = storageKeys.pdvBalcaoDraftsCounter;
  const raw = window.localStorage.getItem(key) || "0";
  const current = Number.parseInt(raw, 10);
  const next = Number.isFinite(current) ? current + 1 : 1;
  window.localStorage.setItem(key, String(next));
  window.localStorage.setItem(activeKey, String(next));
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

export interface PdvModeConfig {
  mode: "COUNTER" | "PDV" | "NFCE" | "QUOTE";
  label: string;
  accent: string;
  requiresFiscalEmission: boolean;
  requiresCashSession?: boolean;
}

export interface PdvCapabilities {
  canAccess: boolean;
  fiscalConfigured: boolean;
  fiscalEmissionAvailable: boolean;
  canFinalize: boolean;
  blockedReason?: string;
}

export function PdvWorkspace({
  modeConfig,
  capabilities
}: {
  modeConfig: PdvModeConfig;
  capabilities: PdvCapabilities;
}) {
  const { state, actions, setState } = usePdvSale();

  const [commercialContext, setCommercialContext] = useState<any | null>(null);
  const [commercialContextError, setCommercialContextError] = useState<string | null>(null);
  const [labModalOpen, setLabModalOpen] = useState(false);
  const [fiscalModalOpen, setFiscalModalOpen] = useState(false);
  const [fiscalBootstrapError, setFiscalBootstrapError] = useState<string | null>(null);
  const [completedSaleId, setCompletedSaleId] = useState<string | null>(null);
  const finalizingRef = useRef(false);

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

  const [basketDrafts, setBasketDrafts] = useState<any[]>([]);

  useEffect(() => {
    // Carrega rascunhos de cestas apenas no client após montar, prevenindo hydration mismatch
    setBasketDrafts(actions.listBasketDrafts());
  }, [actions]);

  const [operatorOptions, setOperatorOptions] = useState<Array<{ value: string; label: string; id?: string; sellerProfileId?: string | null }>>([]);
  const [agreementOptions, setAgreementOptions] = useState<Array<{ value: string; label: string }>>([
    { value: "", label: "—" }
  ]);

  const [searchValue, setSearchValue] = useState("");
  const searchRef = useRef<HTMLInputElement>(null);

  const [productModalOpen, setProductModalOpen] = useState(false);
  const [productModalQuery, setProductModalQuery] = useState<string | undefined>(undefined);

  const [pullOsDrawerOpen, setPullOsDrawerOpen] = useState(false);
  const [readyOsList, setReadyOsList] = useState<any[]>([]);
  const [loadingReadyOs, setLoadingReadyOs] = useState(false);
  const [selectedOsPreview, setSelectedOsPreview] = useState<any | null>(null);
  const [pullOsSearchQuery, setPullOsSearchQuery] = useState("");

  const fetchReadyOrders = async () => {
    setLoadingReadyOs(true);
    try {
      const branchId = state.branch.id || "00000000-0000-0000-0000-000000000000";
      const data = await apiFetch<any[]>(`/api/v1/branches/${branchId}/optical-service-orders/ready-for-checkout`);
      setReadyOsList(data || []);
    } catch (e: any) {
      toast.error("Erro ao carregar Ordens de Serviço prontas");
    } finally {
      setLoadingReadyOs(false);
    }
  };

  const loadOsPreview = async (osId: string) => {
    try {
      const branchId = state.branch.id || "00000000-0000-0000-0000-000000000000";
      const preview = await apiFetch<any>(`/api/v1/branches/${branchId}/optical-service-orders/${osId}/checkout-preview`);
      setSelectedOsPreview(preview);
    } catch (e: any) {
      toast.error(e?.message || "Erro ao carregar prévia da OS");
    }
  };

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
      if (modeConfig.requiresCashSession === false) {
        setCashSessionError(null);
        return;
      }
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
          cashRegisterStatus: "open",
          branch: { ...prev.branch, id: branchId, name: branchName ?? prev.branch.name },
          backend: { ...prev.backend, cashSessionId }
        }));
      } catch (e: any) {
        if (cancelled) return;
        setState((prev) => ({
          ...prev,
          cashRegisterStatus: "closed"
        }));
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

        try {
          const lastNumRes = await fetch("/api/sales/last-number", { method: "GET" });
          if (lastNumRes.ok) {
            const lastNumData = await lastNumRes.json();
            const nextNum = Number(lastNumData?.nextSaleNumber ?? 1);
            if (!cancelled && Number.isFinite(nextNum) && nextNum > 0) {
              setState((prev) => ({
                ...prev,
                basket: { ...prev.basket, number: nextNum, status: "draft" }
              }));
              return;
            }
          }
        } catch {
          // fallback
        }

        if (!cancelled) {
          setState((prev) => {
            if (prev.basket.number) return prev;
            const number = nextLocalSaleNumber();
            return { ...prev, basket: { ...prev.basket, number, status: "draft" } };
          });
        }
      } catch {
        // ignore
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
      id: row.id,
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

    try {
      const data = await apiFetch<{
        items?: Array<{
          productId: string;
          productName: string;
          sku?: string;
          barcode?: string;
          price?: number;
        }>;
      }>("/api/stock/balances", {
        query: { page: "1", pageSize: "5", q: term }
      });

      return (data.items ?? []).map((p) => ({
        id: p.productId,
        code: p.sku ?? "",
        barcode: p.barcode,
        name: p.productName,
        sku: p.sku,
        price: p.price ?? 0
      }));
    } catch (error) {
      console.error("Error fetching product rows:", error);
      return [];
    }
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
    
    if (!capabilities.canFinalize) {
      toast.error(capabilities.blockedReason || "Ação não permitida.");
      return;
    }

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

    const draftPayments: NfcePayment[] = selectedPayments.map((p) => ({ id: p.id, method: p.method, amount: p.amount }));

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

      if (draftPayments.length === 0) throw new Error("Informe o pagamento efetivamente recebido.");
      if (draftPayments.some(p => p.method === "store_credit")) throw new Error("Crediário requer integração financeira específica.");
      const draftId = state.backend.saleId ?? crypto.randomUUID();
      const idempotencyKey = state.backend.idempotencyKey ?? `pdv_${draftId}`;
      setState(prev => ({ ...prev, backend: { ...prev.backend, saleId: draftId, idempotencyKey } }));
      const validId = (value?: string | null) => value && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value) ? value : null;

      const draftRes = await fetch("/api/sales/draft", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          draftId,
          branchId: bId,
          cashSessionId,
          customerId: validId(state.customer?.id),
          sellerUserId: state.operator?.id ? state.operator.id : null,
          sellerProfileId: validId(state.operator?.sellerProfileId),
          type: "sale",
          notes: customerNotes
        })
      });
      const draftPayload = await draftRes.json().catch(() => null);
      if (!draftRes.ok) throw new Error(draftPayload?.message ?? draftPayload?.error?.message ?? "Falha ao criar venda");
      const saleId = String(draftPayload?.id ?? draftPayload?.saleId ?? "");
      if (!saleId) throw new Error("Backend não retornou saleId.");

      if (draftPayload?.status !== "completed") {
      const res = await fetch(`/api/sales/${saleId}/items/set`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ orderDiscountAmount: Math.round(orderTotals.discount*100)/100, items: state.items.map(it => ({
          productId: it.productCode,
          quantity: it.qty,
          unitPrice: it.unitPrice,
          description: it.description,
          discountPercentage: it.discountPercent || (it.qty * it.unitPrice > 0 ? (it.discountValue || 0) * 100 / (it.qty * it.unitPrice) : 0),
          discountSource: it.discountSource,
          discountRuleId: it.discountRuleId,
          discountApprovedByUserId: it.discountApprovedByUserId
        })) })
      });
      const itemPayload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(itemPayload?.message ?? "Falha ao registrar itens");
      const payRes = await fetch(`/api/sales/${saleId}/payments/set`, {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          payments: draftPayments.map((p) => ({ method: p.method === "debit" || p.method === "credit" ? "card" : p.method, amount: p.amount }))
        })
      });
      const payPayload = await payRes.json().catch(() => null);
      if (!payRes.ok) throw new Error(payPayload?.message ?? payPayload?.error?.message ?? "Falha ao definir pagamentos");

      const completeRes = await fetch(`/api/sales/${saleId}/complete`, {
        method: "POST",
        headers: {
          "content-type": "application/json",
          "Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify({ idempotencyKey })
      });
      const completePayload = await completeRes.json().catch(() => null);
      if (!completeRes.ok)
        throw new Error(completePayload?.message ?? completePayload?.error?.message ?? "Falha ao finalizar venda");
      }

      setState((prev) => ({
        ...prev,
        backend: {
          ...prev.backend,
          saleId,
          idempotencyKey,
          cashSessionId
        }
      }));

      setCompletedSaleId(saleId);

      // Verifica se a venda contém itens óticos (lentes, armações)
      const hasOptical = state.items.some(
        (it) => it.itemType === "lens" || it.itemType === "frame"
      );

      if (hasOptical) {
        setLabModalOpen(true);
      } else {
        setFiscalModalOpen(true);
      }
    } catch (e: any) {
      setFiscalBootstrapError(e?.message ?? "Falha ao persistir venda no backend");
      setFiscalModalOpen(true);
    } finally {
      finalizingRef.current = false;
    }
  };

  const handleConfirmWorkOrder = async (data: {
    laboratoryId: string;
    laboratoryName: string;
    promisedDate: string;
    notes?: string;
  }) => {
    try {
      const res = await fetch("/api/work-orders", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          branchId: state.branch.id,
          saleId: completedSaleId,
          customerId: state.customer?.id !== "0" ? state.customer?.id : null,
          customerName: state.customer?.name ?? "Consumidor",
          laboratoryId: data.laboratoryId,
          laboratoryName: data.laboratoryName,
          promisedDate: data.promisedDate,
          notes: data.notes,
          items: state.items.map((it) => ({
            productId: it.productCode,
            description: it.description,
            quantity: it.qty,
            itemType: it.itemType
          }))
        })
      });
      if (res.ok) {
        toast.success("Ordem de Serviço criada e enviada ao laboratório!", {
          description: `Entrega prometida para ${new Date(data.promisedDate).toLocaleDateString("pt-BR")}`
        });
      } else {
        const errJson = await res.json().catch(() => null);
        toast.error("OS não pôde ser gerada no backend", {
          description: errJson?.message || "O fluxo fiscal seguirá normalmente."
        });
      }
    } catch (err: any) {
      console.error("Erro ao criar OS:", err);
    } finally {
      setLabModalOpen(false);
      setFiscalModalOpen(true);
    }
  };

  const handleSaveQuote = async () => {
    if (finalizingRef.current) return;
    
    if (state.items.length === 0) {
      toast.error("Adicione itens para criar um orçamento.");
      return;
    }

    finalizingRef.current = true;
    try {
      const itemsPayload = state.items.map(it => ({
        ProductId: it.productCode,
        ProductVariantId: null, // PdvSaleItem currently maps variant to productCode in backend? For now keeping it simple as there is no specific variantId in PdvSaleItem
        Quantity: it.qty,
      }));

      // Find the first payment mapped if any (for snapshot purposes only)
      const paymentTerm = selectedPayments.length > 0 ? selectedPayments.map(p => p.methodLabel).join(", ") : undefined;

      const payload = {
        CustomerId: state.customer?.id && state.customer.id !== "0" ? state.customer.id : null,
        ProspectName: state.customer?.id && state.customer.id !== "0" ? null : (state.customer?.name ?? "Consumidor"),
        SellerId: state.operator?.id,
        ValidUntil: new Date(Date.now() + 15 * 24 * 60 * 60 * 1000).toISOString(), // 15 days from now
        PaymentTerms: paymentTerm,
        ExternalObservation: customerNotes,
        Items: itemsPayload
      };

      const res = await fetch("/api/quotes", {
        method: "POST",
        headers: {
          "content-type": "application/json",
          "Idempotency-Key": `quote_${crypto.randomUUID()}`
        },
        body: JSON.stringify(payload)
      });
      
      const responseData = await res.json().catch(() => null);
      if (!res.ok) {
        throw new Error(responseData?.message ?? responseData?.error?.message ?? "Falha ao salvar orçamento");
      }

      toast.success("Orçamento salvo com sucesso!");
      
      // Redirect to orcamentos list
      window.location.href = "/comercial/orcamentos";
    } catch (e: any) {
      toast.error(e?.message ?? "Ocorreu um erro ao salvar o orçamento.");
    } finally {
      finalizingRef.current = false;
    }
  };

  const finalizeDisabled =
    (modeConfig.requiresCashSession !== false && (Boolean(cashSessionError) || !state.backend.cashSessionId || !state.branch.id)) ||
    commercialContext?.canSell === false;

  const ensureDiscountDraft = async () => {
    const draftId=state.backend.saleId??crypto.randomUUID();
    const idempotencyKey=state.backend.idempotencyKey??`pdv_${draftId}`;
    const validId=(v?:string|null)=>v&&/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(v)?v:null;
    if(!state.backend.cashSessionId || !validId(state.branch.id))throw new Error("Abra o caixa e selecione uma filial.");
    const res=await fetch("/api/sales/draft",{method:"POST",headers:{"content-type":"application/json"},body:JSON.stringify({draftId,branchId:state.branch.id,cashSessionId:state.backend.cashSessionId,customerId:validId(state.customer?.id),sellerProfileId:validId(state.operator?.sellerProfileId),notes:customerNotes})});
    const payload=await res.json().catch(()=>null);
    if(!res.ok || payload?.status!=="draft")throw new Error(payload?.message??"Não foi possível preparar a venda.");
    setState(prev=>({...prev,backend:{...prev.backend,saleId:draftId,idempotencyKey}}));
    return draftId;
  };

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
          saleId: await ensureDiscountDraft(),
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
          saleId: await ensureDiscountDraft(),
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
            isCounterMode={modeConfig.mode === "COUNTER"}
            onOpenPullOs={() => {
              void fetchReadyOrders();
              setPullOsDrawerOpen(true);
            }}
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
            drafts={basketDrafts}
            onLoadDraft={(id) => {
              actions.loadBasketDraft(id);
              setBasketDrafts(actions.listBasketDrafts());
            }}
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
          modeConfig={modeConfig}
          capabilities={capabilities}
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
          onCancel={() => {
            actions.clearItems();
            if (typeof window !== "undefined") {
              window.localStorage.removeItem("pdv_balcao_active_draft_number");
            }
            setState((prev) => ({
              ...prev,
              basket: { status: "draft", id: undefined, number: undefined },
              backend: { ...prev.backend, saleId: undefined, idempotencyKey: undefined },
              customer: { id: "0", name: "Consumidor" }
            }));
            setCustomerCpfCnpj("");
            setSelectedPayments([]);
          }}
          onSuspend={() => {
            actions.saveBasketDraft();
            setBasketDrafts(actions.listBasketDrafts());
          }}
          onSaveBudget={
            modeConfig.mode === "QUOTE"
              ? handleSaveQuote
              : () => {
                  actions.saveBasketDraft();
                  setBasketDrafts(actions.listBasketDrafts());
                }
          }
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

      <LaboratorySelectionModal
        open={labModalOpen}
        onOpenChange={setLabModalOpen}
        hasOpticalItems={state.items.some((it) => it.itemType === "lens" || it.itemType === "frame")}
        customerName={state.customer?.name ?? "Consumidor"}
        items={state.items
          .filter((it) => it.itemType === "lens" || it.itemType === "frame")
          .map((it) => ({
            productCode: it.productCode,
            description: it.description,
            qty: it.qty,
            unitPrice: it.unitPrice,
            itemType: it.itemType
          }))}
        onConfirmOrder={async (data) => {
          handleConfirmWorkOrder(data);
        }}
        onSkipLaboratory={() => {
          setLabModalOpen(false);
          setFiscalModalOpen(true);
        }}
      />

      <FiscalStatusModal
        open={fiscalModalOpen}
        onOpenChange={(open) => {
          setFiscalModalOpen(open);
          if (!open) {
            if (state.backend.saleId) {
              actions.clearItems();
              if (typeof window !== "undefined") {
                window.localStorage.removeItem("pdv_balcao_active_draft_number");
              }
              setState((prev) => ({
                ...prev,
                basket: { status: "draft", id: undefined, number: undefined },
                backend: { ...prev.backend, saleId: undefined, idempotencyKey: undefined },
                customer: { id: "0", name: "Consumidor" }
              }));
              setCustomerCpfCnpj("");
              setSelectedPayments([]);
            }
          }
        }}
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

      {/* Modal Senior: Puxar Ordem de Serviço (OS Prontas para Checkout) */}
      {pullOsDrawerOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 backdrop-blur-md p-4 sm:p-6 lg:p-8 animate-in fade-in duration-200">
          <div className="flex h-[88vh] w-full max-w-6xl flex-col rounded-3xl bg-white border border-zinc-200/80 shadow-2xl overflow-hidden">
            
            {/* Header do Container Senior */}
            <div className="flex items-center justify-between border-b border-zinc-100 bg-gradient-to-r from-zinc-900 via-zinc-800 to-zinc-900 px-7 py-5 text-white shadow-sm">
              <div className="flex items-center gap-3.5">
                <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-2xl bg-amber-500/20 text-amber-400 ring-1 ring-amber-500/30">
                  <FileText className="h-6 w-6" />
                </div>
                <div>
                  <div className="flex items-center gap-3">
                    <h3 className="text-xl font-extrabold tracking-tight text-white">Puxar Ordem de Serviço (OS)</h3>
                    <span className="rounded-full bg-amber-500/20 px-3 py-0.5 text-xs font-bold text-amber-300 ring-1 ring-amber-400/40">
                      {readyOsList.length} OS{readyOsList.length === 1 ? "" : "s"} elegíve{readyOsList.length === 1 ? "l" : "is"}
                    </span>
                  </div>
                  <p className="mt-0.5 text-xs text-zinc-300">
                    Selecione uma Ordem de Serviço pronta para conferir a prévia comercial e realizar o faturamento no caixa.
                  </p>
                </div>
              </div>

              <Button
                variant="ghost"
                size="sm"
                className="h-10 w-10 rounded-full p-0 text-zinc-400 hover:bg-white/10 hover:text-white transition"
                onClick={() => setPullOsDrawerOpen(false)}
              >
                <span className="text-lg font-bold">✕</span>
              </Button>
            </div>

            {/* Barra de Filtros e Busca em Tempo Real */}
            <div className="flex flex-wrap items-center justify-between gap-4 border-b border-zinc-100 bg-zinc-50/80 px-7 py-3.5">
              <div className="relative flex-1 min-w-[280px] max-w-md">
                <Search className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-zinc-400" />
                <Input
                  value={pullOsSearchQuery}
                  onChange={(e) => setPullOsSearchQuery(e.target.value)}
                  placeholder="Buscar por Nº da OS, nome do cliente ou vendedor..."
                  className="h-10 rounded-2xl border-zinc-200 bg-white pl-10 pr-4 text-xs shadow-sm focus:border-amber-500 focus:ring-amber-500/20"
                />
              </div>

              <div className="flex items-center gap-3">
                <Button
                  variant="outline"
                  size="sm"
                  className="h-10 rounded-2xl border-zinc-200 bg-white px-4 text-xs font-semibold text-zinc-700 shadow-sm hover:bg-zinc-100 hover:text-zinc-900 gap-2"
                  onClick={() => void fetchReadyOrders()}
                  disabled={loadingReadyOs}
                >
                  <span className={cn("inline-block", loadingReadyOs && "animate-spin")}>🔄</span>
                  {loadingReadyOs ? "Atualizando..." : "Atualizar Lista"}
                </Button>
              </div>
            </div>

            {/* Conteúdo Principal — Grid Espaçoso e Legível */}
            <div className="flex-1 overflow-y-auto p-7 bg-zinc-50/40">
              {loadingReadyOs ? (
                <div className="flex h-full flex-col items-center justify-center py-16 text-center">
                  <div className="h-10 w-10 animate-spin rounded-full border-4 border-amber-500 border-t-transparent" />
                  <p className="mt-4 text-sm font-semibold text-zinc-600">Buscando Ordens de Serviço prontas...</p>
                </div>
              ) : (() => {
                const q = pullOsSearchQuery.trim().toLowerCase();
                const filtered = readyOsList.filter((os) => {
                  if (!q) return true;
                  const numMatch = String(os.orderNumber ?? os.id ?? "").toLowerCase().includes(q);
                  const custMatch = String(os.customerName ?? "").toLowerCase().includes(q);
                  const sellerMatch = String(os.sellerName ?? "").toLowerCase().includes(q);
                  return numMatch || custMatch || sellerMatch;
                });

                if (filtered.length === 0) {
                  return (
                    <div className="flex h-full flex-col items-center justify-center rounded-3xl border border-dashed border-zinc-300 bg-white p-12 text-center shadow-sm">
                      <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-amber-50 text-amber-600 ring-1 ring-amber-200/50">
                        <FileText className="h-8 w-8" />
                      </div>
                      <h4 className="mt-4 text-base font-bold text-zinc-900">
                        {pullOsSearchQuery ? "Nenhuma OS encontrada com o filtro aplicado" : "Nenhuma Ordem de Serviço pronta no momento"}
                      </h4>
                      <p className="mt-1 max-w-md text-xs text-zinc-500">
                        {pullOsSearchQuery 
                          ? "Tente buscar com outros termos ou limpe o campo de busca."
                          : "As Ordens de Serviço finalizadas no laboratório ou prontas para entrega aparecerão automaticamente aqui para faturamento."}
                      </p>
                      {pullOsSearchQuery ? (
                        <Button
                          variant="ghost"
                          size="sm"
                          className="mt-4 text-xs text-amber-700 hover:bg-amber-50"
                          onClick={() => setPullOsSearchQuery("")}
                        >
                          Limpar filtro de busca
                        </Button>
                      ) : null}
                    </div>
                  );
                }

                return (
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
                    {filtered.map((os) => (
                      <div
                        key={os.id}
                        className="group flex flex-col justify-between rounded-2xl border border-zinc-200/90 bg-white p-5 shadow-sm transition-all duration-200 hover:border-amber-500/80 hover:shadow-md"
                      >
                        <div>
                          {/* Cabeçalho do Card */}
                          <div className="flex items-center justify-between border-b border-zinc-100 pb-3">
                            <div className="flex items-center gap-2.5">
                              <span className="rounded-xl bg-zinc-900 px-3 py-1 text-xs font-black tracking-wide text-white">
                                OS #{os.orderNumber}
                              </span>
                              <span className="rounded-full bg-emerald-500/15 px-2.5 py-0.5 text-[11px] font-bold text-emerald-800 ring-1 ring-emerald-400/30">
                                {os.status ?? "READY_FOR_DELIVERY"}
                              </span>
                            </div>
                            <span className="text-[11px] font-medium text-zinc-400">
                              {os.createdAt ? new Date(os.createdAt).toLocaleDateString("pt-BR") : "Hoje"}
                            </span>
                          </div>

                          {/* Dados do Cliente e Vendedor */}
                          <div className="mt-3.5 space-y-2">
                            <div className="flex items-center justify-between text-xs">
                              <span className="font-semibold text-zinc-500">Cliente:</span>
                              <span className="font-bold text-zinc-900 truncate max-w-[200px]" title={os.customerName}>
                                {os.customerName || "Consumidor Final"}
                              </span>
                            </div>
                            <div className="flex items-center justify-between text-xs">
                              <span className="font-semibold text-zinc-500">Vendedor:</span>
                              <span className="font-semibold text-zinc-700">{os.sellerName || "Vendedor Geral"}</span>
                            </div>
                            {os.itemsSummary ? (
                              <div className="mt-2 rounded-xl bg-zinc-50 p-2.5 text-[11px] text-zinc-600 border border-zinc-100">
                                <span className="font-bold text-zinc-700">Resumo dos itens: </span>
                                {os.itemsSummary}
                              </div>
                            ) : null}
                          </div>
                        </div>

                        {/* Rodapé do Card com Valores e Ação */}
                        <div className="mt-5 flex items-center justify-between border-t border-zinc-100 pt-4">
                          <div>
                            <span className="text-[10px] font-bold uppercase tracking-wider text-zinc-400">Total Líquido</span>
                            <p className="text-lg font-black text-amber-700">
                              {formatCurrency(os.netAmount || os.grossAmount || os.totalAmount || 0)}
                            </p>
                          </div>

                          <Button
                            size="sm"
                            className="h-10 rounded-xl bg-amber-600 px-5 font-bold text-white shadow-sm hover:bg-amber-700 transition gap-2 text-xs"
                            onClick={() => {
                              void loadOsPreview(os.id);
                            }}
                          >
                            <span>Conferir & Puxar</span>
                            <span>→</span>
                          </Button>
                        </div>
                      </div>
                    ))}
                  </div>
                );
              })()}
            </div>

            {/* Rodapé Informativo */}
            <div className="flex items-center justify-between border-t border-zinc-100 bg-white px-7 py-3 text-xs text-zinc-500">
              <span>Selecione a Ordem de Serviço desejada para puxar os dados completos para o PDV/Caixa.</span>
              <Button
                variant="outline"
                size="sm"
                className="h-8 rounded-xl text-xs font-medium"
                onClick={() => setPullOsDrawerOpen(false)}
              >
                Fechar
              </Button>
            </div>

          </div>
        </div>
      )}

      {/* Modal Senior: Checkout Preview Intermediário da OS */}
      {selectedOsPreview && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 backdrop-blur-md p-4 sm:p-6 lg:p-8 animate-in fade-in duration-200">
          <div className="flex h-[88vh] w-full max-w-5xl flex-col rounded-3xl bg-white border border-zinc-200/80 shadow-2xl overflow-hidden">
            <div className="flex items-center justify-between border-b border-zinc-100 bg-gradient-to-r from-zinc-900 via-zinc-800 to-zinc-900 px-7 py-5 text-white shadow-sm">
              <div>
                <div className="flex items-center gap-3">
                  <h3 className="text-xl font-extrabold tracking-tight text-white">Prévia de Checkout — OS #{selectedOsPreview.orderNumber}</h3>
                  <span className="rounded-full bg-amber-500/20 px-3 py-0.5 text-xs font-bold text-amber-300 ring-1 ring-amber-400/40">
                    Versão {selectedOsPreview.version}
                  </span>
                </div>
                <p className="mt-0.5 text-xs text-zinc-300">Validação comercial e de elegibilidade antes do faturamento definitivo no Caixa</p>
              </div>
              <Button
                variant="ghost"
                size="sm"
                className="h-10 w-10 rounded-full p-0 text-zinc-400 hover:bg-white/10 hover:text-white transition"
                onClick={() => setSelectedOsPreview(null)}
              >
                <span className="text-lg font-bold">✕</span>
              </Button>
            </div>

            <div className="flex-1 overflow-y-auto py-4 space-y-4 pr-1">
              {/* Card de Elegibilidade */}
              <div className={cn(
                "rounded-2xl p-4 ring-1",
                selectedOsPreview.checkoutEligibility?.eligible
                  ? "bg-emerald-50/50 ring-emerald-200 text-emerald-900"
                  : "bg-rose-50/50 ring-rose-200 text-rose-900"
              )}>
                <div className="flex items-center justify-between">
                  <span className="font-bold text-sm">
                    {selectedOsPreview.checkoutEligibility?.eligible
                      ? "✓ Ordem de Serviço Elegível para Checkout"
                      : "✕ Ordem de Serviço Não Elegível"}
                  </span>
                  <span className="text-xs font-semibold">
                    Pricing: {selectedOsPreview.pricing?.decision} | Crédito: {selectedOsPreview.credit?.preliminaryStatus}
                  </span>
                </div>
                {selectedOsPreview.checkoutEligibility?.blockers?.length > 0 && (
                  <div className="mt-2 space-y-1">
                    {selectedOsPreview.checkoutEligibility.blockers.map((b: string, idx: number) => (
                      <p key={idx} className="text-xs font-semibold text-rose-700">⚠️ {b}</p>
                    ))}
                  </div>
                )}
                {selectedOsPreview.checkoutEligibility?.warnings?.length > 0 && (
                  <div className="mt-2 space-y-1">
                    {selectedOsPreview.checkoutEligibility.warnings.map((w: string, idx: number) => (
                      <p key={idx} className="text-xs font-semibold text-amber-700">⚡ {w}</p>
                    ))}
                  </div>
                )}
              </div>

              {/* Informações da OS */}
              <div className="grid grid-cols-2 gap-4 rounded-2xl bg-zinc-50 p-4 border border-zinc-100 text-xs">
                <div>
                  <p className="text-zinc-500 font-medium">Cliente</p>
                  <p className="font-bold text-zinc-900 text-sm">{selectedOsPreview.customer?.name || "Não informado"}</p>
                </div>
                <div>
                  <p className="text-zinc-500 font-medium">Vendedor</p>
                  <p className="font-bold text-zinc-900 text-sm">{selectedOsPreview.seller?.name || "—"}</p>
                </div>
              </div>

              {/* Tabela de Itens do Snapshot */}
              <div>
                <h4 className="text-xs font-bold uppercase tracking-wider text-zinc-500 mb-2">Itens da OS (Snapshot Comercial)</h4>
                <div className="rounded-2xl border border-zinc-200 overflow-hidden">
                  <table className="w-full text-left text-xs">
                    <thead className="bg-zinc-100 border-b border-zinc-200 font-semibold text-zinc-600">
                      <tr>
                        <th className="p-3">Item / Descrição</th>
                        <th className="p-3 w-16 text-center">Qtd</th>
                        <th className="p-3 text-right">Vlr Un.</th>
                        <th className="p-3 text-right">Subtotal</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-zinc-100">
                      {selectedOsPreview.items?.map((it: any, i: number) => (
                        <tr key={i}>
                          <td className="p-3">
                            <p className="font-semibold text-zinc-900">{it.description}</p>
                            <p className="text-[10px] text-zinc-500">{it.itemType}</p>
                          </td>
                          <td className="p-3 text-center font-medium">{it.quantity}</td>
                          <td className="p-3 text-right">{formatCurrency(it.unitPrice)}</td>
                          <td className="p-3 text-right font-bold text-amber-700">{formatCurrency(it.totalPrice)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {/* Totais */}
              <div className="flex justify-end gap-6 rounded-2xl bg-amber-500/10 p-4 ring-1 ring-amber-500/20 text-right">
                <div>
                  <p className="text-xs text-zinc-500">Valor Bruto</p>
                  <p className="text-sm font-semibold text-zinc-800">{formatCurrency(selectedOsPreview.grossAmount || 0)}</p>
                </div>
                <div>
                  <p className="text-xs text-zinc-500">Desconto</p>
                  <p className="text-sm font-semibold text-rose-600">- {formatCurrency(selectedOsPreview.discountAmount || 0)}</p>
                </div>
                <div>
                  <p className="text-xs text-zinc-600 font-bold uppercase">Total Líquido</p>
                  <p className="text-xl font-extrabold text-amber-700">{formatCurrency(selectedOsPreview.netAmount || 0)}</p>
                </div>
              </div>
            </div>

            <div className="flex justify-end gap-3 border-t border-zinc-100 pt-4">
              <Button
                variant="outline"
                className="h-11 rounded-2xl font-semibold"
                onClick={() => setSelectedOsPreview(null)}
              >
                Cancelar
              </Button>
              <Button
                className="h-11 rounded-2xl bg-amber-600 text-white hover:bg-amber-700 font-bold px-6"
                disabled={!selectedOsPreview.checkoutEligibility?.eligible}
                onClick={async () => {
                  try {
                    const branchId = state.branch.id || "00000000-0000-0000-0000-000000000000";
                    const cashSessionId = state.backend.cashSessionId;
                    if (!cashSessionId) {
                      toast.error("Abra o caixa no PDV antes de realizar o checkout.");
                      return;
                    }

                    // Prepara os pagamentos padrão se não selecionados
                    const paymentLines = selectedPayments.length > 0
                      ? selectedPayments.map((p) => ({ method: p.method, amount: p.amount }))
                      : [{ method: "pix", amount: selectedOsPreview.netAmount }];

                    const idempotencyKey = `checkout_${crypto.randomUUID()}`;

                    const res = await apiFetch<any>(`/api/v1/branches/${branchId}/optical-service-orders/${selectedOsPreview.serviceOrderId}/checkout`, {
                      method: "POST",
                      headers: { "content-type": "application/json" },
                      body: JSON.stringify({
                        serviceOrderId: selectedOsPreview.serviceOrderId,
                        version: selectedOsPreview.version,
                        commercialSnapshotVersion: selectedOsPreview.commercialSnapshotVersion,
                        pricingInputHash: selectedOsPreview.pricing?.currentInputHash || "",
                        paymentLines,
                        idempotencyKey,
                        cashSessionId,
                        sellerId: selectedOsPreview.seller?.id || state.operator?.id,
                        customerId: selectedOsPreview.customer?.id || state.customer?.id
                      })
                    });

                    toast.success("Checkout da Ordem de Serviço concluído com sucesso!", {
                      description: `Venda #${res.saleNumber} criada. OS vinculada.`
                    });

                    setSelectedOsPreview(null);
                    setPullOsDrawerOpen(false);

                    // Atualiza o estado da UI com a venda gerada
                    setCompletedSaleId(res.saleId);
                    setFiscalModalOpen(true);
                  } catch (err: any) {
                    toast.error(err?.message || "Falha ao realizar checkout da Ordem de Serviço");
                  }
                }}
              >
                Faturar & Finalizar Venda (Checkout Atômico)
              </Button>
            </div>
          </div>
        </div>
      )}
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
  agreementOptions,
  isCounterMode = false,
  onOpenPullOs
}: {
  onOpenCustomer: () => void;
  customerLookupQuery: string;
  onChangeCustomerLookupQuery: (v: string) => void;
  customerCpfCnpj: string;
  setCustomerCpfCnpj: (v: string) => void;
  operatorOptions: Array<{ value: string; label: string; id?: string; sellerProfileId?: string | null }>;
  agreementOptions: Array<{ value: string; label: string }>;
  isCounterMode?: boolean;
  onOpenPullOs?: () => void;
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
      <div className="flex items-center justify-between mb-4 border-b border-zinc-100 pb-3">
        <div className="flex items-center gap-2">
          <Receipt className="h-5 w-5 text-amber-600" />
          <h2 className="text-sm font-bold text-zinc-900 uppercase tracking-wide">
            {isCounterMode ? "Atendimento de Balcão / Pré-Venda" : "Ponto de Venda (PDV)"}
          </h2>
        </div>
        {onOpenPullOs && !isCounterMode && (
          <Button
            type="button"
            variant="outline"
            className="h-9 rounded-xl border-amber-500/40 bg-amber-50 text-amber-800 hover:bg-amber-100 font-semibold text-xs gap-2"
            onClick={onOpenPullOs}
          >
            <FileText className="h-4 w-4 text-amber-600" />
            Puxar Ordem de Serviço
          </Button>
        )}
      </div>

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
          <span className={labelClass}>
            {isCounterMode ? "Nº Pré-venda" : "Nº Venda"}
          </span>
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
    <div className="block">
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
    </div>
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
  isCounterMode = false,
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
  isCounterMode?: boolean;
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
        <p className="text-[11px] font-semibold uppercase tracking-wide text-zinc-500">Ações Comerciais</p>

        {isCounterMode && (
          <div className="mb-3 rounded-2xl bg-amber-500/10 p-3 ring-1 ring-amber-500/20 text-xs text-amber-700">
            <p className="font-semibold">Aviso Operacional:</p>
            <p className="mt-0.5">Gerar a Ordem de Serviço inicia a produção no laboratório com reserva de estoque. Nenhuma cobrança ou venda financeira é registrada neste momento.</p>
          </div>
        )}

        <div className="mt-3 grid grid-cols-2 gap-2">
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onCancel}>
            Cancelar
          </Button>
          <Button variant="outline" className="h-11 rounded-2xl" onClick={onSaveBudget}>
            Salvar Orçamento
          </Button>
          {isCounterMode ? (
            <>
              <Button
                variant="outline"
                className="h-11 rounded-2xl border-primary text-primary hover:bg-primary/10"
                onClick={onFinalize}
              >
                Enviar ao PDV
              </Button>
              <Button
                className="h-11 rounded-2xl bg-amber-600 text-white hover:bg-amber-700 font-semibold"
                onClick={onFinalize}
                disabled={orderTotal <= 0}
              >
                Gerar OS (Produção)
              </Button>
            </>
          ) : (
            <Button
              className="h-11 rounded-2xl bg-primary text-primary-foreground hover:bg-primary/90"
              onClick={onFinalize}
              disabled={orderTotal <= 0}
            >
              Finalizar Venda
            </Button>
          )}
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

