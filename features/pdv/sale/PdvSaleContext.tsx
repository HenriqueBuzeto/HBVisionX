"use client";

import React, { createContext, useContext, useMemo, useState } from "react";
import { safeGetItem, safeGetJSON, safeSetItem, safeSetJSON } from "@/lib/storage";
import { storageKeys } from "@/lib/storageKeys";

export type CashRegisterStatus = "open" | "closed";

export type SaleType = "cash" | "credit" | "debit" | "pix" | "agreement";

export type PdvSaleState = {
  operator: { id: string; name: string; sellerProfileId?: string | null };
  company: { id: string; name: string };
  branch: { id: string; name: string };
  customer: { id: string; name: string };
  saleType: SaleType;
  paymentCondition: { id: string; label: string };
  priceTable: { id: string; label: string };
  cashRegisterStatus: CashRegisterStatus;
  backend: {
    saleId?: string;
    idempotencyKey?: string;
    cashSessionId?: string;
  };
  optional: {
    agreement?: { id: string; label: string };
    prescription?: { id: string; label: string };
  };
  items: SaleItem[];
  basket: {
    id?: string;
    number?: number;
    status: "draft" | "sent" | "loaded_from_draft";
  };
};

type PdvSaleContextValue = {
  state: PdvSaleState;
  setState: React.Dispatch<React.SetStateAction<PdvSaleState>>;
  actions: {
    addItemByQuery: (query: string) => void;
    addItemByProduct: (product: PdvProduct) => void;
    updateItem: (id: string, patch: Partial<SaleItem>) => void;
    removeItem: (id: string) => void;
    clearItems: () => void;
    saveBasketDraft: () => { id: string; number: number } | null;
    listBasketDrafts: () => BasketDraft[];
    loadBasketDraft: (id: string) => boolean;
    applySuggestedDiscount: (params: {
      discountType: "percentage" | "fixed_value";
      discountValue: number;
      source: string;
      ruleId: string;
      approvedByUserId?: string;
    }) => void;
    removeAppliedDiscount: (itemId: string) => void;
  };
};

const PdvSaleContext = createContext<PdvSaleContextValue | null>(null);

export function PdvSaleProvider({ children }: { children: React.ReactNode }) {
  const [state, setState] = useState<PdvSaleState>({
    operator: { id: "1", name: "João", sellerProfileId: null },
    company: { id: "0", name: "Ótica Centro" },
    branch: { id: "0", name: "Loja 01" },
    customer: { id: "0", name: "Consumidor" },
    saleType: "cash",
    paymentCondition: { id: "2002", label: "Dinheiro - à vista" },
    priceTable: { id: "AVISTA", label: "Tabela à vista" },
    cashRegisterStatus: "open",
    backend: {},
    optional: {},
    items: [],
    basket: { status: "draft" }
  });

  const value = useMemo<PdvSaleContextValue>(() => {
    const addItemByProduct = (product: PdvProduct) => {
      setState((prev) => {
        const existingIdx = prev.items.findIndex((i) => i.productCode === product.code);
        if (existingIdx >= 0) {
          const existing = prev.items[existingIdx];
          if (!existing) return prev;
          const nextItems = prev.items.map((it) =>
            it.id === existing.id ? { ...it, qty: it.qty + 1 } : it
          );
          return { ...prev, items: nextItems };
        }

        const nextSeq = prev.items.length + 1;
        const nextItem: SaleItem = {
          id: cryptoRandomId(),
          seq: nextSeq,
          productCode: product.code,
          barcode: product.barcode,
          description: product.description,
          unit: product.unit,
          itemType: product.type,
          qty: 1,
          unitPrice: product.unitPrice,
          discountValue: 0,
          discountPercent: 0
        };
        return { ...prev, items: [...prev.items, nextItem] };
      });
    };

    const addItemByQuery = (queryRaw: string) => {
      const query = (queryRaw ?? "").trim();
      if (!query) return;
      return;
    };

    const updateItem = (id: string, patch: Partial<SaleItem>) => {
      setState((prev) => ({
        ...prev,
        items: prev.items.map((i) => {
          if (i.id !== id) return i;
          const updated = { ...i, ...patch };
          // Se discountValue foi alterado explicitamente, zera discountPercent para evitar desconto duplicado
          if ("discountValue" in patch && typeof patch.discountValue === "number") {
            const gross = updated.qty * updated.unitPrice;
            const discountPercent = gross > 0 ? (updated.discountValue / gross) * 100 : 0;
            updated.discountPercent = discountPercent;
          }
          // Se discountPercent foi alterado explicitamente, zera discountValue para evitar desconto duplicado
          if ("discountPercent" in patch && typeof patch.discountPercent === "number") {
            const gross = updated.qty * updated.unitPrice;
            const discountValue = (gross * updated.discountPercent) / 100;
            updated.discountValue = discountValue;
          }
          return updated;
        })
      }));
    };

    const removeItem = (id: string) => {
      setState((prev) => {
        const next = prev.items.filter((i) => i.id !== id);
        // re-sequencia
        const resequenced = next.map((i, idx) => ({ ...i, seq: idx + 1 }));
        return { ...prev, items: resequenced };
      });
    };

    const clearItems = () => setState((prev) => ({ ...prev, items: [] }));

    const saveBasketDraft = () => {
      // balcão salva apenas a cesta (rascunho), sem fiscal
      if (state.items.length === 0) return null;
      const id = cryptoRandomId();
      const number = nextBasketNumber();

      const draft: BasketDraft = {
        id,
        number,
        createdAt: new Date().toISOString(),
        status: "draft",
        context: {
          operator: state.operator,
          company: state.company,
          branch: state.branch,
          customer: state.customer,
          saleType: state.saleType,
          paymentCondition: state.paymentCondition,
          priceTable: state.priceTable,
          optional: state.optional
        },
        items: state.items
      };

      const all = readDrafts();
      writeDrafts([draft, ...all]);

      setState((prev) => ({
        ...prev,
        basket: { id, number, status: "sent" }
      }));

      return { id, number };
    };

    const listBasketDrafts = () => readDrafts();

    const loadBasketDraft = (id: string) => {
      const all = readDrafts();
      const found = all.find((d) => d.id === id);
      if (!found) return false;
      setState((prev) => ({
        ...prev,
        operator: found.context.operator,
        company: found.context.company,
        branch: found.context.branch,
        customer: found.context.customer,
        saleType: found.context.saleType,
        paymentCondition: found.context.paymentCondition,
        priceTable: found.context.priceTable,
        optional: found.context.optional ?? {},
        items: found.items,
        basket: { id: found.id, number: found.number, status: "loaded_from_draft" }
      }));
      return true;
    };

    const applySuggestedDiscount = (params: {
      discountType: "percentage" | "fixed_value";
      discountValue: number;
      source: string;
      ruleId: string;
      approvedByUserId?: string;
    }) => {
      setState((prev) => {
        const { discountType, discountValue, source, ruleId, approvedByUserId } = params;
        return {
          ...prev,
          items: prev.items.map((item) => ({
            ...item,
            discountValue: discountType === "fixed_value" ? discountValue : 0,
            discountPercent: discountType === "percentage" ? discountValue : 0,
            discountSource: source,
            discountRuleId: ruleId,
            discountApprovedByUserId: approvedByUserId
          }))
        };
      });
    };

    const removeAppliedDiscount = (itemId: string) => {
      setState((prev) => ({
        ...prev,
        items: prev.items.map((item) =>
          item.id === itemId
            ? { ...item, discountValue: 0, discountPercent: 0, discountSource: undefined, discountRuleId: undefined, discountApprovedByUserId: undefined }
            : item
        )
      }));
    };

    return {
      state,
      setState,
      actions: {
        addItemByQuery,
        addItemByProduct,
        updateItem,
        removeItem,
        clearItems,
        saveBasketDraft,
        listBasketDrafts,
        loadBasketDraft,
        applySuggestedDiscount,
        removeAppliedDiscount
      }
    };
  }, [state]);

  return (
    <PdvSaleContext.Provider value={value}>{children}</PdvSaleContext.Provider>
  );
}

export function usePdvSale() {
  const ctx = useContext(PdvSaleContext);
  if (!ctx) {
    throw new Error("usePdvSale deve ser usado dentro de PdvSaleProvider");
  }
  return ctx;
}

export type SaleItemType = "frame" | "lens" | "treatment" | "accessory" | "service";

export type SaleItem = {
  id: string;
  seq: number;
  productCode: string;
  barcode: string;
  description: string;
  unit: string;
  itemType: SaleItemType;
  qty: number;
  unitPrice: number;
  discountValue: number; // R$
  discountPercent: number; // %
  rxOd?: string;
  rxOe?: string;
  note?: string;
  // Campos de desconto aplicado do commercial-context
  discountSource?: string; // "customer" | "agreement" | "group" | "promotion"
  discountRuleId?: string;
  discountApprovedByUserId?: string;
};

type MockProduct = {
  code: string;
  barcode: string;
  description: string;
  unit: string;
  type: SaleItemType;
  unitPrice: number;
};

export type PdvProduct = MockProduct;

const MOCK_PRODUCTS: MockProduct[] = [
  {
    code: "1001",
    barcode: "7890000001001",
    description: "Armação acetato premium",
    unit: "UN",
    type: "frame",
    unitPrice: 420
  },
  {
    code: "2001",
    barcode: "7890000002001",
    description: "Lente multifocal digital",
    unit: "PAR",
    type: "lens",
    unitPrice: 890
  },
  {
    code: "3001",
    barcode: "7890000003001",
    description: "Tratamento antirreflexo HD",
    unit: "UN",
    type: "treatment",
    unitPrice: 180
  },
  {
    code: "4001",
    barcode: "7890000004001",
    description: "Estojo luxo em couro",
    unit: "UN",
    type: "accessory",
    unitPrice: 95
  },
  {
    code: "1002",
    barcode: "7890000001002",
    description: "Armação infantil leve",
    unit: "UN",
    type: "frame",
    unitPrice: 260
  },
  {
    code: "1003",
    barcode: "7890000001003",
    description: "Óculos solar premium",
    unit: "UN",
    type: "frame",
    unitPrice: 520
  },
  {
    code: "2002",
    barcode: "7890000002002",
    description: "Lente de contato mensal",
    unit: "CX",
    type: "lens",
    unitPrice: 140
  },
  {
    code: "2003",
    barcode: "7890000002003",
    description: "Lente de contato diária",
    unit: "CX",
    type: "lens",
    unitPrice: 155
  },
  {
    code: "2004",
    barcode: "7890000002004",
    description: "Lente Blue Light (proteção digital)",
    unit: "PAR",
    type: "lens",
    unitPrice: 760
  },
  {
    code: "2005",
    barcode: "7890000002005",
    description: "Lente fotossensível (transitions)",
    unit: "PAR",
    type: "lens",
    unitPrice: 980
  },
  {
    code: "3002",
    barcode: "7890000003002",
    description: "Tratamento antirreflexo premium",
    unit: "UN",
    type: "treatment",
    unitPrice: 220
  },
  {
    code: "3003",
    barcode: "7890000003003",
    description: "Lente com filtro UV 400",
    unit: "UN",
    type: "treatment",
    unitPrice: 90
  },
  {
    code: "4002",
    barcode: "7890000004002",
    description: "Acessório: Spray limpa lentes",
    unit: "UN",
    type: "accessory",
    unitPrice: 35
  },
  {
    code: "5001",
    barcode: "7890000005001",
    description: "Exame de vista (agendamento)",
    unit: "UN",
    type: "service",
    unitPrice: 120
  },
  {
    code: "5002",
    barcode: "7890000005002",
    description: "Ajuste de armação",
    unit: "UN",
    type: "service",
    unitPrice: 60
  },
  {
    code: "5003",
    barcode: "7890000005003",
    description: "Limpeza ultrassônica",
    unit: "UN",
    type: "service",
    unitPrice: 75
  },
  {
    code: "5004",
    barcode: "7890000005004",
    description: "Seguro da lente (garantia estendida)",
    unit: "UN",
    type: "service",
    unitPrice: 140
  }
];

function findMockProduct(query: string) {
  const lower = query.toLowerCase();
  return (
    MOCK_PRODUCTS.find((p) => p.code === query) ??
    MOCK_PRODUCTS.find((p) => p.barcode === query) ??
    MOCK_PRODUCTS.find((p) => p.description.toLowerCase().includes(lower))
  );
}

function cryptoRandomId() {
  if (typeof crypto !== "undefined" && "randomUUID" in crypto) {
    return crypto.randomUUID();
  }
  return `id_${Math.random().toString(16).slice(2)}_${Date.now()}`;
}

export type BasketDraft = {
  id: string;
  number: number;
  createdAt: string;
  status: "draft";
  context: {
    operator: PdvSaleState["operator"];
    company: PdvSaleState["company"];
    branch: PdvSaleState["branch"];
    customer: PdvSaleState["customer"];
    saleType: PdvSaleState["saleType"];
    paymentCondition: PdvSaleState["paymentCondition"];
    priceTable: PdvSaleState["priceTable"];
    optional?: PdvSaleState["optional"];
  };
  items: SaleItem[];
};

const DRAFTS_KEY = storageKeys.pdvBalcaoDrafts;
const DRAFTS_COUNTER_KEY = storageKeys.pdvBalcaoDraftsCounter;

function readDrafts(): BasketDraft[] {
  const parsed = safeGetJSON<BasketDraft[]>(DRAFTS_KEY);
  return Array.isArray(parsed) ? parsed : [];
}

function writeDrafts(drafts: BasketDraft[]) {
  safeSetJSON(DRAFTS_KEY, drafts);
}

function nextBasketNumber() {
  const raw = safeGetItem(DRAFTS_COUNTER_KEY) || "0";
  const current = Number.parseInt(raw, 10);
  const next = Number.isFinite(current) ? current + 1 : 1;
  safeSetItem(DRAFTS_COUNTER_KEY, String(next));
  return next;
}

