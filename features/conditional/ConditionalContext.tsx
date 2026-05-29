"use client";

import {
  createContext,
  useContext,
  useState,
  useCallback,
  useMemo,
  type ReactNode,
} from "react";
import type {
  ConditionalOrder,
  ConditionalFilters,
  ConditionalOrderItem,
} from "./types";
import {
  MOCK_CONDITIONAL_ORDERS,
  MOCK_BRANCHES,
  MOCK_CUSTOMERS,
  MOCK_PRODUCTS,
  MOCK_USERS,
  MOCK_TIMELINE_EVENTS,
} from "./mockData";

type ConditionalContextValue = {
  orders: ConditionalOrder[];
  branches: typeof MOCK_BRANCHES;
  customers: typeof MOCK_CUSTOMERS;
  products: typeof MOCK_PRODUCTS;
  users: typeof MOCK_USERS;
  filters: ConditionalFilters;
  setFilters: (f: ConditionalFilters | ((prev: ConditionalFilters) => ConditionalFilters)) => void;
  selectedOrder: ConditionalOrder | null;
  setSelectedOrder: (o: ConditionalOrder | null) => void;
  /** Retorna a versão mais recente do condicional selecionado (sync com estado) */
  getSelectedOrderFresh: () => ConditionalOrder | null;
  getTimelineEvents: (orderId: string) => typeof MOCK_TIMELINE_EVENTS[string];
  // Ações simuladas (mock)
  confirmReceive: (orderId: string) => void;
  registerReturn: (orderId: string, itemId: string) => void;
  convertToSale: (orderId: string, itemId: string) => void;
  createOrder: (input: {
    originBranchId: string;
    destinationBranchId: string;
    customerId?: string;
    dueDate?: string;
    notes?: string;
    responsibleUserId: string;
    items: Array<{ productId: string; quantity: number }>;
  }) => void;
};

const ConditionalContext = createContext<ConditionalContextValue | undefined>(undefined);

export function ConditionalProvider({ children }: { children: ReactNode }) {
  const [orders, setOrders] = useState<ConditionalOrder[]>(MOCK_CONDITIONAL_ORDERS);
  const [filters, setFilters] = useState<ConditionalFilters>({});
  const [selectedOrder, setSelectedOrder] = useState<ConditionalOrder | null>(null);

  const getSelectedOrderFresh = useCallback(() => {
    if (!selectedOrder) return null;
    return orders.find((o) => o.id === selectedOrder.id) ?? selectedOrder;
  }, [orders, selectedOrder]);

  const getTimelineEvents = useCallback(
    (orderId: string) => MOCK_TIMELINE_EVENTS[orderId] ?? [],
    []
  );

  const confirmReceive = useCallback((orderId: string) => {
    setOrders((prev) =>
      prev.map((o) => {
        if (o.id !== orderId) return o;
        return {
          ...o,
          status: "received_at_destination" as const,
          receivedAt: new Date().toISOString(),
          receivedByUserId: "u-current",
          receivedByUserName: "Usuário atual",
          items: o.items.map((item) => ({
            ...item,
            status: "received_at_destination" as const,
            currentBranchId: o.destinationBranchId,
          })),
        };
      })
    );
  }, []);

  const registerReturn = useCallback((orderId: string, itemId: string) => {
    setOrders((prev) =>
      prev.map((o) => {
        if (o.id !== orderId) return o;
        const items = o.items.map((item) => {
          if (item.id !== itemId) return item;
          return {
            ...item,
            quantityReturned: item.quantity,
            quantityPending: 0,
            status: "awaiting_return_to_origin" as const,
            returnedAt: new Date().toISOString(),
          };
        });
        const totalReturned = items.reduce((s, i) => s + i.quantityReturned * i.unitSaleValue, 0);
        const totalSold = items.reduce((s, i) => s + i.quantitySold * i.unitSaleValue, 0);
        const totalPending = items.reduce((s, i) => s + i.quantityPending * i.unitSaleValue, 0);
        return {
          ...o,
          items,
          totalReturnedValue: totalReturned,
          totalSoldValue: totalSold,
          totalPendingValue: totalPending,
          status: totalPending === 0 ? "awaiting_return" : ("partially_returned" as const),
        };
      })
    );
  }, []);

  const convertToSale = useCallback((orderId: string, itemId: string) => {
    setOrders((prev) =>
      prev.map((o) => {
        if (o.id !== orderId) return o;
        const items = o.items.map((item) => {
          if (item.id !== itemId) return item;
          return {
            ...item,
            quantitySold: item.quantity,
            quantityPending: 0,
            status: "converted_to_sale" as const,
            soldAt: new Date().toISOString(),
            linkedSaleId: `sale-${Date.now()}`,
          };
        });
        const totalSold = items.reduce((s, i) => s + i.quantitySold * i.unitSaleValue, 0);
        const totalPending = items.reduce((s, i) => s + i.quantityPending * i.unitSaleValue, 0);
        const interbranchDebt = items
          .filter((i) => i.status === "converted_to_sale" && i.originBranchId !== o.destinationBranchId)
          .reduce((s, i) => s + i.quantitySold * i.unitCostValue, 0);
        return {
          ...o,
          items,
          totalSoldValue: totalSold,
          totalPendingValue: totalPending,
          interbranchDebt: (o.interbranchDebt ?? 0) + interbranchDebt,
          status: totalPending === 0 ? "awaiting_interbranch_settlement" : ("partially_sold" as const),
        };
      })
    );
  }, []);

  const createOrder = useCallback(
    (input: {
      originBranchId: string;
      destinationBranchId: string;
      customerId?: string;
      dueDate?: string;
      notes?: string;
      responsibleUserId: string;
      items: Array<{ productId: string; quantity: number }>;
    }) => {
      const origin = MOCK_BRANCHES.find((b) => b.id === input.originBranchId);
      const destination = MOCK_BRANCHES.find((b) => b.id === input.destinationBranchId);
      const responsible = MOCK_USERS.find((u) => u.id === input.responsibleUserId);
      const customer = input.customerId
        ? MOCK_CUSTOMERS.find((c) => c.id === input.customerId)
        : undefined;

      const newOrderId = `cond-new-${Date.now()}`;
      const newNumber = `COND-2025-${String(orders.length + 1).padStart(4, "0")}`;
      const items: ConditionalOrderItem[] = input.items.map((payload, idx) => {
        const product = MOCK_PRODUCTS.find((p) => p.id === payload.productId)!;
        return {
          id: `item-new-${Date.now()}-${idx}`,
          conditionalOrderId: newOrderId,
          productId: product.id,
          product,
          quantity: payload.quantity,
          quantityReturned: 0,
          quantitySold: 0,
          quantityPending: payload.quantity,
          unitCostValue: product.costValue,
          unitSaleValue: product.saleValue,
          totalCostValue: product.costValue * payload.quantity,
          totalSaleValue: product.saleValue * payload.quantity,
          originBranchId: input.originBranchId,
          currentBranchId: input.originBranchId,
          status: "separated_at_origin",
        };
      });

      const totalValue = items.reduce((s, i) => s + i.totalSaleValue, 0);

      const newOrder: ConditionalOrder = {
        id: newOrderId,
        number: newNumber,
        originBranchId: input.originBranchId,
        destinationBranchId: input.destinationBranchId,
        customerId: input.customerId,
        customer,
        responsibleUserId: input.responsibleUserId,
        responsibleUserName: responsible?.name ?? "—",
        createdAt: new Date().toISOString(),
        dueDate: input.dueDate,
        returnDeadline: input.dueDate,
        notes: input.notes,
        status: "awaiting_shipment",
        totalValue,
        totalSoldValue: 0,
        totalReturnedValue: 0,
        totalPendingValue: totalValue,
        items,
      };

      setOrders((prev) => [newOrder, ...prev]);
    },
    [orders.length]
  );

  const value = useMemo<ConditionalContextValue>(
    () => ({
      orders,
      branches: MOCK_BRANCHES,
      customers: MOCK_CUSTOMERS,
      products: MOCK_PRODUCTS,
      users: MOCK_USERS,
      filters,
      setFilters,
      selectedOrder,
    setSelectedOrder,
    getSelectedOrderFresh,
    getTimelineEvents,
      confirmReceive,
      registerReturn,
      convertToSale,
      createOrder,
    }),
    [
      orders,
      filters,
      selectedOrder,
    getSelectedOrderFresh,
    getTimelineEvents,
    confirmReceive,
    registerReturn,
    convertToSale,
    createOrder,
  ]
  );

  return (
    <ConditionalContext.Provider value={value}>
      {children}
    </ConditionalContext.Provider>
  );
}

export function useConditional() {
  const ctx = useContext(ConditionalContext);
  if (!ctx) throw new Error("useConditional must be used within ConditionalProvider");
  return ctx;
}
