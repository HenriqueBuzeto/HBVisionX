"use client";

import { useMemo } from "react";
import { useConditional } from "../ConditionalContext";
import {
  Package,
  Truck,
  RotateCcw,
  Clock,
  DollarSign,
  AlertTriangle,
  ShoppingBag,
  CheckCircle,
} from "lucide-react";

function formatCurrency(value: number) {
  return new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
  }).format(value);
}

export function ConditionalSummaryCards() {
  const { orders } = useConditional();

  const stats = useMemo(() => {
    const open = orders.filter(
      (o) =>
        !["finalized", "cancelled"].includes(o.status)
    );
    const inTransit = orders.filter((o) => o.status === "in_transit");
    const awaitingReturn = orders.filter((o) =>
      ["awaiting_return", "partially_returned", "partially_sold"].includes(o.status)
    );
    const itemsPending = orders.reduce(
      (s, o) => s + o.items.reduce((si, i) => si + i.quantityPending, 0),
      0
    );
    const interbranchDebt = orders.reduce((s, o) => s + (o.interbranchDebt ?? 0), 0);
    const today = new Date().toISOString().slice(0, 10);
    const overdue = orders.filter(
      (o) =>
        o.returnDeadline &&
        o.returnDeadline < today &&
        !["finalized", "cancelled"].includes(o.status)
    ).length;
    const itemsSold = orders.reduce(
      (s, o) => s + o.items.reduce((si, i) => si + i.quantitySold, 0),
      0
    );
    const itemsReturned = orders.reduce(
      (s, o) => s + o.items.reduce((si, i) => si + i.quantityReturned, 0),
      0
    );

    return {
      open: open.length,
      inTransit: inTransit.length,
      awaitingReturn: awaitingReturn.length,
      itemsPending,
      interbranchDebt,
      overdue,
      itemsSold,
      itemsReturned,
    };
  }, [orders]);

  const cards = [
    {
      label: "Condicionais abertos",
      value: stats.open,
      icon: Package,
      className: "border-l-4 border-l-primary",
    },
    {
      label: "Em trânsito",
      value: stats.inTransit,
      icon: Truck,
      className: "border-l-4 border-l-amber-500",
    },
    {
      label: "Aguardando retorno",
      value: stats.awaitingReturn,
      icon: RotateCcw,
      className: "border-l-4 border-l-blue-500",
    },
    {
      label: "Itens pendentes",
      value: stats.itemsPending,
      icon: Clock,
      className: "border-l-4 border-l-slate-500",
    },
    {
      label: "Valor pendente interfilial",
      value: formatCurrency(stats.interbranchDebt),
      icon: DollarSign,
      className: "border-l-4 border-l-rose-500",
    },
    {
      label: "Condicionais vencidos",
      value: stats.overdue,
      icon: AlertTriangle,
      className: stats.overdue > 0 ? "border-l-4 border-l-destructive" : "",
    },
    {
      label: "Itens vendidos via condicional",
      value: stats.itemsSold,
      icon: ShoppingBag,
      className: "border-l-4 border-l-emerald-500",
    },
    {
      label: "Itens devolvidos",
      value: stats.itemsReturned,
      icon: CheckCircle,
      className: "border-l-4 border-l-teal-500",
    },
  ];

  return (
    <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4 xl:grid-cols-8">
      {cards.map((card) => (
        <div
          key={card.label}
          className={`rounded-xl border border-border bg-card p-4 shadow-sm ${card.className}`}
        >
          <div className="flex items-start justify-between">
            <div>
              <p className="text-xs font-medium text-muted-foreground">{card.label}</p>
              <p className="mt-1 text-lg font-semibold text-foreground">{card.value}</p>
            </div>
            <card.icon className="h-5 w-5 text-muted-foreground/60" />
          </div>
        </div>
      ))}
    </section>
  );
}
