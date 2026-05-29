"use client";

import { useEffect, useMemo, useState } from "react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { cn } from "@/lib/utils";
import { isApiError } from "@/lib/apiFetch";
import { AlertTriangle, RefreshCcw, Search } from "lucide-react";

type StockBalanceRow = {
  productId: string;
  productName: string;
  sku?: string | null;
  brandName?: string | null;
  categoryName?: string | null;
  physicalQty: number;
  availableQty: number;
  reservedQty: number;
  averageCost?: number | null;
  totalValue?: number | null;
  status: string;
};

type StockBalancesResponse = {
  items: StockBalanceRow[];
  total: number;
  page: number;
  pageSize: number;
};

function formatQty(value: number) {
  return value.toLocaleString("pt-BR", { maximumFractionDigits: 2 });
}

function formatBRL(value?: number | null) {
  if (value == null || !Number.isFinite(value)) return "—";
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function statusLabel(status: string) {
  if (status === "active") return "Ativo";
  if (status === "inactive") return "Inativo";
  if (status === "blocked") return "Bloqueado";
  return status;
}

function statusTone(status: string) {
  if (status === "active") return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
  if (status === "inactive") return "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300";
  if (status === "blocked") return "bg-rose-500/12 text-rose-700 dark:text-rose-300";
  return "bg-white/5 text-zinc-300";
}

function stockTone(available: number) {
  if (available <= 0) return "bg-rose-500/12 text-rose-700 dark:text-rose-300";
  if (available <= 2) return "bg-amber-500/15 text-amber-700 dark:text-amber-300";
  return "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300";
}

export default function EstoqueGeralPage() {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockBalancesResponse | null>(null);

  const [q, setQ] = useState("");
  const [category, setCategory] = useState<string>("all");
  const [brand, setBrand] = useState<string>("all");
  const [status, setStatus] = useState<string>("all");
  const [lowStock, setLowStock] = useState<string>("all");
  const [page, setPage] = useState(1);

  function buildQuery() {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "50");
    if (q.trim()) params.set("q", q.trim());
    if (category !== "all") params.set("category", category);
    if (brand !== "all") params.set("brand", brand);
    if (status !== "all") params.set("status", status);
    if (lowStock !== "all") params.set("lowStock", lowStock);
    return params;
  }

  async function load(signal?: AbortSignal) {
    setLoading(true);
    setError(null);

    try {
      const url = new URL("/api/stock/balances", window.location.origin);
      url.search = buildQuery().toString();

      const res = await fetch(url.toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;

      if (!res.ok) {
        const message = typeof payload?.message === "string" ? payload.message : "Falha ao carregar estoque";
        throw new Error(message);
      }

      setData(payload as StockBalancesResponse);
    } catch (err) {
      if ((err as any)?.name === "AbortError") return;
      if (isApiError(err)) {
        setError(err.message);
      } else {
        setError(err instanceof Error ? err.message : "Erro inesperado");
      }
      setData(null);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, q, category, brand, status, lowStock]);

  useEffect(() => {
    setPage(1);
  }, [q, category, brand, status, lowStock]);

  const items = useMemo(() => data?.items ?? [], [data?.items]);

  const categories = useMemo(() => {
    const set = new Set<string>();
    for (const it of items) {
      if (it.categoryName) set.add(it.categoryName);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b, "pt-BR"));
  }, [items]);

  const brands = useMemo(() => {
    const set = new Set<string>();
    for (const it of items) {
      if (it.brandName) set.add(it.brandName);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b, "pt-BR"));
  }, [items]);

  const summary = useMemo(() => {
    const totalSkus = data?.total ?? items.length;
    const physical = items.reduce((acc, it) => acc + (it.physicalQty ?? 0), 0);
    const reserved = items.reduce((acc, it) => acc + (it.reservedQty ?? 0), 0);
    const value = items.reduce((acc, it) => acc + (it.totalValue ?? 0), 0);
    return { totalSkus, physical, reserved, value };
  }, [data?.total, items]);

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: "stock-total",
        label: "SKUs",
        value: String(summary.totalSkus),
        trend: "neutral",
        comparisonLabel: "Página atual",
        comparisonValue: `${data?.total ?? 0} no total`
      },
      {
        id: "stock-physical",
        label: "Físico",
        value: formatQty(summary.physical),
        trend: "neutral",
        comparisonLabel: "Após filtros",
        comparisonValue: "Saldo físico"
      },
      {
        id: "stock-reserved",
        label: "Reservado",
        value: formatQty(summary.reserved),
        trend: "neutral",
        comparisonLabel: "Após filtros",
        comparisonValue: "Comprometido"
      },
      {
        id: "stock-value",
        label: "Valor total",
        value: formatBRL(summary.value),
        trend: "neutral",
        comparisonLabel: "Custo médio",
        comparisonValue: "Físico × custo"
      }
    ],
    [data?.total, summary.physical, summary.reserved, summary.totalSkus, summary.value]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Estoque geral"
          subtitle="Visão consolidada do estoque com filtros, KPIs e detalhamento por produto."
        />
      }
      statusCard={
        <div className="space-y-5">
          <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
            <div className="relative flex-1">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                value={q}
                onChange={(e) => setQ(e.target.value)}
                placeholder="Buscar por produto ou SKU..."
                className="pl-9"
              />
            </div>

            <div className="grid grid-cols-2 gap-3 sm:flex sm:items-center">
              <Select value={category} onValueChange={setCategory}>
                <SelectTrigger className="w-full sm:w-[190px]">
                  <SelectValue placeholder="Categoria" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas categorias</SelectItem>
                  {categories.map((c) => (
                    <SelectItem key={c} value={c}>
                      {c}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <Select value={brand} onValueChange={setBrand}>
                <SelectTrigger className="w-full sm:w-[170px]">
                  <SelectValue placeholder="Marca" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas marcas</SelectItem>
                  {brands.map((b) => (
                    <SelectItem key={b} value={b}>
                      {b}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <Select value={status} onValueChange={setStatus}>
                <SelectTrigger className="w-full sm:w-[160px]">
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos status</SelectItem>
                  <SelectItem value="active">Ativo</SelectItem>
                  <SelectItem value="inactive">Inativo</SelectItem>
                  <SelectItem value="blocked">Bloqueado</SelectItem>
                </SelectContent>
              </Select>

              <Select value={lowStock} onValueChange={setLowStock}>
                <SelectTrigger className="w-full sm:w-[170px]">
                  <SelectValue placeholder="Estoque" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos</SelectItem>
                  <SelectItem value="low">Estoque baixo</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <Button variant="outline" className="sm:ml-auto" onClick={() => load()} disabled={loading}>
              <RefreshCcw className={cn("mr-2 h-4 w-4", loading && "animate-spin")} />
              Atualizar
            </Button>
          </div>

          <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {loading && !data
              ? Array.from({ length: 4 }).map((_, i) => (
                  <div key={i} className="card-premium rounded-[20px] p-6">
                    <div className="h-4 w-24 rounded-full bg-muted/50" />
                    <div className="mt-3 h-8 w-32 rounded-full bg-muted/40" />
                  </div>
                ))
              : kpis.map((item, i) => <KpiCard key={item.id} item={item} compact index={i} />)}
          </section>
        </div>
      }
    >
      {error ? (
        <div className="rounded-[20px] border border-rose-500/20 bg-rose-500/5 p-5 text-sm">
          <div className="flex items-start gap-3">
            <AlertTriangle className="mt-0.5 h-4 w-4 text-rose-600" />
            <div className="min-w-0">
              <p className="font-semibold text-rose-700 dark:text-rose-200">Falha ao carregar</p>
              <p className="mt-1 text-rose-700/80 dark:text-rose-200/80">{error}</p>
              <div className="mt-4">
                <Button variant="outline" onClick={() => load()} disabled={loading}>
                  Tentar novamente
                </Button>
              </div>
            </div>
          </div>
        </div>
      ) : (
        <RegistryListTable
          columns={[
            {
              key: "product",
              header: "Produto",
              render: (row: StockBalanceRow) => (
                <div className="min-w-0">
                  <div className="flex items-center gap-2">
                    <span className="font-semibold text-foreground">{row.productName}</span>
                    <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", statusTone(row.status))}>
                      {statusLabel(row.status)}
                    </Badge>
                  </div>
                  <div className="mt-1 text-[12px] text-muted-foreground">
                    {row.sku ? `SKU ${row.sku}` : "SKU —"}
                    {row.brandName ? ` • ${row.brandName}` : ""}
                    {row.categoryName ? ` • ${row.categoryName}` : ""}
                  </div>
                </div>
              )
            },
            {
              key: "physicalQty",
              header: "Físico",
              render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatQty(row.physicalQty)}</span>
            },
            {
              key: "availableQty",
              header: "Disponível",
              render: (row: StockBalanceRow) => (
                <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", stockTone(row.availableQty))}>
                  {formatQty(row.availableQty)}
                </Badge>
              )
            },
            {
              key: "reservedQty",
              header: "Reservado",
              render: (row: StockBalanceRow) => <span className="tabular-nums text-muted-foreground">{formatQty(row.reservedQty)}</span>
            },
            {
              key: "averageCost",
              header: "Custo médio",
              render: (row: StockBalanceRow) => <span className="tabular-nums">{formatBRL(row.averageCost)}</span>
            },
            {
              key: "totalValue",
              header: "Valor total",
              render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatBRL(row.totalValue)}</span>
            }
          ]}
          data={items}
          rowKey={(row) => row.productId}
          isLoading={loading && !data}
          emptyMessage="Nenhum item encontrado para os filtros selecionados."
        />
      )}

      <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <p className="text-xs text-muted-foreground">
          Exibindo {items.length} de {data?.total ?? 0} itens na página {data?.page ?? 1}.
        </p>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={loading || (data?.page ?? 1) <= 1}>
            Anterior
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() => setPage((p) => p + 1)}
            disabled={loading || Boolean(data && data.page * data.pageSize >= data.total)}
          >
            Próxima
          </Button>
        </div>
      </div>
    </RegistryPageLayout>
  );
}
