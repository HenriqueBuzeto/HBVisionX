"use client";

import { useEffect, useMemo, useState, Suspense } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import { usePermissions } from "@/hooks/usePermissions";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { cn } from "@/utils/cn";
import { CustomerStatusBadge } from "@/features/customers/components/CustomerStatusBadge";

type CustomerBlockDto = {
  id: string;
  customerId: string;
  blockType: string;
  reason?: string | null;
  severity: string;
  startsAt?: string | null;
  endsAt?: string | null;
  active: boolean;
  createdAt: string;
  updatedAt: string;
};

type CustomerBlockListResponse = {
  items: CustomerBlockDto[];
  total: number;
  page: number;
  pageSize: number;
};

type CustomerLookup = {
  id: string;
  name: string;
  document: string;
  status: "active" | "inactive" | "blocked";
};

type DrawerMode = "create" | "edit";

type BlockFormState = {
  customerId: string;
  blockType: string;
  severity: string;
  reason: string;
  startsAt: string;
  endsAt: string;
  active: boolean;
};

function severityLabel(value: string) {
  switch ((value ?? "").toLowerCase()) {
    case "block_all":
      return "Bloqueio total";
    case "block_sale":
      return "Bloqueia venda";
    case "block_credit":
      return "Bloqueia crédito";
    case "warning":
      return "Aviso";
    default:
      return value || "—";
  }
}

function severityBadgeClass(value: string) {
  switch ((value ?? "").toLowerCase()) {
    case "block_all":
      return "bg-red-500/10 text-red-700 ring-red-500/20";
    case "block_sale":
      return "bg-red-500/10 text-red-700 ring-red-500/20";
    case "block_credit":
      return "bg-amber-500/10 text-amber-800 ring-amber-500/25";
    case "warning":
      return "bg-blue-500/10 text-blue-700 ring-blue-500/20";
    default:
      return "bg-zinc-500/10 text-zinc-700 ring-zinc-500/20";
  }
}

function fmtDate(value?: string | null) {
  if (!value) return "—";
  const d = new Date(value);
  return Number.isFinite(d.getTime()) ? d.toLocaleDateString("pt-BR") : "—";
}

function onlyDigits(v: string) {
  return (v ?? "").replace(/\D/g, "");
}

function formatCpf(raw: string) {
  const d = onlyDigits(raw).slice(0, 11);
  if (d.length !== 11) return raw;
  return d
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d{1,2})$/, "$1-$2");
}

function formatCnpj(raw: string) {
  const d = onlyDigits(raw).slice(0, 14);
  if (d.length !== 14) return raw;
  return d
    .replace(/^(\d{2})(\d)/, "$1.$2")
    .replace(/^(\d{2})\.(\d{3})(\d)/, "$1.$2.$3")
    .replace(/\.(\d{3})(\d)/, ".$1/$2")
    .replace(/(\d{4})(\d)/, "$1-$2");
}

function formatCpfOrCnpj(raw: string) {
  const d = onlyDigits(raw);
  if (d.length === 14) return formatCnpj(d);
  if (d.length === 11) return formatCpf(d);
  return raw;
}

function isUuid(value: string) {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(value);
}

function emptyForm(): BlockFormState {
  return {
    customerId: "",
    blockType: "manual",
    severity: "warning",
    reason: "",
    startsAt: "",
    endsAt: "",
    active: true
  };
}

function toIsoOrNull(input: string) {
  const v = (input ?? "").trim();
  if (!v) return null;
  const d = new Date(v);
  return Number.isFinite(d.getTime()) ? d.toISOString() : null;
}

function CustomerBlocksPageContent() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { can } = usePermissions();
  const canDelete = can("customers.block") || can("customers.delete");
  const canCreate = can("customers.block") || can("customers.create");

  const [q, setQ] = useState("");
  const [activeFilter, setActiveFilter] = useState<"all" | "active" | "inactive">("all");
  const [severityFilter, setSeverityFilter] = useState<string>("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [customersError, setCustomersError] = useState(false);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [data, setData] = useState<CustomerBlockListResponse | null>(null);

  const [customerLookupLoading, setCustomerLookupLoading] = useState(false);
  const [customerLookup, setCustomerLookup] = useState<CustomerLookup | null>(null);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<CustomerBlockDto | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [form, setForm] = useState<BlockFormState>(() => emptyForm());

  const activeParam = useMemo(() => {
    if (activeFilter === "active") return true;
    if (activeFilter === "inactive") return false;
    return undefined;
  }, [activeFilter]);

  useEffect(() => {
    const customerId = searchParams?.get("customerId") ?? "";
    if (!customerId.trim()) return;
    setQ(customerId.trim());
    setPage(1);
  }, [searchParams]);

  useEffect(() => {
    let alive = true;

    async function load() {
      setLoading(true);
      setError(null);

      try {
        const url = new URL("/api/cadastros/clientes/bloqueios", window.location.origin);
        if (q.trim()) url.searchParams.set("customerId", q.trim());
        if (activeParam !== undefined) url.searchParams.set("active", String(activeParam));
        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", String(pageSize));

        const res = await fetch(url.toString(), { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar bloqueios");

        const items = Array.isArray(payload?.items)
          ? payload.items
          : Array.isArray(payload?.data?.items)
            ? payload.data.items
            : [];

        const total = typeof payload?.total === "number" ? payload.total : items.length;
        const resPage = typeof payload?.page === "number" ? payload.page : page;
        const resPageSize = typeof payload?.pageSize === "number" ? payload.pageSize : pageSize;

        if (!alive) return;
        setData({ items, total, page: resPage, pageSize: resPageSize });
      } catch (e: any) {
        if (!alive) return;
        setError(e?.message ?? "Falha ao carregar bloqueios");
        setData({ items: [], total: 0, page: 1, pageSize });
      } finally {
        if (!alive) return;
        setLoading(false);
      }
    }

    void load();
    return () => {
      alive = false;
    };
  }, [activeParam, page, pageSize, q]);

  useEffect(() => {
    let alive = true;

    async function loadCustomer() {
      const customerId = q.trim();
      if (!customerId || !isUuid(customerId)) {
        setCustomerLookup(null);
        return;
      }

      setCustomerLookupLoading(true);
      try {
        const res = await fetch(`/api/cadastros/clientes/${encodeURIComponent(customerId)}`, { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao buscar cliente");

        const record = payload as any;
        const lookup: CustomerLookup = {
          id: record?.id ?? customerId,
          name: record?.data?.name ?? "—",
          document: record?.data?.document ?? "",
          status: (record?.status ?? "active") as any
        };

        if (!alive) return;
        setCustomerLookup(lookup);
      } catch {
        if (!alive) return;
        setCustomerLookup(null);
      } finally {
        if (!alive) return;
        setCustomerLookupLoading(false);
      }
    }

    void loadCustomer();
    return () => {
      alive = false;
    };
  }, [q]);

  const rows = useMemo(() => {
    const items = data?.items ?? [];
    return items;
  }, [data?.items]);

  const columns = useMemo(
    () => [
      {
        key: "severity",
        header: "Severidade",
        render: (row: CustomerBlockDto) => (
          <span
            className={cn(
              "inline-flex items-center rounded-full px-2.5 py-1 text-[11px] font-semibold ring-1",
              severityBadgeClass(row.severity)
            )}
          >
            {severityLabel(row.severity)}
          </span>
        )
      },
      {
        key: "customerId",
        header: "Cliente",
        render: (row: CustomerBlockDto) => {
          const id = String(row.customerId ?? "");
          if (customerLookup && customerLookup.id === id) {
            return (
              <div className="min-w-0">
                <div className="flex items-center gap-2 min-w-0">
                  <span className="truncate font-semibold text-foreground">{customerLookup.name}</span>
                  <CustomerStatusBadge status={customerLookup.status} className="shrink-0" />
                </div>
                <div className="mt-0.5 text-xs text-muted-foreground">
                  {customerLookup.document?.trim() ? formatCpfOrCnpj(customerLookup.document) : "—"}
                </div>
              </div>
            );
          }

          return <span className="font-mono text-xs">{id.slice(0, 8)}</span>;
        }
      },
      {
        key: "reason",
        header: "Motivo",
        render: (row: CustomerBlockDto) => (row.reason?.trim() ? row.reason : "—")
      },
      {
        key: "active",
        header: "Ativo",
        render: (row: CustomerBlockDto) => (row.active ? "Sim" : "Não")
      },
      {
        key: "period",
        header: "Período",
        render: (row: CustomerBlockDto) => {
          const from = fmtDate(row.startsAt);
          const to = fmtDate(row.endsAt);
          if (from === "—" && to === "—") return "—";
          return `${from} → ${to}`;
        }
      }
    ],
    [customerLookup]
  );

  const openCreate = () => {
    setDrawerMode("create");
    setEditing(null);
    setForm(emptyForm());
    setDrawerOpen(true);
  };

  const openEdit = (row: CustomerBlockDto) => {
    setDrawerMode("edit");
    setEditing(row);
    setForm({
      customerId: row.customerId ?? "",
      blockType: row.blockType ?? "manual",
      severity: row.severity ?? "warning",
      reason: row.reason ?? "",
      startsAt: row.startsAt ? row.startsAt.slice(0, 16) : "",
      endsAt: row.endsAt ? row.endsAt.slice(0, 16) : "",
      active: Boolean(row.active)
    });
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;

    const customerId = form.customerId.trim();
    if (!customerId) {
      toast.error("CustomerId é obrigatório");
      return;
    }

    setSaving(true);
    try {
      const body = {
        customerId,
        blockType: form.blockType,
        reason: form.reason.trim() || null,
        severity: form.severity,
        startsAt: toIsoOrNull(form.startsAt),
        endsAt: toIsoOrNull(form.endsAt),
        active: form.active
      };

      const isEdit = drawerMode === "edit" && editing?.id;
      const url = isEdit
        ? `/api/cadastros/clientes/bloqueios/${editing!.id}`
        : `/api/cadastros/clientes/bloqueios`;

      const method = isEdit ? "PUT" : "POST";
      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar bloqueio");

      toast.success(isEdit ? "Bloqueio atualizado" : "Bloqueio criado");
      setDrawerOpen(false);
      setPage(1);
      setQ(customerId);
    } catch (e: any) {
      toast.error("Falha ao salvar", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  };

  const remove = async () => {
    if (!editing?.id || deleting) return;
    setDeleting(true);
    try {
      const res = await fetch(`/api/cadastros/clientes/bloqueios/${editing.id}`, { method: "DELETE" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir bloqueio");

      toast.success("Bloqueio removido");
      setDrawerOpen(false);
      setPage(1);
    } catch (e: any) {
      toast.error("Falha ao excluir", { description: e?.message ?? "Erro" });
    } finally {
      setDeleting(false);
    }
  };

  if (drawerOpen) {
    return (
      <>
        <RegistryPageLayout
          header={
            <RegistryHeader
              title={drawerMode === "edit" ? "Editar bloqueio" : "Novo bloqueio"}
              subtitle="Bloqueios têm prioridade sobre crédito e convênios. O PDV obedece `canSell` e `alerts` do commercial-context."
              actions={
                <RegistryActionsBar
                  onBack={() => setDrawerOpen(false)}
                  onSave={save}
                  isSaving={saving}
                />
              }
              breadcrumbs={[
                { label: "Dashboard", href: "/dashboard" },
                { label: "Cadastros", href: "/cadastros" },
                { label: "Clientes", href: "/cadastros/clientes" },
                { label: "Bloqueios", href: "/cadastros/clientes" },
                { label: drawerMode === "edit" ? "Editar" : "Novo" }
              ]}
            />
          }
          footer={
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="flex gap-3">
                <Button variant="outline" onClick={() => setDrawerOpen(false)}>
                  Cancelar
                </Button>
                {drawerMode === "edit" && canDelete && (
                  <Button variant="destructive" onClick={() => setShowDeleteConfirm(true)} disabled={deleting}>
                    Excluir
                  </Button>
                )}
              </div>
              <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
            </div>
          }
        >
          <div className="max-w-4xl mx-auto space-y-4">
            <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm space-y-4">
              <h3 className="text-sm font-semibold text-slate-850 border-b pb-2 mb-2">Informações do Bloqueio</h3>
              
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">CustomerId</label>
                <Input
                  value={form.customerId}
                  placeholder="GUID do cliente"
                  onChange={(e) => setForm((p) => ({ ...p, customerId: e.target.value }))}
                  disabled={drawerMode === "edit"}
                />
                {drawerMode === "edit" ? (
                  <p className="text-xs text-muted-foreground">Para alterar o cliente, crie um novo bloqueio.</p>
                ) : null}
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Severidade</label>
                  <select
                    value={form.severity}
                    onChange={(e) => setForm((p) => ({ ...p, severity: e.target.value }))}
                    className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  >
                    <option value="warning">Aviso</option>
                    <option value="block_credit">Bloqueia crédito</option>
                    <option value="block_sale">Bloqueia venda</option>
                    <option value="block_all">Bloqueio total</option>
                  </select>
                </div>

                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Tipo</label>
                  <select
                    value={form.blockType}
                    onChange={(e) => setForm((p) => ({ ...p, blockType: e.target.value }))}
                    className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  >
                    <option value="manual">Manual</option>
                    <option value="financial">Financeiro</option>
                    <option value="fraud_risk">Risco de fraude</option>
                    <option value="legal">Legal</option>
                    <option value="agreement_issue">Problema de convênio</option>
                    <option value="lgpd">LGPD</option>
                    <option value="other">Outro</option>
                  </select>
                </div>
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Motivo</label>
                <Input
                  value={form.reason}
                  placeholder="Ex.: Inadimplência"
                  onChange={(e) => setForm((p) => ({ ...p, reason: e.target.value }))}
                />
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Início</label>
                  <Input
                    type="datetime-local"
                    value={form.startsAt}
                    onChange={(e) => setForm((p) => ({ ...p, startsAt: e.target.value }))}
                  />
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Fim</label>
                  <Input
                    type="datetime-local"
                    value={form.endsAt}
                    onChange={(e) => setForm((p) => ({ ...p, endsAt: e.target.value }))}
                  />
                </div>
              </div>

              <button
                type="button"
                onClick={() => setForm((p) => ({ ...p, active: !p.active }))}
                className={cn(
                  "flex items-center justify-between gap-3 rounded-xl border px-3 py-2 text-sm font-semibold",
                  form.active
                    ? "border-emerald-500/30 bg-emerald-500/10 text-emerald-700"
                    : "border-black/[0.10] bg-white text-zinc-900 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                )}
              >
                <span>Status</span>
                <span>{form.active ? "Ativo" : "Inativo"}</span>
              </button>
            </div>
          </div>
        </RegistryPageLayout>

        {/* Modal de Confirmação de Exclusão */}
        <Dialog
          open={showDeleteConfirm}
          onOpenChange={(open) => {
            if (!open && !deleting) setShowDeleteConfirm(false);
          }}
        >
          <DialogContent className="max-w-md">
            <DialogHeader>
              <DialogTitle className="text-destructive font-semibold">Excluir Bloqueio</DialogTitle>
              <DialogDescription className="text-sm text-muted-foreground pt-2">
                Tem certeza de que deseja excluir a regra de bloqueio{" "}
                <strong className="text-foreground">{editing?.reason ?? editing?.blockType}</strong>?
              </DialogDescription>
            </DialogHeader>
            <DialogFooter className="mt-4 flex items-center justify-end gap-2">
              <Button
                variant="outline"
                disabled={deleting}
                onClick={() => setShowDeleteConfirm(false)}
              >
                Cancelar
              </Button>
              <Button
                variant="destructive"
                disabled={deleting}
                onClick={async () => {
                  await remove();
                  setShowDeleteConfirm(false);
                }}
              >
                {deleting ? "Excluindo..." : "Sim, excluir"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      </>
    );
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Bloqueios de clientes"
          subtitle="Regras críticas de restrição comercial com prioridade máxima no PDV."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Bloqueios" }
          ]}
        />
      }
    >
      <div className="space-y-4">
        {customersError ? (
          <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4">
            <div className="flex items-center gap-2 text-destructive font-semibold">
              <span>Erro de carregamento</span>
            </div>
            <div className="mt-1 text-sm text-destructive opacity-90">
              Falha ao resolver nomes de clientes do microserviço principal. O sistema exibirá UUIDs em vez de nomes.
            </div>
          </div>
        ) : null}

        {q.trim() && isUuid(q.trim()) ? (
          <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="min-w-0">
                <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Cliente</div>
                <div className="mt-1 flex flex-wrap items-center gap-2">
                  <div className="truncate text-sm font-semibold text-foreground">
                    {customerLookupLoading ? "Carregando..." : customerLookup?.name ?? "—"}
                  </div>
                  {customerLookup ? <CustomerStatusBadge status={customerLookup.status} /> : null}
                </div>
                <div className="mt-1 text-xs text-muted-foreground">
                  {customerLookup?.document?.trim() ? formatCpfOrCnpj(customerLookup.document) : "—"}
                </div>
              </div>

              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  onClick={() => router.push(`/cadastros/clientes/${encodeURIComponent(q.trim())}`)}
                >
                  Abrir cliente
                </Button>
              </div>
            </div>
          </div>
        ) : null}

        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input
                value={q}
                placeholder="Filtrar por CustomerId (GUID)"
                onChange={(e) => {
                  setQ(e.target.value);
                  setPage(1);
                }}
              />
            </div>
            <div className="w-[220px]">
              <select
                value={activeFilter}
                onChange={(e) => {
                  setActiveFilter(e.target.value as any);
                  setPage(1);
                }}
                className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 whitespace-nowrap shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none select-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.15),0_1px_2px_rgba(15,23,42,0.04)] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
              >
                <option value="all">Todos</option>
                <option value="active">Ativos</option>
                <option value="inactive">Inativos</option>
              </select>
            </div>
            <Button
              variant="outline"
              onClick={() => {
                setQ("");
                setActiveFilter("all");
                setPage(1);
                toast.success("Filtros limpos");
              }}
            >
              Limpar
            </Button>
          </div>
        </RegistryFiltersBar>

        {error ? (
          <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
            {error}
          </div>
        ) : null}

        <RegistryListTable
          columns={columns as any}
          data={rows}
          rowKey={(r) => (r as CustomerBlockDto).id}
          isLoading={loading}
          onRowClick={(row) => openEdit(row as CustomerBlockDto)}
          rowActions={(row) => [
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => openEdit(row as CustomerBlockDto)
            }
          ]}
        />

        <RegistryPagination
          page={data?.page ?? page}
          pageSize={data?.pageSize ?? pageSize}
          total={data?.total ?? rows.length}
          onPageChange={(nextPage) => setPage(nextPage)}
        />
      </div>
    </RegistryPageLayout>
  );
}

export default function CustomerBlocksPage() {
  return (
    <Suspense fallback={<div>Carregando...</div>}>
      <CustomerBlocksPageContent />
    </Suspense>
  );
}
