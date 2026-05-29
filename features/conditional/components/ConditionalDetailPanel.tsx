"use client";

import { useConditional } from "../ConditionalContext";
import { ConditionalStatusBadge } from "./ConditionalStatusBadge";
import { Button } from "@/components/ui/button";
import {
  Package,
  Truck,
  DollarSign,
  History,
  RotateCcw,
  ShoppingCart,
  X,
} from "lucide-react";

function formatCurrency(value: number) {
  return new Intl.NumberFormat("pt-BR", {
    style: "currency",
    currency: "BRL",
  }).format(value);
}

function formatDateTime(iso: string) {
  return new Date(iso).toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function ConditionalDetailPanel() {
  const {
    selectedOrder,
    setSelectedOrder,
    getSelectedOrderFresh,
    branches,
    getTimelineEvents,
    confirmReceive,
    registerReturn,
    convertToSale,
  } = useConditional();

  const order = getSelectedOrderFresh();
  if (!order) return null;

  const getBranchName = (id: string) => branches.find((b) => b.id === id)?.name ?? "—";
  const timeline = getTimelineEvents(order.id);

  const canReceive =
    order.status === "in_transit" || order.status === "awaiting_shipment";

  return (
    <div className="fixed inset-y-0 right-0 z-40 flex w-full max-w-2xl flex-col border-l border-border bg-background shadow-2xl">
      {/* Header */}
      <div className="flex shrink-0 items-center justify-between border-b border-border bg-muted/30 px-4 py-3">
        <div className="flex items-center gap-2">
          <span className="font-semibold text-foreground">{order.number}</span>
          <ConditionalStatusBadge status={order.status} type="order" />
        </div>
        <Button variant="ghost" size="icon" onClick={() => setSelectedOrder(null)}>
          <X className="h-4 w-4" />
        </Button>
      </div>

      <div className="min-h-0 flex-1 overflow-y-auto p-4">
        {/* Dados Gerais */}
        <section className="mb-6 rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 flex items-center gap-2 text-sm font-semibold text-foreground">
            <Package className="h-4 w-4" />
            Dados gerais
          </h3>
          <dl className="grid gap-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Origem</dt>
              <dd className="font-medium">{getBranchName(order.originBranchId)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Destino</dt>
              <dd className="font-medium">{getBranchName(order.destinationBranchId)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Cliente</dt>
              <dd className="font-medium">{order.customer?.name ?? "—"}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Responsável</dt>
              <dd className="font-medium">{order.responsibleUserName}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Criação</dt>
              <dd>{formatDateTime(order.createdAt)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Prazo retorno</dt>
              <dd>{order.returnDeadline ?? "—"}</dd>
            </div>
            {order.notes && (
              <div>
                <dt className="mb-1 text-muted-foreground">Observações</dt>
                <dd className="text-foreground">{order.notes}</dd>
              </div>
            )}
          </dl>
        </section>

        {/* Dados Logísticos */}
        <section className="mb-6 rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 flex items-center gap-2 text-sm font-semibold text-foreground">
            <Truck className="h-4 w-4" />
            Dados logísticos
          </h3>
          <dl className="grid gap-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Enviado por</dt>
              <dd>{order.sentByUserName ?? "—"}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Data envio</dt>
              <dd>{order.sentAt ? formatDateTime(order.sentAt) : "—"}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Recebido por</dt>
              <dd>{order.receivedByUserName ?? "—"}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Data recebimento</dt>
              <dd>{order.receivedAt ? formatDateTime(order.receivedAt) : "—"}</dd>
            </div>
          </dl>
        </section>

        {/* Dados Financeiros */}
        <section className="mb-6 rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 flex items-center gap-2 text-sm font-semibold text-foreground">
            <DollarSign className="h-4 w-4" />
            Resumo financeiro
          </h3>
          <dl className="grid gap-2 text-sm">
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Valor total itens</dt>
              <dd className="font-medium">{formatCurrency(order.totalValue)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Valor vendido</dt>
              <dd className="text-emerald-600">{formatCurrency(order.totalSoldValue)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Valor devolvido</dt>
              <dd>{formatCurrency(order.totalReturnedValue)}</dd>
            </div>
            <div className="flex justify-between">
              <dt className="text-muted-foreground">Valor pendente</dt>
              <dd>{formatCurrency(order.totalPendingValue)}</dd>
            </div>
            {(order.interbranchDebt ?? 0) > 0 && (
              <div className="flex justify-between border-t border-border pt-2">
                <dt className="text-muted-foreground">Débito interfilial</dt>
                <dd className="font-semibold text-rose-600">
                  {formatCurrency(order.interbranchDebt!)}
                </dd>
              </div>
            )}
          </dl>
        </section>

        {/* Itens */}
        <section className="mb-6 rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 text-sm font-semibold text-foreground">Itens do condicional</h3>
          <div className="space-y-3">
            {order.items.map((item) => (
              <div
                key={item.id}
                className="flex flex-col gap-2 rounded-lg border border-border p-3"
              >
                <div className="flex items-start justify-between gap-2">
                  <div className="min-w-0 flex-1">
                    <p className="font-medium text-foreground">
                      {item.product.code} — {item.product.name}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      {item.product.brand} {item.product.model} {item.product.color}
                    </p>
                  </div>
                  <ConditionalStatusBadge status={item.status} type="item" />
                </div>
                <div className="flex flex-wrap gap-4 text-xs text-muted-foreground">
                  <span>Qtd: {item.quantity}</span>
                  <span>Vendido: {item.quantitySold}</span>
                  <span>Devolvido: {item.quantityReturned}</span>
                  <span>Pendente: {item.quantityPending}</span>
                  <span>Proprietário: {getBranchName(item.originBranchId)}</span>
                  <span>Atual: {getBranchName(item.currentBranchId)}</span>
                  <span className="font-medium text-foreground">
                    {formatCurrency(item.totalSaleValue)}
                  </span>
                </div>
                <div className="flex flex-wrap gap-2 pt-1">
                  {item.status === "received_at_destination" && (
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => registerReturn(order.id, item.id)}
                    >
                      <RotateCcw className="mr-1 h-3 w-3" />
                      Registrar devolução
                    </Button>
                  )}
                  {["received_at_destination", "delivered_to_customer"].includes(item.status) &&
                    item.quantityPending > 0 && (
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() => convertToSale(order.id, item.id)}
                      >
                        <ShoppingCart className="mr-1 h-3 w-3" />
                        Converter em venda
                      </Button>
                    )}
                </div>
              </div>
            ))}
          </div>
        </section>

        {/* Acerto interfilial */}
        {order.settlement && (
          <section className="mb-6 rounded-xl border border-border bg-card p-4">
            <h3 className="mb-3 text-sm font-semibold text-foreground">Acerto interfilial</h3>
            <div className="space-y-2">
              <div className="flex justify-between text-sm">
                <span className="text-muted-foreground">
                  {getBranchName(order.settlement.destinationBranchId)} deve para{" "}
                  {getBranchName(order.settlement.originBranchId)}
                </span>
                <span className="font-semibold text-rose-600">
                  {formatCurrency(order.settlement.totalValue)}
                </span>
              </div>
              <ConditionalStatusBadge
                status={order.settlement.status}
                type="settlement"
              />
            </div>
          </section>
        )}

        {/* Timeline */}
        <section className="mb-6 rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 flex items-center gap-2 text-sm font-semibold text-foreground">
            <History className="h-4 w-4" />
            Histórico de movimentações
          </h3>
          <div className="space-y-3">
            {timeline.length === 0 ? (
              <p className="text-sm text-muted-foreground">Nenhum evento registrado.</p>
            ) : (
              timeline
                .slice()
                .reverse()
                .map((ev) => (
                  <div
                    key={ev.id}
                    className="flex gap-3 rounded-lg border-l-2 border-primary/40 bg-muted/20 py-2 pl-3"
                  >
                    <div className="min-w-0 flex-1">
                      <p className="text-sm font-medium text-foreground">{ev.action}</p>
                      <p className="text-xs text-muted-foreground">
                        {formatDateTime(ev.date)} · {ev.userName} · {ev.branchName}
                      </p>
                      {ev.note && (
                        <p className="mt-1 text-xs italic text-muted-foreground">{ev.note}</p>
                      )}
                    </div>
                  </div>
                ))
            )}
          </div>
        </section>

        {/* Ações */}
        <section className=" rounded-xl border border-border bg-card p-4">
          <h3 className="mb-3 text-sm font-semibold text-foreground">Ações operacionais</h3>
          <div className="flex flex-wrap gap-2">
            {canReceive && (
              <Button onClick={() => confirmReceive(order.id)}>
                <Package className="mr-2 h-4 w-4" />
                Confirmar recebimento
              </Button>
            )}
          </div>
        </section>
      </div>
    </div>
  );
}
