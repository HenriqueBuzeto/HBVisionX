"use client";

import { useEffect, useMemo, useState } from "react";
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
import { cn } from "@/lib/utils";
import { isApiError } from "@/lib/apiFetch";
import { AlertTriangle, RefreshCcw, Search } from "lucide-react";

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
  physicalQty: number;
  availableQty: number;
  reservedQty: number;
  status: string;
};

type StockBalancesResponse = {
  items: StockBalanceRow[];
  total: number;
  page: number;
  pageSize: number;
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

function movementTypeLabel(mt: string) {
  if (!mt) return "—";
  const norm = mt.replace(/_/g, " ").toLowerCase();
  return norm.charAt(0).toUpperCase() + norm.slice(1);
}

export default function EstoquePorFilialPage() {
  const [branchesLoading, setBranchesLoading] = useState(false);
  const [branches, setBranches] = useState<BranchListItem[]>([]);
  const [branchId, setBranchId] = useState<string>("");

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockBalancesResponse | null>(null);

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
      setBranches(list.filter((b) => b.status === "active"));

      if (!branchId && list.length > 0) {
        setBranchId(list[0].id);
      }
    } catch {
      setBranches([]);
    } finally {
      setBranchesLoading(false);
    }
  }

  function buildBalancesQuery() {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "50");
    params.set("branchId", branchId);
    if (q.trim()) params.set("q", q.trim());
    return params;
  }

  async function loadBalances(signal?: AbortSignal) {
    if (!branchId) return;

    setLoading(true);
    setError(null);

    try {
      const url = new URL("/api/stock/balances", window.location.origin);
      url.search = buildBalancesQuery().toString();

      const res = await fetch(url.toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar estoque da filial");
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
  }, [branchId, q]);

  useEffect(() => {
    if (!branchId) return;
    const controller = new AbortController();
    loadBalances(controller.signal);
    loadLastMovements({ branchId, signal: controller.signal });
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [branchId, page, q]);

  const branch = useMemo(() => branches.find((b) => b.id === branchId) ?? null, [branchId, branches]);

  const items = data?.items ?? [];

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Estoque por filial"
            subtitle="Selecione uma filial para analisar saldos por produto e consultar o detalhamento." 
          />
        }
        actionsBar={
          <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
            <div className="grid grid-cols-1 gap-3 sm:flex sm:items-center sm:gap-4">
              <Select value={branchId} onValueChange={setBranchId} disabled={branchesLoading}>
                <SelectTrigger className="w-full sm:w-[260px]">
                  <SelectValue placeholder="Selecione uma filial" />
                </SelectTrigger>
                <SelectContent>
                  {branches.map((b) => (
                    <SelectItem key={b.id} value={b.id}>
                      {b.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>

              <div className="relative w-full sm:w-[340px]">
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

            <Button variant="outline" className="sm:ml-auto" onClick={() => loadBalances()} disabled={!branchId || loading}>
              <RefreshCcw className={cn("mr-2 h-4 w-4", loading && "animate-spin")} />
              Atualizar
            </Button>
          </div>
        }
      >
        {!branchId ? (
          <div className="rounded-[20px] border border-dashed border-border/60 bg-card/40 p-8 text-center text-sm text-muted-foreground">
            Selecione uma filial para visualizar o estoque.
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
        ) : (
          <>
            <div className="mb-5 flex flex-wrap items-center gap-2">
              <Badge variant="secondary" className="rounded-full bg-white/5 text-zinc-300 ring-1 ring-white/10">
                {branch?.name ?? "Filial"}
              </Badge>
              <p className="text-xs text-muted-foreground">Clique em um produto para ver o drilldown.</p>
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
                          <span className="font-semibold text-foreground">{row.productName}</span>
                          <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", statusTone(row.status))}>
                            {statusLabel(row.status)}
                          </Badge>
                        </div>
                        <div className="mt-1 text-[12px] text-muted-foreground">
                          {row.sku ? `SKU ${row.sku}` : "SKU —"}
                          {last?.createdAt ? ` • Última mov.: ${formatDateTime(last.createdAt)}` : " • Última mov.: —"}
                        </div>
                      </div>
                    );
                  }
                },
                {
                  key: "physicalQty",
                  header: "Físico",
                  render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatQty(row.physicalQty)}</span>
                },
                {
                  key: "availableQty",
                  header: "Disponível",
                  render: (row: StockBalanceRow) => <span className="tabular-nums font-semibold">{formatQty(row.availableQty)}</span>
                },
                {
                  key: "reservedQty",
                  header: "Reservado",
                  render: (row: StockBalanceRow) => <span className="tabular-nums text-muted-foreground">{formatQty(row.reservedQty)}</span>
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
                  disabled={loading || Boolean(data && data.page * data.pageSize >= data.total)}
                >
                  Próxima
                </Button>
              </div>
            </div>
          </>
        )}
      </RegistryPageLayout>

      <Dialog open={Boolean(selectedProduct)} onOpenChange={(open) => (!open ? setSelectedProduct(null) : null)}>
        <DialogContent className="max-w-[780px] p-0 overflow-hidden bg-white dark:bg-neutral-950 border border-black/[0.06] dark:border-white/10 shadow-[0_18px_60px_rgba(0,0,0,0.22)] !rounded-md">
          <div className="relative">
            <div className="absolute inset-x-0 top-0 h-[2px] bg-gradient-to-r from-transparent via-primary/30 to-transparent" />
            <DialogHeader className="px-6 pt-5 pb-4 border-b bg-white dark:bg-neutral-950">
              <DialogTitle className="text-lg font-semibold tracking-tight">{selectedProduct?.productName ?? "Produto"}</DialogTitle>
              <DialogDescription>
                {branch?.name ?? "Filial"} • {selectedProduct?.sku ? `SKU ${selectedProduct.sku}` : "SKU —"}
              </DialogDescription>
            </DialogHeader>

            <div className="max-h-[72vh] overflow-auto px-6 py-5 space-y-4">
              {selectedProduct ? (
                <div className="grid gap-3 sm:grid-cols-3">
                  <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-4">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Físico</p>
                    <p className="mt-2 text-2xl font-semibold tabular-nums tracking-tight">{formatQty(selectedProduct.physicalQty)}</p>
                  </div>
                  <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-4">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Disponível</p>
                    <p className="mt-2 text-2xl font-semibold tabular-nums tracking-tight">{formatQty(selectedProduct.availableQty)}</p>
                  </div>
                  <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-4">
                    <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Reservado</p>
                    <p className="mt-2 text-2xl font-semibold tabular-nums tracking-tight">{formatQty(selectedProduct.reservedQty)}</p>
                  </div>
                </div>
              ) : null}

              <div className="!rounded-md border border-border/60 bg-white dark:bg-neutral-950 p-4">
                <p className="text-sm font-semibold">Última movimentação</p>
                {selectedProduct ? (
                  (() => {
                    const m = lastMovementByProductId[selectedProduct.productId];
                    if (!m) {
                      return <p className="mt-2 text-sm text-muted-foreground">Nenhuma movimentação encontrada.</p>;
                    }
                    return (
                      <div className="mt-4 grid gap-3 text-sm">
                        <div className="grid grid-cols-2 gap-3 !rounded-md border border-border/60 bg-muted/30 p-4">
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Data</p>
                            <p className="mt-1 font-medium">{formatDateTime(m.createdAt)}</p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Tipo</p>
                            <p className="mt-1 font-medium">{movementTypeLabel(m.movementType)}</p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Delta</p>
                            <p
                              className={cn(
                                "mt-1 font-semibold tabular-nums",
                                m.quantityDelta >= 0 ? "text-emerald-700 dark:text-emerald-300" : "text-rose-700 dark:text-rose-300"
                              )}
                            >
                              {m.quantityDelta >= 0 ? "+" : ""}
                              {formatQty(m.quantityDelta)}
                            </p>
                          </div>
                          <div>
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Origem</p>
                            <p className="mt-1 font-medium break-words">{m.origin ?? "—"}</p>
                          </div>
                        </div>

                        <div className="grid grid-cols-2 gap-3">
                          <div className="!rounded-md border border-border/60 bg-muted/30 p-4">
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Antes</p>
                            <p className="mt-1 font-semibold tabular-nums">{formatQty(m.quantityBefore)}</p>
                          </div>
                          <div className="!rounded-md border border-border/60 bg-muted/30 p-4">
                            <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Depois</p>
                            <p className="mt-1 font-semibold tabular-nums">{formatQty(m.quantityAfter)}</p>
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
