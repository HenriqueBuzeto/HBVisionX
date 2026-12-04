"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { cn } from "@/lib/utils";
import { isApiError } from "@/lib/apiFetch";
import {
  AlertTriangle,
  RefreshCcw,
  Search,
  ArrowRightLeft,
  Store,
  Layers,
  History,
  TrendingDown,
  Building2,
  ExternalLink
} from "lucide-react";

type BranchListItem = {
  id: string;
  name: string;
  code?: string | null;
  status: string;
};

type StockBalanceRow = {
  productId: string;
  productName: string;
  sku?: string | null;
  brandName?: string | null;
  categoryName?: string | null;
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

type StockMovementRow = {
  id: string;
  createdAt: string;
  productId: string;
  productName: string;
  sku?: string | null;
  movementType: string;
  quantityDelta: number;
  quantityBefore: number;
  quantityAfter: number;
  origin?: string | null;
  userId?: string | null;
  userName?: string | null;
  status: string;
};

type StockMovementsResponse = {
  items: StockMovementRow[];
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

function formatDateTime(iso: string) {
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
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

function movementTypeLabel(mt: string) {
  if (!mt) return "—";
  const norm = mt.replace(/_/g, " ").toLowerCase();
  return norm.charAt(0).toUpperCase() + norm.slice(1);
}

export default function EstoquePorFilialPage() {
  const router = useRouter();
  const [viewMode, setViewMode] = useState<"filial" | "matriz">("filial");
  const [branchesLoading, setBranchesLoading] = useState(false);
  const [branches, setBranches] = useState<BranchListItem[]>([]);
  const [branchId, setBranchId] = useState<string>("");
  const [compareBranchId, setCompareBranchId] = useState<string>("");

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockBalancesResponse | null>(null);
  const [compareData, setCompareData] = useState<StockBalancesResponse | null>(null);

  const [q, setQ] = useState("");
  const [page, setPage] = useState(1);

  const [selectedProduct, setSelectedProduct] = useState<StockBalanceRow | null>(null);
  const [lastMovementByProductId, setLastMovementByProductId] = useState<Record<string, StockMovementRow | undefined>>({});

  async function loadBranches(signal?: AbortSignal) {
    setBranchesLoading(true);
    try {
      const res = await fetch(new URL("/api/branches", window.location.origin).toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar filiais");
      const list = (Array.isArray(payload) ? payload : []) as BranchListItem[];
      const activeList = list.filter((b) => b.status === "active");
      setBranches(activeList);

      if (!branchId && activeList.length > 0) {
        setBranchId(activeList[0].id);
        if (activeList.length > 1) {
          setCompareBranchId(activeList[1].id);
        }
      }
    } catch {
      setBranches([]);
    } finally {
      setBranchesLoading(false);
    }
  }

  function buildBalancesQuery(bId: string) {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "50");
    params.set("branchId", bId);
    if (q.trim()) params.set("q", q.trim());
    return params;
  }

  async function loadBalances(signal?: AbortSignal) {
    if (!branchId) return;

    setLoading(true);
    setError(null);

    try {
      const url = new URL("/api/stock/balances", window.location.origin);
      url.search = buildBalancesQuery(branchId).toString();

      const res = await fetch(url.toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar estoque da filial");
      setData(payload as StockBalancesResponse);

      // Carregar filial de comparação se em modo matriz
      if (viewMode === "matriz" && compareBranchId && compareBranchId !== branchId) {
        const compareUrl = new URL("/api/stock/balances", window.location.origin);
        compareUrl.search = buildBalancesQuery(compareBranchId).toString();
        const compareRes = await fetch(compareUrl.toString(), { signal });
        if (compareRes.ok) {
          const compPayload = await compareRes.json();
          setCompareData(compPayload);
        }
      }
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

  async function loadLastMovements(input: { branchId: string; signal?: AbortSignal }) {
    const url = new URL("/api/stock/movements", window.location.origin);
    const params = new URLSearchParams();
    params.set("branchId", input.branchId);
    params.set("page", "1");
    params.set("pageSize", "200");
    url.search = params.toString();

    const res = await fetch(url.toString(), { signal: input.signal });
    const payload = (await res.json().catch(() => null)) as any;
    if (!res.ok) return;

    const response = payload as StockMovementsResponse;
    const map: Record<string, StockMovementRow | undefined> = {};

    for (const m of response.items ?? []) {
      if (!map[m.productId]) {
        map[m.productId] = m;
      }
    }

    setLastMovementByProductId(map);
  }

  useEffect(() => {
    const controller = new AbortController();
    loadBranches(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    setPage(1);
  }, [branchId, compareBranchId, q, viewMode]);

  useEffect(() => {
    if (!branchId) return;
    const controller = new AbortController();
    loadBalances(controller.signal);
    loadLastMovements({ branchId, signal: controller.signal });
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [branchId, compareBranchId, page, q, viewMode]);

  const branch = useMemo(() => branches.find((b) => b.id === branchId) ?? null, [branchId, branches]);
  const compareBranch = useMemo(() => branches.find((b) => b.id === compareBranchId) ?? null, [compareBranchId, branches]);

  const items = data?.items ?? [];

  const compareMap = useMemo(() => {
    const map: Record<string, StockBalanceRow> = {};
    for (const it of compareData?.items ?? []) {
      map[it.productId] = it;
    }
    return map;
  }, [compareData?.items]);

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

  const branchKpis: KpiItem[] = useMemo(() => [
    {
      id: "branch-skus",
      label: "SKUs no Estabelecimento",
      value: String(summary.totalSkus),
      trend: "neutral",
      comparisonLabel: branch?.name ?? "Filial",
      comparisonValue: "Catálogo Alocado"
    },
    {
      id: "branch-available",
      label: "Quantidade Disponível",
      value: formatQty(summary.totalAvailable),
      trend: "positive",
      comparisonLabel: "Disponível para venda",
      comparisonValue: "Livre"
    },
    {
      id: "branch-reserved",
      label: "Reservado / Pedidos",
      value: formatQty(summary.totalReserved),
      trend: summary.totalReserved > 0 ? "negative" : "neutral",
      comparisonLabel: "Comprometido",
      comparisonValue: "Em separação"
    },
    {
      id: "branch-low",
      label: "Abaixo do Mínimo",
      value: String(summary.belowMinimumCount),
      trend: summary.belowMinimumCount > 0 ? "negative" : "positive",
      comparisonLabel: "Risco de Ruptura",
      comparisonValue: "Reposição"
    },
    {
      id: "branch-transit",
      label: "Em Trânsito para Filial",
      value: formatQty(summary.totalInTransit),
      trend: "neutral",
      comparisonLabel: "Aguardando recebimento",
      comparisonValue: "Transferências"
    }
  ], [branch?.name, summary]);

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Estoque por Filial"
            subtitle="Acompanhe e compare a disponibilidade de mercadorias entre os estabelecimentos autorizados."
            actions={
              <div className="flex items-center gap-2">
                <Tabs value={viewMode} onValueChange={(v) => setViewMode(v as any)} className="w-[260px]">
                  <TabsList className="grid w-full grid-cols-2">
                    <TabsTrigger value="filial" className="text-xs">Visão Filial</TabsTrigger>
                    <TabsTrigger value="matriz" className="text-xs">Matriz Rede</TabsTrigger>
                  </TabsList>
                </Tabs>
                <Button
                  variant="default"
                  size="sm"
                  className="gap-1.5"
                  onClick={() => router.push("/estoque/transferencias")}
                >
                  <ArrowRightLeft className="h-4 w-4" />
                  Transferência
                </Button>
              </div>
            }
          />
        }
        statusCard={
          <div className="space-y-4">
            <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
              <div className="flex flex-wrap items-center gap-3">
                <div className="w-full sm:w-[260px]">
                  <Select value={branchId} onValueChange={setBranchId} disabled={branchesLoading}>
                    <SelectTrigger className="w-full">
                      <SelectValue placeholder="Selecione a filial principal" />
                    </SelectTrigger>
                    <SelectContent>
                      {branches.map((b) => (
                        <SelectItem key={b.id} value={b.id}>
                          {b.name}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                {viewMode === "matriz" && (
                  <div className="w-full sm:w-[260px]">
                    <Select value={compareBranchId} onValueChange={setCompareBranchId} disabled={branchesLoading}>
                      <SelectTrigger className="w-full">
                        <SelectValue placeholder="Filial para comparação" />
                      </SelectTrigger>
                      <SelectContent>
                        {branches
                          .filter((b) => b.id !== branchId)
                          .map((b) => (
                            <SelectItem key={b.id} value={b.id}>
                              Comparar com: {b.name}
                            </SelectItem>
                          ))}
                      </SelectContent>
                    </Select>
                  </div>
                )}

                <div className="relative w-full sm:w-[320px]">
                  <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                  <Input
                    value={q}
                    onChange={(e) => setQ(e.target.value)}
                    placeholder="Buscar por produto ou SKU..."
                    className="pl-9"
                    disabled={!branchId}
                  />
                </div>
              </div>

              <Button
                variant="outline"
                className="sm:ml-auto"
                onClick={() => loadBalances()}
                disabled={!branchId || loading}
              >
                <RefreshCcw className={cn("mr-2 h-4 w-4", loading && "animate-spin")} />
                Atualizar
              </Button>
            </div>

            {branchId && (
              <section className="grid gap-3 grid-cols-2 sm:grid-cols-3 lg:grid-cols-5">
                {branchKpis.map((item, i) => (
                  <KpiCard key={item.id} item={item} compact index={i} />
                ))}
              </section>
            )}
          </div>
        }
      >
        {!branchId ? (
          <div className="rounded-[20px] border border-dashed border-border/60 bg-card/40 p-8 text-center text-sm text-muted-foreground">
            Selecione uma filial para visualizar a posição de estoque.
          </div>
        ) : error ? (
          <div className="rounded-[20px] border border-rose-500/20 bg-rose-500/5 p-5 text-sm">
            <div className="flex items-start gap-3">
              <AlertTriangle className="mt-0.5 h-4 w-4 text-rose-600" />
              <div className="min-w-0">
                <p className="font-semibold text-rose-700 dark:text-rose-200">Falha ao carregar</p>
                <p className="mt-1 text-rose-700/80 dark:text-rose-200/80">{error}</p>
                <div className="mt-4">
                  <Button variant="outline" onClick={() => loadBalances()} disabled={loading}>
                    Tentar novamente
                  </Button>
                </div>
              </div>
            </div>
          </div>
        ) : viewMode === "filial" ? (
          <>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <Badge variant="secondary" className="rounded-full bg-primary/10 text-primary border border-primary/20">
                  {branch?.name ?? "Filial Selecionada"}
                </Badge>
                <p className="text-xs text-muted-foreground">Clique em qualquer produto para inspecionar o saldo detalhado.</p>
              </div>
            </div>

            <RegistryListTable
              columns={[
                {
                  key: "product",
                  header: "Produto",
                  render: (row: StockBalanceRow) => {
                    const last = lastMovementByProductId[row.productId];
                    return (
                      <div className="min-w-0">
                        <div className="flex items-center gap-2">
                          <span className="font-semibold text-foreground hover:underline">{row.productName}</span>
                          <Badge variant="secondary" className={cn("rounded-full px-2.5 py-0.5 text-[11px] font-semibold", statusTone(row.status))}>
                            {statusLabel(row.status)}
                          </Badge>
                        </div>
                        <div className="mt-1 text-[12px] text-muted-foreground">
                          {row.sku ? `SKU ${row.sku}` : "SKU —"}
                          {last?.createdAt ? ` • Última mov.: ${formatDateTime(last.createdAt)}` : " • Sem movimentação recente"}
                        </div>
                      </div>
                    );
                  }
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
                  key: "actions",
                  header: "Ações",
                  render: (row: StockBalanceRow) => (
                    <Button
                      variant="ghost"
                      size="sm"
                      className="gap-1 text-xs"
                      onClick={() => router.push(`/estoque/transferencias?productId=${row.productId}&destinationBranchId=${branchId}`)}
                    >
                      <ArrowRightLeft className="h-3.5 w-3.5" />
                      Abastecer
                    </Button>
                  )
                }
              ]}
              data={items}
              rowKey={(row) => row.productId}
              isLoading={loading && !data}
              onRowClick={(row) => setSelectedProduct(row)}
              emptyMessage="Nenhum item encontrado para esta filial."
            />

            <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
              <p className="text-xs text-muted-foreground">
                Exibindo {items.length} itens na página {data?.page ?? 1}.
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
          </>
        ) : (
          /* MODO MATRIZ COMPARATIVA DE REDE */
          <>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <Badge variant="outline" className="bg-primary/5 text-primary border-primary/20">
                  {branch?.name} vs {compareBranch?.name ?? "Selecione uma filial"}
                </Badge>
                <p className="text-xs text-muted-foreground">Comparativo de disponibilidade e redistribuição inteligente entre lojas.</p>
              </div>
            </div>

            <RegistryListTable
              columns={[
                {
                  key: "product",
                  header: "Produto",
                  render: (row: StockBalanceRow) => (
                    <div className="min-w-0">
                      <span className="font-semibold text-foreground">{row.productName}</span>
                      <div className="mt-0.5 text-[11px] text-muted-foreground font-mono">
                        {row.sku ? `SKU ${row.sku}` : "SKU —"}
                      </div>
                    </div>
                  )
                },
                {
                  key: "originAvailable",
                  header: `Disp. ${branch?.name ?? "Origem"}`,
                  render: (row: StockBalanceRow) => (
                    <Badge variant="secondary" className={cn("rounded-full px-2.5 py-0.5 text-[11px] font-semibold", stockTone(row.availableQuantity))}>
                      {formatQty(row.availableQuantity)}
                    </Badge>
                  )
                },
                {
                  key: "compareAvailable",
                  header: `Disp. ${compareBranch?.name ?? "Destino"}`,
                  render: (row: StockBalanceRow) => {
                    const compItem = compareMap[row.productId];
                    const compQty = compItem?.availableQuantity ?? 0;
                    return (
                      <Badge variant="secondary" className={cn("rounded-full px-2.5 py-0.5 text-[11px] font-semibold", stockTone(compQty))}>
                        {formatQty(compQty)}
                      </Badge>
                    );
                  }
                },
                {
                  key: "networkTotal",
                  header: "Total Combinado",
                  render: (row: StockBalanceRow) => {
                    const compItem = compareMap[row.productId];
                    const totalCombined = row.availableQuantity + (compItem?.availableQuantity ?? 0);
                    return <span className="tabular-nums font-bold text-foreground">{formatQty(totalCombined)}</span>;
                  }
                },
                {
                  key: "opportunity",
                  header: "Oportunidade",
                  render: (row: StockBalanceRow) => {
                    const compItem = compareMap[row.productId];
                    const compQty = compItem?.availableQuantity ?? 0;

                    if (row.availableQuantity > 5 && compQty <= 1) {
                      return (
                        <Badge variant="outline" className="text-emerald-600 border-emerald-500/30 bg-emerald-500/5 text-[10px]">
                          Excesso $\rightarrow$ Abastecer {compareBranch?.name}
                        </Badge>
                      );
                    }
                    if (row.availableQuantity <= 1 && compQty > 5) {
                      return (
                        <Badge variant="outline" className="text-amber-600 border-amber-500/30 bg-amber-500/5 text-[10px]">
                          Puxar de {compareBranch?.name}
                        </Badge>
                      );
                    }
                    return <span className="text-muted-foreground text-xs">Equilibrado</span>;
                  }
                },
                {
                  key: "actions",
                  header: "Ação",
                  render: (row: StockBalanceRow) => (
                    <Button
                      variant="outline"
                      size="sm"
                      className="gap-1 text-xs h-7"
                      onClick={() => router.push(`/estoque/transferencias?productId=${row.productId}&originBranchId=${branchId}&destinationBranchId=${compareBranchId}`)}
                    >
                      <ArrowRightLeft className="h-3 w-3" />
                      Solicitar
                    </Button>
                  )
                }
              ]}
              data={items}
              rowKey={(row) => row.productId}
              isLoading={loading && !data}
              emptyMessage="Nenhum item para comparação."
            />
          </>
        )}
      </RegistryPageLayout>

      {/* DIALOG DE DRILLDOWN DO PRODUTO */}
      <Dialog open={Boolean(selectedProduct)} onOpenChange={(open) => (!open ? setSelectedProduct(null) : null)}>
        <DialogContent className="max-w-[780px] p-0 overflow-hidden bg-white dark:bg-neutral-950 border border-black/[0.06] dark:border-white/10 shadow-[0_18px_60px_rgba(0,0,0,0.22)] !rounded-md">
          <div className="relative">
            <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent" />
            <DialogHeader className="px-6 pt-5 pb-4 border-b bg-white dark:bg-neutral-950">
              <div className="flex items-start justify-between gap-4">
                <div>
                  <DialogTitle className="text-lg font-semibold tracking-tight">{selectedProduct?.productName ?? "Produto"}</DialogTitle>
                  <DialogDescription>
                    {branch?.name ?? "Filial"} • {selectedProduct?.sku ? `SKU ${selectedProduct.sku}` : "SKU —"}
                  </DialogDescription>
                </div>
                <Button
                  size="sm"
                  variant="outline"
                  className="gap-1.5 text-xs"
                  onClick={() => {
                    if (selectedProduct) {
                      router.push(`/estoque/transferencias?productId=${selectedProduct.productId}&destinationBranchId=${branchId}`);
                    }
                  }}
                >
                  <ArrowRightLeft className="h-3.5 w-3.5" />
                  Transferir para cá
                </Button>
              </div>
            </DialogHeader>

            <div className="max-h-[72vh] overflow-auto px-6 py-5 space-y-4">
              {selectedProduct ? (
                <div className="grid gap-3 sm:grid-cols-4">
                  <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-3">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Físico</p>
                    <p className="mt-1 text-xl font-semibold tabular-nums tracking-tight">{formatQty(selectedProduct.physicalQuantity)}</p>
                  </div>
                  <div className="!rounded-md border border-emerald-500/20 bg-emerald-500/5 p-3">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-emerald-600 dark:text-emerald-400">Disponível</p>
                    <p className="mt-1 text-xl font-semibold tabular-nums tracking-tight text-emerald-600 dark:text-emerald-400">{formatQty(selectedProduct.availableQuantity)}</p>
                  </div>
                  <div className="!rounded-md border border-amber-500/20 bg-amber-500/5 p-3">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-amber-600 dark:text-amber-400">Reservado</p>
                    <p className="mt-1 text-xl font-semibold tabular-nums tracking-tight text-amber-600 dark:text-amber-400">{formatQty(selectedProduct.reservedQuantity)}</p>
                  </div>
                  <div className="!rounded-md border border-blue-500/20 bg-blue-500/5 p-3">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-blue-600 dark:text-blue-400">Em Trânsito</p>
                    <p className="mt-1 text-xl font-semibold tabular-nums tracking-tight text-blue-600 dark:text-blue-400">{formatQty(selectedProduct.inTransitQuantity)}</p>
                  </div>
                </div>
              ) : null}

              <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-4">
                <p className="text-sm font-semibold">Última movimentação no Ledger</p>
                {selectedProduct ? (
                  (() => {
                    const m = lastMovementByProductId[selectedProduct.productId];
                    if (!m) {
                      return <p className="mt-2 text-sm text-muted-foreground">Nenhuma movimentação encontrada para esta filial.</p>;
                    }
                    return (
                      <div className="mt-4 grid gap-3 text-sm">
                        <div className="grid grid-cols-2 gap-3 !rounded-md border border-border/60 bg-muted/30 p-3">
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Data</p>
                            <p className="mt-0.5 font-medium">{formatDateTime(m.createdAt)}</p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Tipo</p>
                            <p className="mt-0.5 font-medium">{movementTypeLabel(m.movementType)}</p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Delta</p>
                            <p
                              className={cn(
                                "mt-0.5 font-semibold tabular-nums",
                                m.quantityDelta >= 0 ? "text-emerald-700 dark:text-emerald-300" : "text-rose-700 dark:text-rose-300"
                              )}
                            >
                              {m.quantityDelta >= 0 ? "+" : ""}
                              {formatQty(m.quantityDelta)}
                            </p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Origem</p>
                            <p className="mt-0.5 font-medium break-words">{m.origin ?? "—"}</p>
                          </div>
                        </div>

                        <div className="grid grid-cols-2 gap-3">
                          <div className="!rounded-md border border-border/60 bg-muted/30 p-3">
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Antes</p>
                            <p className="mt-0.5 font-semibold tabular-nums">{formatQty(m.quantityBefore)}</p>
                          </div>
                          <div className="!rounded-md border border-border/60 bg-muted/30 p-3">
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Depois</p>
                            <p className="mt-0.5 font-semibold tabular-nums">{formatQty(m.quantityAfter)}</p>
                          </div>
                        </div>
                      </div>
                    );
                  })()
                ) : null}
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </>
  );
}
