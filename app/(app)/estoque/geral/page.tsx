"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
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
import {
  AlertTriangle,
  RefreshCcw,
  Search,
  ArrowRightLeft,
  History,
  FileSpreadsheet,
  Boxes,
  Eye
} from "lucide-react";
import { ProductStockDrawer, ProductDetailDrawerItem } from "./_components/ProductStockDrawer";

type StockBalanceRow = {
  productId: string;
  productName: string;
  sku?: string | null;
  brandName?: string | null;
  categoryName?: string | null;
  branchName?: string | null;
  warehouseName?: string | null;
  physicalQuantity: number;
  availableQuantity: number;
  reservedQuantity: number;
  blockedQuantity: number;
  inTransitQuantity: number;
  minimumStock: number;
  averageCost?: number | null;
  inventoryValue?: number | null;
  status: string;
};

type StockBalanceSummary = {
  totalSkus: number;
  totalPhysical: number;
  totalReserved: number;
  totalAvailable: number;
  totalBlocked: number;
  totalInTransit: number;
  belowMinimumCount: number;
  totalValue?: number | null;
};

type StockBalancesResponse = {
  items: StockBalanceRow[];
  totalCount: number;
  page: number;
  pageSize: number;
  summary: StockBalanceSummary;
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
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockBalancesResponse | null>(null);

  const [q, setQ] = useState("");
  const [category, setCategory] = useState<string>("all");
  const [brand, setBrand] = useState<string>("all");
  const [status, setStatus] = useState<string>("all");
  const [lowStock, setLowStock] = useState<string>("all");
  const [page, setPage] = useState(1);

  const [selectedProduct, setSelectedProduct] = useState<ProductDetailDrawerItem | null>(null);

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

  const summary = data?.summary ?? {
    totalSkus: data?.totalCount ?? items.length,
    totalPhysical: items.reduce((acc, it) => acc + (it.physicalQuantity ?? 0), 0),
    totalReserved: items.reduce((acc, it) => acc + (it.reservedQuantity ?? 0), 0),
    totalAvailable: items.reduce((acc, it) => acc + (it.availableQuantity ?? 0), 0),
    totalBlocked: items.reduce((acc, it) => acc + (it.blockedQuantity ?? 0), 0),
    totalInTransit: items.reduce((acc, it) => acc + (it.inTransitQuantity ?? 0), 0),
    belowMinimumCount: items.filter((it) => it.minimumStock > 0 && it.availableQuantity < it.minimumStock).length,
    totalValue: items.reduce((acc, it) => acc + (it.inventoryValue ?? 0), 0)
  };

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: "stock-skus",
        label: "SKUs com Saldo",
        value: String(summary.totalSkus),
        trend: "neutral",
        comparisonLabel: "Total da Rede",
        comparisonValue: `${data?.totalCount ?? 0} produtos`
      },
      {
        id: "stock-physical",
        label: "Estoque Físico",
        value: formatQty(summary.totalPhysical),
        trend: "neutral",
        comparisonLabel: "Nas filiais",
        comparisonValue: "Próprio"
      },
      {
        id: "stock-available",
        label: "Disponível para Venda",
        value: formatQty(summary.totalAvailable),
        trend: "positive",
        comparisonLabel: "Físico - Reservado",
        comparisonValue: "Livre"
      },
      {
        id: "stock-reserved",
        label: "Comprometido",
        value: formatQty(summary.totalReserved),
        trend: summary.totalReserved > 0 ? "negative" : "neutral",
        comparisonLabel: "Reservas ativas",
        comparisonValue: "Em pedidos"
      },
      {
        id: "stock-transit",
        label: "Em Trânsito",
        value: formatQty(summary.totalInTransit),
        trend: "neutral",
        comparisonLabel: "Entre lojas",
        comparisonValue: "Logística"
      },
      {
        id: "stock-value",
        label: "Valor do Estoque",
        value: formatBRL(summary.totalValue),
        trend: "neutral",
        comparisonLabel: "Custo Médio",
        comparisonValue: "Patrimônio"
      }
    ],
    [data?.totalCount, summary]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Estoque Geral"
          subtitle="Acompanhe a posição e disponibilidade das mercadorias em toda a rede."
          actions={
            <div className="flex items-center gap-2">
              <Button
                variant="outline"
                size="sm"
                className="gap-1.5"
                onClick={() => router.push("/estoque/movimentacoes")}
              >
                <History className="h-4 w-4" />
                Consultar Movimentações
              </Button>
              <Button
                variant="outline"
                size="sm"
                className="gap-1.5"
                onClick={() => router.push("/estoque/transferencias")}
              >
                <ArrowRightLeft className="h-4 w-4" />
                Solicitar Transferência
              </Button>
              <Button
                variant="default"
                size="sm"
                className="gap-1.5"
                onClick={() => router.push("/estoque/inventario")}
              >
                <Boxes className="h-4 w-4" />
                Abrir Inventário
              </Button>
            </div>
          }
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
                placeholder="Buscar por produto, SKU ou código..."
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

          <section className="grid gap-4 grid-cols-2 sm:grid-cols-3 lg:grid-cols-6">
            {loading && !data
              ? Array.from({ length: 6 }).map((_, i) => (
                  <div key={i} className="card-premium rounded-[20px] p-4">
                    <div className="h-3 w-20 rounded-full bg-muted/50" />
                    <div className="mt-2 h-6 w-24 rounded-full bg-muted/40" />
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
                <div className="min-w-0 cursor-pointer" onClick={() => setSelectedProduct({
                  productId: row.productId,
                  productName: row.productName,
                  sku: row.sku,
                  brandName: row.brandName,
                  categoryName: row.categoryName,
                  physicalQty: row.physicalQuantity,
                  availableQty: row.availableQuantity,
                  reservedQty: row.reservedQuantity,
                  blockedQty: row.blockedQuantity,
                  inTransitQty: row.inTransitQuantity,
                  minimumStock: row.minimumStock,
                  averageCost: row.averageCost,
                  totalValue: row.inventoryValue,
                  status: row.status
                })}>
                  <div className="flex items-center gap-2">
                    <span className="font-semibold text-foreground hover:underline">{row.productName}</span>
                    <Badge variant="secondary" className={cn("rounded-full px-2.5 py-0.5 text-[11px] font-semibold", statusTone(row.status))}>
                      {statusLabel(row.status)}
                    </Badge>
                  </div>
                  <div className="mt-1 text-[12px] text-muted-foreground flex items-center gap-1.5 flex-wrap">
                    <span className="font-mono">{row.sku ? `SKU ${row.sku}` : "SKU —"}</span>
                    {row.brandName ? ` • ${row.brandName}` : ""}
                    {row.categoryName ? ` • ${row.categoryName}` : ""}
                    {row.branchName ? ` • Filial: ${row.branchName}` : ""}
                  </div>
                </div>
              )
            },
            {
              key: "physicalQuantity",
              header: "Físico",
              render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatQty(row.physicalQuantity)}</span>
            },
            {
              key: "availableQuantity",
              header: "Disponível",
              render: (row: StockBalanceRow) => (
                <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", stockTone(row.availableQuantity))}>
                  {formatQty(row.availableQuantity)}
                </Badge>
              )
            },
            {
              key: "reservedQuantity",
              header: "Reservado",
              render: (row: StockBalanceRow) => <span className="tabular-nums text-muted-foreground">{formatQty(row.reservedQuantity)}</span>
            },
            {
              key: "inTransitQuantity",
              header: "Em Trânsito",
              render: (row: StockBalanceRow) => (
                <span className="tabular-nums text-blue-600 dark:text-blue-400 font-medium">
                  {row.inTransitQuantity > 0 ? formatQty(row.inTransitQuantity) : "—"}
                </span>
              )
            },
            {
              key: "minimumStock",
              header: "Mínimo",
              render: (row: StockBalanceRow) => (
                <span className="tabular-nums text-muted-foreground">
                  {row.minimumStock > 0 ? formatQty(row.minimumStock) : "—"}
                </span>
              )
            },
            {
              key: "averageCost",
              header: "Custo Médio",
              render: (row: StockBalanceRow) => <span className="tabular-nums">{formatBRL(row.averageCost)}</span>
            },
            {
              key: "inventoryValue",
              header: "Valor Total",
              render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatBRL(row.inventoryValue)}</span>
            },
            {
              key: "actions",
              header: "Ações",
              render: (row: StockBalanceRow) => (
                <Button
                  variant="ghost"
                  size="sm"
                  className="h-8 w-8 p-0"
                  onClick={() => setSelectedProduct({
                    productId: row.productId,
                    productName: row.productName,
                    sku: row.sku,
                    brandName: row.brandName,
                    categoryName: row.categoryName,
                    physicalQty: row.physicalQuantity,
                    availableQty: row.availableQuantity,
                    reservedQty: row.reservedQuantity,
                    blockedQty: row.blockedQuantity,
                    inTransitQty: row.inTransitQuantity,
                    minimumStock: row.minimumStock,
                    averageCost: row.averageCost,
                    totalValue: row.inventoryValue,
                    status: row.status
                  })}
                >
                  <Eye className="h-4 w-4" />
                </Button>
              )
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
          Exibindo {items.length} de {data?.totalCount ?? 0} itens na página {data?.page ?? 1}.
        </p>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={loading || (data?.page ?? 1) <= 1}>
            Anterior
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() => setPage((p) => p + 1)}
            disabled={loading || Boolean(data && data.page * data.pageSize >= data.totalCount)}
          >
            Próxima
          </Button>
        </div>
      </div>

      <ProductStockDrawer
        product={selectedProduct}
        open={Boolean(selectedProduct)}
        onOpenChange={(open) => {
          if (!open) setSelectedProduct(null);
        }}
      />
    </RegistryPageLayout>
  );
}

