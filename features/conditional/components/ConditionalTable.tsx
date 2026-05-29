"use client";

import { useMemo } from "react";
import { useConditional } from "../ConditionalContext";
import { ConditionalStatusBadge } from "./ConditionalStatusBadge";
import { Button } from "@/components/ui/button";
import { Eye } from "lucide-react";

function formatCurrency(value: number) {
  return new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
  }).format(value);
}

function formatDate(iso: string) {
  return new Date(iso).toLocaleDateString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  });
}

export function ConditionalTable() {
  const { orders, filters, selectedOrder, setSelectedOrder, branches } = useConditional();

  const filteredOrders = useMemo(() => {
    let list = [...orders];
    if (filters.search) {
      const q = filters.search.toLowerCase();
      list = list.filter((o) => o.number.toLowerCase().includes(q));
    }
    if (filters.originBranchId) {
      list = list.filter((o) => o.originBranchId === filters.originBranchId);
    }
    if (filters.destinationBranchId) {
      list = list.filter((o) => o.destinationBranchId === filters.destinationBranchId);
    }
    if (filters.status) {
      list = list.filter((o) => o.status === filters.status);
    }
    if (filters.customerId) {
      list = list.filter((o) => o.customerId === filters.customerId);
    }
    if (filters.dateFrom) {
      list = list.filter((o) => o.createdAt >= filters.dateFrom!);
    }
    if (filters.dateTo) {
      list = list.filter((o) => o.createdAt.slice(0, 10) <= filters.dateTo!);
    }
    return list;
  }, [orders, filters]);

  const getBranchName = (id: string) => branches.find((b) => b.id === id)?.name ?? "—";

  return (
    <section className="overflow-hidden rounded-xl border border-border bg-card shadow-sm">
      <div className="overflow-x-auto">
        <table className="w-full table-auto text-left text-sm">
          <thead className="border-b border-border bg-muted/50">
            <tr>
              <th className="px-4 py-3 font-medium text-foreground">Nº</th>
              <th className="px-4 py-3 font-medium text-foreground">Data</th>
              <th className="px-4 py-3 font-medium text-foreground">Cliente</th>
              <th className="px-4 py-3 font-medium text-foreground">Origem</th>
              <th className="px-4 py-3 font-medium text-foreground">Destino</th>
              <th className="px-4 py-3 font-medium text-foreground">Itens</th>
              <th className="px-4 py-3 font-medium text-foreground">Valor ref.</th>
              <th className="px-4 py-3 font-medium text-foreground">Status</th>
              <th className="px-4 py-3 font-medium text-foreground">Pend. financeira</th>
              <th className="px-4 py-3 font-medium text-foreground">Prazo</th>
              <th className="px-4 py-3 font-medium text-foreground">Responsável</th>
              <th className="px-4 py-3 font-medium text-foreground">Ações</th>
            </tr>
          </thead>
          <tbody>
            {filteredOrders.map((order) => {
              const isSelected = selectedOrder?.id === order.id;
              return (
                <tr
                  key={order.id}
                  className={`border-t border-border transition-colors hover:bg-muted/30 ${
                    isSelected ? "bg-primary/5" : ""
                  }`}
                >
                  <td className="px-4 py-3 font-medium text-foreground">{order.number}</td>
                  <td className="px-4 py-3 text-muted-foreground">{formatDate(order.createdAt)}</td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {order.customer?.name ?? "—"}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {getBranchName(order.originBranchId)}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {getBranchName(order.destinationBranchId)}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {order.items.reduce((s, i) => s + i.quantity, 0)}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {formatCurrency(order.totalValue)}
                  </td>
                  <td className="px-4 py-3">
                    <ConditionalStatusBadge status={order.status} type="order" />
                  </td>
                  <td className="px-4 py-3">
                    {(order.interbranchDebt ?? 0) > 0 ? (
                      <span className="font-medium text-rose-600">
                        {formatCurrency(order.interbranchDebt!)}
                      </span>
                    ) : (
                      <span className="text-muted-foreground">—</span>
                    )}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {order.returnDeadline ? formatDate(order.returnDeadline) : "—"}
                  </td>
                  <td className="px-4 py-3 text-muted-foreground">
                    {order.responsibleUserName}
                  </td>
                  <td className="px-4 py-3">
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => setSelectedOrder(isSelected ? null : order)}
                    >
                      <Eye className="h-4 w-4" />
                    </Button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      {filteredOrders.length === 0 && (
        <div className="py-12 text-center text-sm text-muted-foreground">
          Nenhum condicional encontrado. Ajuste os filtros ou crie um novo.
        </div>
      )}
    </section>
  );
}
