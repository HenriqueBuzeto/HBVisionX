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

type StockMovementRow = {
  id: string;
  createdAt: string;
  branchId: string;
  branchName?: string | null;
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
  reason?: string | null;
  notes?: string | null;
  status: string;
};

type StockMovementsResponse = {
  items: StockMovementRow[];
  total: number;
  page: number;
  pageSize: number;
};

function formatQty(value?: number | null) {
  if (value === undefined || value === null) return "0";
  return value.toLocaleString("pt-BR", { maximumFractionDigits: 2 });
}

function formatDateTime(iso?: string | null) {
  if (!iso) return "—";
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return iso;
  return d.toLocaleString("pt-BR", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
}

function movementTypeLabel(mt: string) {
  if (!mt) return "—";
  const norm = mt.replace(/_/g, " ").toLowerCase();
  return norm.charAt(0).toUpperCase() + norm.slice(1);
}

function deltaTone(delta: number) {
  if (delta > 0) return "text-emerald-700 dark:text-emerald-300";
  if (delta < 0) return "text-rose-700 dark:text-rose-300";
  return "text-muted-foreground";
}

export default function EstoqueMovimentacoesPage() {
  const [branchesLoading, setBranchesLoading] = useState(false);
  const [branches, setBranches] = useState<BranchListItem[]>([]);

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockMovementsResponse | null>(null);

  const [q, setQ] = useState("");
  const [branchId, setBranchId] = useState<string>("all");
  const [movementType, setMovementType] = useState<string>("all");
  const [userId, setUserId] = useState<string>("all");
  const [from, setFrom] = useState<string>("");
  const [to, setTo] = useState<string>("");
  const [page, setPage] = useState(1);

  const [selected, setSelected] = useState<StockMovementRow | null>(null);

  async function loadBranches(signal?: AbortSignal) {
    setBranchesLoading(true);
    try {
      const res = await fetch(new URL("/api/branches", window.location.origin).toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar filiais");
      const list = (Array.isArray(payload) ? payload : []) as BranchListItem[];
      setBranches(list.filter((b) => b.status === "active"));
    } catch {
      setBranches([]);
    } finally {
      setBranchesLoading(false);
    }
  }

  function buildQuery() {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "50");

    if (branchId !== "all") params.set("branchId", branchId);
    if (movementType !== "all") params.set("movementType", movementType);
    if (userId !== "all") params.set("userId", userId);

    if (from.trim()) {
      const fromIso = new Date(`${from}T00:00:00`).toISOString();
      params.set("from", fromIso);
    }

    if (to.trim()) {
      const toIso = new Date(`${to}T23:59:59`).toISOString();
      params.set("to", toIso);
    }

    return params;
  }

  async function load(signal?: AbortSignal) {
    setLoading(true);
    setError(null);

    try {
      const url = new URL("/api/stock/movements", window.location.origin);
      url.search = buildQuery().toString();

      const res = await fetch(url.toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;

      if (!res.ok) {
        const message = typeof payload?.message === "string" ? payload.message : "Falha ao carregar movimentações";
        throw new Error(message);
      }

      setData(payload as StockMovementsResponse);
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
    loadBranches(controller.signal);
    return () => controller.abort();
  }, []);

  useEffect(() => {
    setPage(1);
  }, [q, branchId, movementType, userId, from, to]);

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [branchId, movementType, userId, from, to]);

  useEffect(() => {
    const controller = new AbortController();
    load(controller.signal);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page]);

  const items = useMemo(() => data?.items ?? [], [data?.items]);

  const movementTypes = useMemo(() => {
    const set = new Set<string>();
    for (const it of items) {
      if (it.movementType) set.add(it.movementType);
    }
    return Array.from(set).sort((a, b) => a.localeCompare(b));
  }, [items]);

  const users = useMemo(() => {
    const map = new Map<string, string>();
    for (const it of items) {
      if (it.userId && it.userName) map.set(it.userId, it.userName);
    }
    return Array.from(map.entries())
      .map(([id, name]) => ({ id, name }))
      .sort((a, b) => a.name.localeCompare(b.name, "pt-BR"));
  }, [items]);

  const filtered = useMemo(() => {
    const qn = q.trim().toLowerCase();
    if (!qn) return items;

    return items.filter((it) => {
      const hay = `${it.productName} ${it.sku ?? ""}`.toLowerCase();
      return hay.includes(qn);
    });
  }, [items, q]);

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Movimentações"
            subtitle="Extrato do estoque com filtros por período, produto, filial, tipo e usuário."
          />
        }
        actionsBar={
          <div className="flex flex-col gap-3">
            <div className="flex flex-col gap-3 lg:flex-row lg:items-center">
              <div className="relative flex-1">
                <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  value={q}
                  onChange={(e) => setQ(e.target.value)}
                  placeholder="Buscar por produto ou SKU..."
                  className="pl-9"
                />
              </div>

              <div className="grid grid-cols-2 gap-3 sm:grid-cols-4 lg:flex lg:items-center">
                <Select value={branchId} onValueChange={setBranchId} disabled={branchesLoading}>
                  <SelectTrigger className="w-full lg:w-[220px]">
                    <SelectValue placeholder="Filial" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todas filiais</SelectItem>
                    {branches.map((b) => (
                      <SelectItem key={b.id} value={b.id}>
                        {b.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>

                <Select value={movementType} onValueChange={setMovementType}>
                  <SelectTrigger className="w-full lg:w-[210px]">
                    <SelectValue placeholder="Tipo" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todos tipos</SelectItem>
                    {movementTypes.map((t) => (
                      <SelectItem key={t} value={t}>
                        {movementTypeLabel(t)}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>

                <Select value={userId} onValueChange={setUserId}>
                  <SelectTrigger className="w-full lg:w-[210px]">
                    <SelectValue placeholder="Usuário" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todos usuários</SelectItem>
                    {users.map((u) => (
                      <SelectItem key={u.id} value={u.id}>
                        {u.name}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>

                <Button variant="outline" onClick={() => load()} disabled={loading} className="lg:ml-auto">
                  <RefreshCcw className={cn("mr-2 h-4 w-4", loading && "animate-spin")} />
                  Atualizar
                </Button>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3 sm:flex sm:items-center">
              <div className="flex items-center gap-2">
                <span className="text-xs text-muted-foreground">De</span>
                <Input type="date" value={from} onChange={(e) => setFrom(e.target.value)} className="w-full sm:w-[160px]" />
              </div>
              <div className="flex items-center gap-2">
                <span className="text-xs text-muted-foreground">Até</span>
                <Input type="date" value={to} onChange={(e) => setTo(e.target.value)} className="w-full sm:w-[160px]" />
              </div>
              <p className="col-span-2 text-xs text-muted-foreground sm:ml-auto">
                Clique em uma linha para ver detalhes.
              </p>
            </div>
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
                key: "createdAt",
                header: "Data",
                render: (row: StockMovementRow) => (
                  <div className="min-w-[150px]">
                    <span className="font-semibold tabular-nums">{formatDateTime(row.createdAt)}</span>
                  </div>
                )
              },
              {
                key: "product",
                header: "Produto",
                render: (row: StockMovementRow) => (
                  <div className="min-w-0">
                    <div className="font-semibold text-foreground">{row.productName}</div>
                    <div className="mt-1 text-[12px] text-muted-foreground">
                      {row.sku ? `SKU ${row.sku}` : "SKU —"}
                    </div>
                  </div>
                )
              },
              {
                key: "branchName",
                header: "Filial",
                render: (row: StockMovementRow) => <span className="text-muted-foreground">{row.branchName ?? "—"}</span>
              },
              {
                key: "movementType",
                header: "Tipo",
                render: (row: StockMovementRow) => (
                  <Badge variant="secondary" className="rounded-full bg-white/5 text-zinc-300 ring-1 ring-white/10">
                    {movementTypeLabel(row.movementType)}
                  </Badge>
                )
              },
              {
                key: "delta",
                header: "Delta",
                render: (row: StockMovementRow) => (
                  <span className={cn("tabular-nums font-semibold", deltaTone(row.quantityDelta))}>
                    {row.quantityDelta >= 0 ? "+" : ""}{formatQty(row.quantityDelta)}
                  </span>
                )
              },
              {
                key: "before",
                header: "Antes",
                render: (row: StockMovementRow) => <span className="tabular-nums text-muted-foreground">{formatQty(row.quantityBefore)}</span>
              },
              {
                key: "after",
                header: "Depois",
                render: (row: StockMovementRow) => <span className="tabular-nums font-semibold">{formatQty(row.quantityAfter)}</span>
              },
              {
                key: "origin",
                header: "Origem",
                render: (row: StockMovementRow) => <span className="text-muted-foreground">{row.origin ?? "—"}</span>
              },
              {
                key: "user",
                header: "Responsável",
                render: (row: StockMovementRow) => <span className="text-muted-foreground">{row.userName ?? "—"}</span>
              }
            ]}
            data={filtered}
            rowKey={(row) => row.id}
            isLoading={loading && !data}
            onRowClick={(row) => setSelected(row)}
            emptyMessage="Nenhuma movimentação encontrada para os filtros selecionados."
          />
        )}

        <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <p className="text-xs text-muted-foreground">
            Exibindo {filtered.length} de {items.length} linhas na página {data?.page ?? 1}.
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

      <Dialog open={Boolean(selected)} onOpenChange={(open) => (!open ? setSelected(null) : null)}>
        <DialogContent className="max-w-[720px]">
          <DialogHeader>
            <DialogTitle>Detalhe da movimentação</DialogTitle>
            <DialogDescription>
              {selected ? `${formatDateTime(selected.createdAt)} • ${selected.productName}` : ""}
            </DialogDescription>
          </DialogHeader>

          {selected ? (
            <div className="grid gap-4">
              <div className="grid gap-3 sm:grid-cols-3">
                <div className="rounded-xl border border-border/60 bg-card/40 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Delta</p>
                  <p className={cn("mt-2 text-xl font-semibold tabular-nums", deltaTone(selected.quantityDelta))}>
                    {selected.quantityDelta >= 0 ? "+" : ""}{formatQty(selected.quantityDelta)}
                  </p>
                </div>
                <div className="rounded-xl border border-border/60 bg-card/40 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Antes</p>
                  <p className="mt-2 text-xl font-semibold tabular-nums">{formatQty(selected.quantityBefore)}</p>
                </div>
                <div className="rounded-xl border border-border/60 bg-card/40 p-4">
                  <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground">Depois</p>
                  <p className="mt-2 text-xl font-semibold tabular-nums">{formatQty(selected.quantityAfter)}</p>
                </div>
              </div>

              <div className="rounded-xl border border-border/60 bg-card/40 p-4 text-sm">
                <div className="grid gap-2">
                  <div className="flex items-center justify-between gap-4">
                    <span className="text-muted-foreground">Filial</span>
                    <span className="font-medium">{selected.branchName ?? "—"}</span>
                  </div>
                  <div className="flex items-center justify-between gap-4">
                    <span className="text-muted-foreground">Tipo</span>
                    <span className="font-medium">{movementTypeLabel(selected.movementType)}</span>
                  </div>
                  <div className="flex items-center justify-between gap-4">
                    <span className="text-muted-foreground">Origem</span>
                    <span className="font-medium">{selected.origin ?? "—"}</span>
                  </div>
                  <div className="flex items-center justify-between gap-4">
                    <span className="text-muted-foreground">Responsável</span>
                    <span className="font-medium">{selected.userName ?? "—"}</span>
                  </div>
                </div>

                {(selected.reason || selected.notes) ? (
                  <div className="mt-4 rounded-lg border border-border/60 bg-background/60 p-3">
                    {selected.reason ? (
                      <div className="text-sm">
                        <span className="text-muted-foreground">Motivo: </span>
                        <span className="font-medium">{selected.reason}</span>
                      </div>
                    ) : null}
                    {selected.notes ? (
                      <div className={cn("text-sm", selected.reason && "mt-2")}>
                        <span className="text-muted-foreground">Notas: </span>
                        <span className="font-medium">{selected.notes}</span>
                      </div>
                    ) : null}
                  </div>
                ) : null}
              </div>
            </div>
          ) : null}
        </DialogContent>
      </Dialog>
    </>
  );
}
