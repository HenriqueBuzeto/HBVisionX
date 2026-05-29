"use client";

import { useConditional } from "../ConditionalContext";
import type { ConditionalOrderStatus } from "../types";
import { ORDER_STATUS_LABELS } from "../utils/statusLabels";

export function ConditionalFilters() {
  const { filters, setFilters, branches, customers } = useConditional();

  const statusOptions: { value: ConditionalOrderStatus; label: string }[] = Object.entries(
    ORDER_STATUS_LABELS
  ).map(([value, label]) => ({ value: value as ConditionalOrderStatus, label }));

  return (
    <section className="rounded-xl border border-border bg-card p-4 shadow-sm">
      <p className="mb-3 text-sm font-medium text-foreground">Filtros</p>
      <div className="grid gap-3 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-5">
        <input
          type="text"
          placeholder="Buscar por número"
          value={filters.search ?? ""}
          onChange={(e) => setFilters((f) => ({ ...f, search: e.target.value || undefined }))}
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        />
        <select
          value={filters.originBranchId ?? ""}
          onChange={(e) =>
            setFilters((f) => ({
              ...f,
              originBranchId: e.target.value || undefined,
            }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <option value="">Filial origem</option>
          {branches.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <select
          value={filters.destinationBranchId ?? ""}
          onChange={(e) =>
            setFilters((f) => ({
              ...f,
              destinationBranchId: e.target.value || undefined,
            }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <option value="">Filial destino</option>
          {branches.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <select
          value={filters.status ?? ""}
          onChange={(e) =>
            setFilters((f) => ({
              ...f,
              status: (e.target.value || undefined) as ConditionalOrderStatus | undefined,
            }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <option value="">Status</option>
          {statusOptions.map((o) => (
            <option key={o.value} value={o.value}>
              {o.label}
            </option>
          ))}
        </select>
        <select
          value={filters.customerId ?? ""}
          onChange={(e) =>
            setFilters((f) => ({
              ...f,
              customerId: e.target.value || undefined,
            }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        >
          <option value="">Cliente</option>
          {customers.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
        <input
          type="date"
          placeholder="Data início"
          value={filters.dateFrom ?? ""}
          onChange={(e) =>
            setFilters((f) => ({ ...f, dateFrom: e.target.value || undefined }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        />
        <input
          type="date"
          placeholder="Data fim"
          value={filters.dateTo ?? ""}
          onChange={(e) =>
            setFilters((f) => ({ ...f, dateTo: e.target.value || undefined }))
          }
          className="h-9 rounded-lg border border-input bg-background px-3 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
        />
      </div>
    </section>
  );
}
