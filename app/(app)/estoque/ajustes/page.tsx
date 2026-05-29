"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { toast } from "sonner";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Textarea } from "@/components/ui/textarea";
import { cn } from "@/lib/utils";
import { isApiError } from "@/lib/apiFetch";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { can } from "@/features/registry/security/policyEngine";
import { RefreshCcw, ShieldAlert } from "lucide-react";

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
  branchId?: string | null;
  branchName?: string | null;
  physicalQty: number;
  status: string;
};

type StockBalancesResponse = {
  items: StockBalanceRow[];
  total: number;
  page: number;
  pageSize: number;
};

type StockAdjustmentRow = {
  id: string;
  createdAt: string;
  branchId: string;
  branchName?: string | null;
  productId: string;
  productName: string;
  sku?: string | null;
  quantityDelta: number;
  quantityBefore?: number | null;
  quantityAfter?: number | null;
  reason: string;
  observation: string;
  status: string;
  createdBy?: string | null;
  createdByName?: string | null;
  approvedBy?: string | null;
  approvedByName?: string | null;
  approvedAt?: string | null;
  rejectedBy?: string | null;
  rejectedByName?: string | null;
  rejectedAt?: string | null;
  rejectionReason?: string | null;
};

type StockAdjustmentsResponse = {
  items: StockAdjustmentRow[];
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
  return d.toLocaleString("pt-BR", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  });
}

function deltaTone(delta: number) {
  if (delta > 0) return "text-emerald-700 dark:text-emerald-300";
  if (delta < 0) return "text-rose-700 dark:text-rose-300";
  return "text-muted-foreground";
}

function statusBadge(status: string) {
  const s = (status ?? "").toLowerCase();
  if (s === "approved") return <Badge className="bg-emerald-600 text-white">Aprovado</Badge>;
  if (s === "rejected") return <Badge variant="destructive">Rejeitado</Badge>;
  return <Badge variant="secondary">Pendente</Badge>;
}

export default function EstoqueAjustesPage() {
  const auth = useMockAuthContext();

  const accessCreate = useMemo(() => can(auth, "stock.adjustments.create"), [auth]);
  const accessApprove = useMemo(() => can(auth, "stock.adjustments.approve"), [auth]);
  const accessReject = useMemo(() => can(auth, "stock.adjustments.reject"), [auth]);

  const [branchesLoading, setBranchesLoading] = useState(false);
  const [branches, setBranches] = useState<BranchListItem[]>([]);

  const [balancesLoading, setBalancesLoading] = useState(false);
  const [balances, setBalances] = useState<StockBalanceRow[]>([]);

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<StockAdjustmentsResponse | null>(null);

  const [status, setStatus] = useState<string>("pending");
  const [branchId, setBranchId] = useState<string>("all");
  const [q, setQ] = useState<string>("");
  const [page, setPage] = useState(1);

  const [createOpen, setCreateOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [createBranchId, setCreateBranchId] = useState<string>("");
  const [createProductId, setCreateProductId] = useState<string>("");
  const [createDelta, setCreateDelta] = useState<string>("");
  const [createReason, setCreateReason] = useState<string>("");
  const [createObservation, setCreateObservation] = useState<string>("");

  const [actioningId, setActioningId] = useState<string | null>(null);
  const [rejectOpen, setRejectOpen] = useState(false);
  const [rejectReason, setRejectReason] = useState<string>("");
  const [rejectTarget, setRejectTarget] = useState<StockAdjustmentRow | null>(null);

  const items = useMemo(() => {
    const list = data?.items ?? [];
    const term = q.trim().toLowerCase();
    if (!term) return list;
    return list.filter((x) => {
      return (
        x.productName?.toLowerCase().includes(term) ||
        x.sku?.toLowerCase().includes(term) ||
        x.branchName?.toLowerCase().includes(term) ||
        x.reason?.toLowerCase().includes(term) ||
        x.observation?.toLowerCase().includes(term)
      );
    });
  }, [data?.items, q]);

  const lastErrorMessageRef = useRef<string | null>(null);

  useEffect(() => {
    if (!error) return;
    if (lastErrorMessageRef.current === error) return;
    lastErrorMessageRef.current = error;
    toast.error("Falha ao carregar", { description: error });
  }, [error]);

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

  async function loadBalances(branchIdToLoad: string, signal?: AbortSignal) {
    if (!branchIdToLoad) {
      setBalances([]);
      return;
    }

    setBalancesLoading(true);
    try {
      const url = new URL("/api/stock/balances", window.location.origin);
      url.searchParams.set("branchId", branchIdToLoad);
      url.searchParams.set("page", "1");
      url.searchParams.set("pageSize", "200");
      const res = await fetch(url.toString(), { signal });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao carregar produtos");
      const envelope = (payload?.items ? payload : payload?.data) as StockBalancesResponse;
      const list = (envelope?.items ?? []) as StockBalanceRow[];
      setBalances(list.filter((x) => x.status === "active"));
    } catch {
      setBalances([]);
    } finally {
      setBalancesLoading(false);
    }
  }

  function buildQuery() {
    const params = new URLSearchParams();
    params.set("page", String(page));
    params.set("pageSize", "50");

    if (branchId !== "all") params.set("branchId", branchId);
    if (status !== "all") params.set("status", status);

    return params;
  }

  const loadAdjustments = useCallback(
    async (signal?: AbortSignal) => {
      setLoading(true);
      setError(null);

      try {
        const url = new URL("/api/stock/adjustments", window.location.origin);
        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", "50");
        if (branchId !== "all") url.searchParams.set("branchId", branchId);
        if (status !== "all") url.searchParams.set("status", status);

        const res = await fetch(url.toString(), { signal });
        const payload = (await res.json().catch(() => null)) as any;
        if (!res.ok) {
          const msg = payload?.message ?? payload?.error?.message ?? "Falha ao carregar ajustes";
          throw new Error(msg);
        }

        const envelope = (payload?.items ? payload : payload?.data) as StockAdjustmentsResponse;
        setData(envelope ?? { items: [], total: 0, page, pageSize: 50 });
      } catch (err) {
        const msg = isApiError(err) ? err.message : (err as any)?.message ?? "Erro";
        setData(null);
        setError(msg);
      } finally {
        setLoading(false);
      }
    },
    [page, branchId, status]
  );

  useEffect(() => {
    const ac = new AbortController();
    loadBranches(ac.signal);
    return () => ac.abort();
  }, []);

  useEffect(() => {
    if (!accessCreate.allowed) return;
    const ac = new AbortController();
    loadAdjustments(ac.signal);
    return () => ac.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [accessCreate.allowed, branchId, status, page]);

  const handleRefresh = useCallback(async () => {
    const ac = new AbortController();
    await loadAdjustments(ac.signal);
  }, [loadAdjustments]);

  function openCreate() {
    setCreateOpen(true);
    setCreateBranchId(branchId !== "all" ? branchId : "");
    setCreateProductId("");
    setCreateDelta("");
    setCreateReason("");
    setCreateObservation("");
  }

  const createProductOptions = useMemo(() => {
    const list = balances;
    return [...list].sort((a, b) => (a.productName ?? "").localeCompare(b.productName ?? ""));
  }, [balances]);

  const createProduct = useMemo(() => {
    return createProductOptions.find((p) => p.productId === createProductId) ?? null;
  }, [createProductOptions, createProductId]);

  async function submitCreate() {
    if (!createBranchId) {
      toast.error("Selecione a filial");
      return;
    }
    if (!createProductId) {
      toast.error("Selecione o produto");
      return;
    }
    const delta = Number(createDelta.replace(",", "."));
    if (!Number.isFinite(delta) || delta === 0) {
      toast.error("Informe um delta válido");
      return;
    }

    const reason = createReason.trim();
    const observation = createObservation.trim();

    if (!reason) {
      toast.error("Motivo é obrigatório");
      return;
    }
    if (delta < 0 && !observation) {
      toast.error("Observação é obrigatória em ajuste negativo");
      return;
    }

    setSaving(true);
    try {
      const res = await fetch(new URL("/api/stock/adjustments", window.location.origin).toString(), {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({
          branchId: createBranchId,
          productId: createProductId,
          quantityDelta: delta,
          reason,
          observation
        })
      });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao solicitar ajuste");

      toast.success("Ajuste solicitado");
      setCreateOpen(false);
      setPage(1);
      await handleRefresh();
    } catch (err) {
      const msg = isApiError(err) ? err.message : (err as any)?.message ?? "Erro";
      toast.error("Falha ao solicitar", { description: msg });
    } finally {
      setSaving(false);
    }
  }

  const approveAction = useCallback(async (row: StockAdjustmentRow) => {
    setActioningId(row.id);
    try {
      const res = await fetch(new URL(`/api/stock/adjustments/${row.id}/approve`, window.location.origin).toString(), {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ note: "" })
      });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao aprovar");
      toast.success("Ajuste aprovado");
      await handleRefresh();
    } catch (err) {
      const msg = isApiError(err) ? err.message : (err as any)?.message ?? "Erro";
      toast.error("Falha ao aprovar", { description: msg });
    } finally {
      setActioningId(null);
    }
  }, [handleRefresh]);

  function openReject(row: StockAdjustmentRow) {
    setRejectTarget(row);
    setRejectReason("");
    setRejectOpen(true);
  }

  async function confirmReject() {
    if (!rejectTarget) return;
    const reason = rejectReason.trim();
    if (!reason) {
      toast.error("Motivo da rejeição é obrigatório");
      return;
    }

    setActioningId(rejectTarget.id);
    try {
      const res = await fetch(new URL(`/api/stock/adjustments/${rejectTarget.id}/reject`, window.location.origin).toString(), {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ reason })
      });
      const payload = (await res.json().catch(() => null)) as any;
      if (!res.ok) throw new Error(payload?.message ?? "Falha ao rejeitar");
      toast.success("Ajuste rejeitado");
      setRejectOpen(false);
      setRejectTarget(null);
      await handleRefresh();
    } catch (err) {
      const msg = isApiError(err) ? err.message : (err as any)?.message ?? "Erro";
      toast.error("Falha ao rejeitar", { description: msg });
    } finally {
      setActioningId(null);
    }
  }

  const columns = useMemo(
    () => [
      {
        key: "createdAt",
        header: "Data",
        render: (row: StockAdjustmentRow) => (
          <div className="text-sm">
            <div className="font-medium">{formatDateTime(row.createdAt)}</div>
            <div className="text-xs text-muted-foreground">{row.branchName ?? "—"}</div>
          </div>
        )
      },
      {
        key: "product",
        header: "Produto",
        render: (row: StockAdjustmentRow) => (
          <div className="text-sm">
            <div className="font-medium">{row.productName}</div>
            <div className="text-xs text-muted-foreground">{row.sku ?? "—"}</div>
          </div>
        )
      },
      {
        key: "delta",
        header: "Delta",
        className: "text-right",
        render: (row: StockAdjustmentRow) => (
          <div className={cn("text-sm font-medium tabular-nums", deltaTone(row.quantityDelta))}>
            {row.quantityDelta > 0 ? "+" : ""}
            {formatQty(row.quantityDelta)}
          </div>
        )
      },
      {
        key: "status",
        header: "Status",
        render: (row: StockAdjustmentRow) => (
          <div className="flex flex-col gap-1">
            {statusBadge(row.status)}
            {row.status === "approved" && row.quantityBefore != null && row.quantityAfter != null ? (
              <div className="text-xs text-muted-foreground">
                {formatQty(row.quantityBefore)} → {formatQty(row.quantityAfter)}
              </div>
            ) : null}
            {row.status === "rejected" && row.rejectionReason ? (
              <div className="text-xs text-muted-foreground">{row.rejectionReason}</div>
            ) : null}
          </div>
        )
      },
      {
        key: "reason",
        header: "Motivo",
        render: (row: StockAdjustmentRow) => (
          <div className="text-sm">
            <div className="font-medium">{row.reason || "—"}</div>
            <div className="text-xs text-muted-foreground line-clamp-2">{row.observation || ""}</div>
          </div>
        )
      }
    ],
    []
  );

  const rowActions = useMemo(() => {
    return (row: StockAdjustmentRow) => {
      if (row.status !== "pending") return undefined;

      const actions: Array<{
        id: string;
        label: string;
        variant?: "default" | "outline" | "ghost" | "destructive";
        onClick: (r: StockAdjustmentRow) => void;
        disabled?: (r: StockAdjustmentRow) => boolean;
      }> = [];

      if (accessApprove.allowed) {
        actions.push({
          id: "approve",
          label: "Aprovar",
          onClick: (r) => approveAction(r),
          disabled: (r) => actioningId === r.id
        });
      }

      if (accessReject.allowed) {
        actions.push({
          id: "reject",
          label: "Rejeitar",
          variant: "outline",
          onClick: (r) => openReject(r),
          disabled: (r) => actioningId === r.id
        });
      }

      return actions.length ? actions : undefined;
    };
  }, [accessApprove.allowed, accessReject.allowed, actioningId, approveAction]);

  const accessAllowed = accessCreate.allowed;

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Ajustes de estoque"
          subtitle="Solicite ajustes com motivo e aprove/rejeite com rastreabilidade em movimentações."
          actions={
            <div className="flex items-center gap-2">
              <Button variant="outline" onClick={handleRefresh} className="gap-2" disabled={!accessAllowed || loading}>
                <RefreshCcw className={cn("h-4 w-4", loading ? "animate-spin" : "")} />
                Atualizar
              </Button>
              <Button onClick={openCreate} disabled={!accessAllowed}>
                Solicitar ajuste
              </Button>
            </div>
          }
        />
      }
    >
      {!accessAllowed ? (
        <div className="rounded-lg border border-border bg-card p-6">
          <div className="flex items-start gap-3">
            <ShieldAlert className="h-5 w-5 text-muted-foreground mt-0.5" />
            <div>
              <div className="font-medium">Acesso negado</div>
              <div className="text-sm text-muted-foreground">{accessCreate.reason ?? "Sem permissão para visualizar ajustes."}</div>
            </div>
          </div>
        </div>
      ) : (
        <div className="space-y-4">
          <div className="grid grid-cols-1 gap-3 md:grid-cols-4">
            <div className="md:col-span-1">
              <Select
                value={branchId}
                onValueChange={(v) => {
                  setBranchId(v);
                  setPage(1);
                }}
              >
                <SelectTrigger>
                  <SelectValue placeholder={branchesLoading ? "Carregando..." : "Filial"} />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas</SelectItem>
                  {branches.map((b) => (
                    <SelectItem key={b.id} value={b.id}>
                      {b.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="md:col-span-1">
              <Select
                value={status}
                onValueChange={(v) => {
                  setStatus(v);
                  setPage(1);
                }}
              >
                <SelectTrigger>
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos</SelectItem>
                  <SelectItem value="pending">Pendentes</SelectItem>
                  <SelectItem value="approved">Aprovados</SelectItem>
                  <SelectItem value="rejected">Rejeitados</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div className="md:col-span-2">
              <Input placeholder="Buscar por produto, SKU, motivo..." value={q} onChange={(e) => setQ(e.target.value)} />
            </div>
          </div>

          <RegistryListTable
            columns={columns as any}
            data={items as any}
            rowKey={(row: StockAdjustmentRow) => row.id}
            isLoading={loading && !data}
            emptyMessage="Nenhum ajuste encontrado. Use 'Solicitar ajuste' para registrar uma divergência e aguarde aprovação."
            rowActions={rowActions as any}
            rowActionsAsMenu={false}
          />

          <div className="flex items-center justify-between text-sm text-muted-foreground">
            <div>
              Total: <span className="font-medium text-foreground">{data?.total ?? 0}</span>
            </div>
            <div className="flex items-center gap-2">
              <Button variant="outline" size="sm" onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={page <= 1}>
                Anterior
              </Button>
              <div className="px-2">Página {page}</div>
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
        </div>
      )}

      <Dialog
        open={createOpen}
        onOpenChange={(open) => {
          if (saving) return;
          setCreateOpen(open);
        }}
      >
        <DialogContent className="max-w-xl">
          <DialogHeader>
            <DialogTitle>Solicitar ajuste</DialogTitle>
            <DialogDescription>
              O ajuste só altera o estoque após aprovação. Ajustes negativos exigem observação obrigatória.
            </DialogDescription>
          </DialogHeader>

          <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
            <div className="md:col-span-2">
              <Select
                value={createBranchId}
                onValueChange={(v) => {
                  setCreateBranchId(v);
                  setCreateProductId("");
                  const ac = new AbortController();
                  loadBalances(v, ac.signal);
                }}
              >
                <SelectTrigger>
                  <SelectValue placeholder={branchesLoading ? "Carregando..." : "Selecione a filial"} />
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

            <div className="md:col-span-2">
              <Select value={createProductId} onValueChange={setCreateProductId} disabled={!createBranchId || balancesLoading}>
                <SelectTrigger>
                  <SelectValue
                    placeholder={
                      !createBranchId
                        ? "Selecione a filial primeiro"
                        : balancesLoading
                          ? "Carregando produtos..."
                          : "Selecione o produto"
                    }
                  />
                </SelectTrigger>
                <SelectContent>
                  {createProductOptions.map((p) => (
                    <SelectItem key={p.productId} value={p.productId}>
                      {p.productName} {p.sku ? `(${p.sku})` : ""}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {createProduct ? (
                <div className="mt-1 text-xs text-muted-foreground">
                  Estoque atual: <span className="font-medium text-foreground">{formatQty(createProduct.physicalQty)}</span>
                </div>
              ) : null}
            </div>

            <div className="md:col-span-2">
              <Input
                placeholder="Delta (ex: 1, -2)"
                value={createDelta}
                onChange={(e) => setCreateDelta(e.target.value)}
              />
            </div>

            <div className="md:col-span-2">
              <Input placeholder="Motivo (obrigatório)" value={createReason} onChange={(e) => setCreateReason(e.target.value)} />
            </div>

            <div className="md:col-span-2">
              <Textarea
                placeholder="Observação (obrigatória em ajuste negativo)"
                value={createObservation}
                onChange={(e) => setCreateObservation(e.target.value)}
              />
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setCreateOpen(false)} disabled={saving}>
              Cancelar
            </Button>
            <Button onClick={submitCreate} disabled={saving}>
              {saving ? "Salvando..." : "Solicitar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog
        open={rejectOpen}
        onOpenChange={(open) => {
          if (actioningId) return;
          setRejectOpen(open);
        }}
      >
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle>Rejeitar ajuste</DialogTitle>
            <DialogDescription>Informe o motivo da rejeição. O estoque não será alterado.</DialogDescription>
          </DialogHeader>

          <Textarea placeholder="Motivo da rejeição (obrigatório)" value={rejectReason} onChange={(e) => setRejectReason(e.target.value)} />

          <DialogFooter>
            <Button variant="outline" onClick={() => setRejectOpen(false)} disabled={Boolean(actioningId)}>
              Cancelar
            </Button>
            <Button variant="destructive" onClick={confirmReject} disabled={Boolean(actioningId)}>
              {actioningId ? "Rejeitando..." : "Rejeitar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}
