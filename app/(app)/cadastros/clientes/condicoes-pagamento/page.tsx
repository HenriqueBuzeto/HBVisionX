"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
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

type RegistryEntityStatus = "active" | "inactive" | "blocked";

type RegistryRecord<TData> = {
  id: string;
  version: number;
  status: RegistryEntityStatus;
  createdAt: string;
  updatedAt: string;
  data: TData;
};

type PaymentConditionData = {
  name: string;
  days?: number;
  installments?: number;
  note?: string;
};

type ListResponse = {
  items: RegistryRecord<PaymentConditionData>[];
  total: number;
  page: number;
  pageSize: number;
};

type DrawerMode = "create" | "edit";

type FormState = {
  name: string;
  days: string;
  installments: string;
  note: string;
  status: RegistryEntityStatus;
};

function emptyForm(): FormState {
  return { name: "", days: "", installments: "", note: "", status: "active" };
}

function toOptionalInt(value: string) {
  const v = value.trim();
  if (!v) return undefined;
  const n = Number(v);
  if (!Number.isFinite(n) || !Number.isInteger(n) || n < 0) return undefined;
  return n;
}

export default function CustomerPaymentConditionsPage() {
  const router = useRouter();
  const { can } = usePermissions();
  const canDelete = can("customers.delete");
  const canCreate = can("customers.create");

  const [q, setQ] = useState("");
  const [statusFilter, setStatusFilter] = useState<RegistryEntityStatus | "all">("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<ListResponse | null>(null);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<RegistryRecord<PaymentConditionData> | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [form, setForm] = useState<FormState>(() => emptyForm());

  useEffect(() => {
    let alive = true;

    async function load() {
      setLoading(true);
      setError(null);
      try {
        const url = new URL("/api/cadastros/clientes-condicoes-pagamento", window.location.origin);
        if (q.trim()) url.searchParams.set("q", q.trim());
        if (statusFilter !== "all") url.searchParams.set("status", statusFilter);
        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", String(pageSize));

        const res = await fetch(url.toString(), { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar");

        const items = Array.isArray(payload?.items) ? payload.items : [];
        const total = typeof payload?.total === "number" ? payload.total : items.length;
        const resPage = typeof payload?.page === "number" ? payload.page : page;
        const resPageSize = typeof payload?.pageSize === "number" ? payload.pageSize : pageSize;

        if (!alive) return;
        setData({ items, total, page: resPage, pageSize: resPageSize });
      } catch (e: any) {
        if (!alive) return;
        setError(e?.message ?? "Falha ao carregar");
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
  }, [page, pageSize, q, statusFilter]);

  const rows = useMemo(() => data?.items ?? [], [data?.items]);

  const columns = useMemo(
    () => [
      {
        key: "name",
        header: "Condição",
        render: (row: RegistryRecord<PaymentConditionData>) => (
          <div className="space-y-0.5">
            <div className="font-semibold text-foreground">{row.data?.name ?? "—"}</div>
            <div className="text-xs text-muted-foreground">
              {typeof row.data?.installments === "number" ? `${row.data.installments}x` : "—"} · {typeof row.data?.days === "number" ? `${row.data.days} dias` : "—"}
            </div>
          </div>
        )
      },
      {
        key: "status",
        header: "Status",
        render: (row: RegistryRecord<PaymentConditionData>) => (row.status === "active" ? "Ativo" : row.status === "inactive" ? "Inativo" : "Bloqueado")
      },
      {
        key: "updatedAt",
        header: "Atualizado",
        render: (row: RegistryRecord<PaymentConditionData>) => (row.updatedAt ? new Date(row.updatedAt).toLocaleDateString("pt-BR") : "—")
      }
    ],
    []
  );

  const openCreate = () => {
    setDrawerMode("create");
    setEditing(null);
    setForm(emptyForm());
    setDrawerOpen(true);
  };

  const openEdit = (row: RegistryRecord<PaymentConditionData>) => {
    setDrawerMode("edit");
    setEditing(row);
    setForm({
      name: row.data?.name ?? "",
      days: typeof row.data?.days === "number" ? String(row.data.days) : "",
      installments: typeof row.data?.installments === "number" ? String(row.data.installments) : "",
      note: row.data?.note ?? "",
      status: row.status
    });
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;
    if (!form.name.trim()) {
      toast.error("Informe o nome da condição");
      return;
    }

    const days = toOptionalInt(form.days);
    const installments = toOptionalInt(form.installments);

    setSaving(true);
    try {
      const body = {
        data: {
          name: form.name.trim(),
          days,
          installments,
          note: form.note.trim() || undefined
        },
        status: form.status
      };

      const isEdit = drawerMode === "edit" && editing?.id;
      const url = isEdit ? `/api/cadastros/clientes-condicoes-pagamento/${editing!.id}` : `/api/cadastros/clientes-condicoes-pagamento`;
      const method = isEdit ? "PATCH" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ ...body, version: editing?.version })
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar");

      toast.success(isEdit ? "Condição atualizada" : "Condição criada");
      setDrawerOpen(false);
      setPage(1);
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
      const res = await fetch(`/api/cadastros/clientes-condicoes-pagamento/${editing.id}`, { method: "DELETE" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir");

      toast.success("Condição removida");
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
              title={drawerMode === "edit" ? "Editar condição" : "Nova condição"}
              subtitle="Defina como a venda pode ser parcelada e o prazo médio de pagamento."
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
                { label: "Condições de pagamento", href: "/cadastros/clientes" },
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
              <h3 className="text-sm font-semibold text-slate-855 border-b pb-2 mb-2">Informações da Condição</h3>
              
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Nome</label>
                <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Número de Parcelas</label>
                  <Input type="number" value={form.installments} onChange={(e) => setForm((p) => ({ ...p, installments: e.target.value }))} placeholder="Ex.: 3" />
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Dias de intervalo</label>
                  <Input type="number" value={form.days} onChange={(e) => setForm((p) => ({ ...p, days: e.target.value }))} placeholder="Ex.: 30" />
                </div>
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Observação</label>
                <Input value={form.note} onChange={(e) => setForm((p) => ({ ...p, note: e.target.value }))} placeholder="Opcional" />
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Status</label>
                <select
                  value={form.status}
                  onChange={(e) => setForm((p) => ({ ...p, status: e.target.value as any }))}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="active">Ativo</option>
                  <option value="inactive">Inativo</option>
                  <option value="blocked">Bloqueado</option>
                </select>
              </div>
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
              <DialogTitle className="text-destructive font-semibold">Excluir Condição de Pagamento</DialogTitle>
              <DialogDescription className="text-sm text-muted-foreground pt-2">
                Tem certeza de que deseja excluir a condição de pagamento{" "}
                <strong className="text-foreground">{editing?.data?.name}</strong>?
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
          title="Condições de pagamento"
          subtitle="Regras de prazo e parcelamento para vendas e convênios."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Condições de pagamento" }
          ]}
        />
      }
    >
      <div className="space-y-4">
        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input
                value={q}
                placeholder="Buscar por nome..."
                onChange={(e) => {
                  setQ(e.target.value);
                  setPage(1);
                }}
              />
            </div>
            <div className="w-[220px]">
              <select
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(e.target.value as any);
                  setPage(1);
                }}
                className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 whitespace-nowrap shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none select-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 focus-visible:shadow-[0_0_0_3px_rgba(249,115,22,0.15),0_1px_2px_rgba(15,23,42,0.04)] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
              >
                <option value="all">Todos os status</option>
                <option value="active">Ativo</option>
                <option value="inactive">Inativo</option>
                <option value="blocked">Bloqueado</option>
              </select>
            </div>
            <Button
              variant="outline"
              onClick={() => {
                setQ("");
                setStatusFilter("all");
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
          rowKey={(r) => (r as RegistryRecord<PaymentConditionData>).id}
          isLoading={loading}
          onRowClick={(row) => openEdit(row as RegistryRecord<PaymentConditionData>)}
          rowActions={(row) => [
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => openEdit(row as RegistryRecord<PaymentConditionData>)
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
