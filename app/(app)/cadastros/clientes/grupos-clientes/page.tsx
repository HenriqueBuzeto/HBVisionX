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

type RegistryEntityStatus = "active" | "inactive" | "blocked";

type RegistryRecord<TData> = {
  id: string;
  version: number;
  status: RegistryEntityStatus;
  createdAt: string;
  updatedAt: string;
  data: TData;
};

type CustomerGroupData = {
  name: string;
  description?: string;
  defaultDiscountPercent?: number;
  defaultPaymentConditionId?: string;
};

type ListResponse = {
  items: RegistryRecord<CustomerGroupData>[];
  total: number;
  page: number;
  pageSize: number;
};

type DrawerMode = "create" | "edit";

type FormState = {
  name: string;
  description: string;
  defaultDiscountPercent: string;
  defaultPaymentConditionId: string;
  status: RegistryEntityStatus;
};

function emptyForm(): FormState {
  return {
    name: "",
    description: "",
    defaultDiscountPercent: "",
    defaultPaymentConditionId: "",
    status: "active"
  };
}

function toOptionalPercent(value: string) {
  const v = value.trim();
  if (!v) return undefined;
  const normalized = v.replace(",", ".");
  const n = Number(normalized);
  if (!Number.isFinite(n)) return undefined;
  if (n < 0 || n > 100) return undefined;
  return n;
}

export default function CustomerGroupsPage() {
  const router = useRouter();

  const [q, setQ] = useState("");
  const [statusFilter, setStatusFilter] = useState<RegistryEntityStatus | "all">("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<ListResponse | null>(null);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<RegistryRecord<CustomerGroupData> | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [form, setForm] = useState<FormState>(() => emptyForm());

  useEffect(() => {
    let alive = true;

    async function load() {
      setLoading(true);
      setError(null);
      try {
        const url = new URL("/api/cadastros/clientes-grupos", window.location.origin);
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
        header: "Grupo",
        render: (row: RegistryRecord<CustomerGroupData>) => (
          <div className="space-y-0.5">
            <div className="font-semibold text-foreground">{row.data?.name ?? "—"}</div>
            {row.data?.description ? <div className="text-xs text-muted-foreground">{row.data.description}</div> : null}
          </div>
        )
      },
      {
        key: "defaultDiscountPercent",
        header: "Desconto padrão",
        render: (row: RegistryRecord<CustomerGroupData>) =>
          typeof row.data?.defaultDiscountPercent === "number" ? `${row.data.defaultDiscountPercent}%` : "—"
      },
      {
        key: "defaultPaymentConditionId",
        header: "Condição pagamento (ref)",
        render: (row: RegistryRecord<CustomerGroupData>) => (row.data?.defaultPaymentConditionId ? row.data.defaultPaymentConditionId : "—")
      },
      {
        key: "status",
        header: "Status",
        render: (row: RegistryRecord<CustomerGroupData>) => (row.status === "active" ? "Ativo" : row.status === "inactive" ? "Inativo" : "Bloqueado")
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

  const openEdit = (row: RegistryRecord<CustomerGroupData>) => {
    setDrawerMode("edit");
    setEditing(row);
    setForm({
      name: row.data?.name ?? "",
      description: row.data?.description ?? "",
      defaultDiscountPercent:
        typeof row.data?.defaultDiscountPercent === "number" ? String(row.data.defaultDiscountPercent) : "",
      defaultPaymentConditionId: row.data?.defaultPaymentConditionId ?? "",
      status: row.status
    });
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;
    if (!form.name.trim()) {
      toast.error("Informe o nome do grupo");
      return;
    }

    const defaultDiscountPercent = toOptionalPercent(form.defaultDiscountPercent);

    setSaving(true);
    try {
      const body = {
        data: {
          name: form.name.trim(),
          description: form.description.trim() || undefined,
          defaultDiscountPercent,
          defaultPaymentConditionId: form.defaultPaymentConditionId.trim() || undefined
        },
        status: form.status
      };

      const isEdit = drawerMode === "edit" && editing?.id;
      const url = isEdit ? `/api/cadastros/clientes-grupos/${editing!.id}` : `/api/cadastros/clientes-grupos`;
      const method = isEdit ? "PATCH" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ ...body, version: editing?.version })
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar");

      toast.success(isEdit ? "Grupo atualizado" : "Grupo criado");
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
      const res = await fetch(`/api/cadastros/clientes-grupos/${editing.id}`, { method: "DELETE" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir");

      toast.success("Grupo removido");
      setDrawerOpen(false);
      setPage(1);
    } catch (e: any) {
      toast.error("Falha ao excluir", { description: e?.message ?? "Erro" });
    } finally {
      setDeleting(false);
    }
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Grupos de clientes"
          subtitle="Segmentação por perfil com regras de desconto e condições comerciais."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Grupos de clientes" }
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
                placeholder="Buscar grupo..."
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
          rowKey={(r) => (r as RegistryRecord<CustomerGroupData>).id}
          isLoading={loading}
          onRowClick={(row) => openEdit(row as RegistryRecord<CustomerGroupData>)}
          rowActions={(row) => [
            {
              id: "members",
              label: "Membros",
              variant: "outline",
              onClick: () => router.push(`/cadastros/clientes/grupos-clientes/${(row as RegistryRecord<CustomerGroupData>).id}`)
            },
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => openEdit(row as RegistryRecord<CustomerGroupData>)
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

      <Sheet open={drawerOpen} onOpenChange={setDrawerOpen}>
        <SheetContent className="sm:max-w-[640px]">
          <SheetHeader>
            <SheetTitle>{drawerMode === "edit" ? "Editar grupo" : "Novo grupo"}</SheetTitle>
            <SheetDescription>
              MVP: configurações salvas no registry. Produção: este cadastro deve migrar para EF Core e entrar no commercial-context.
            </SheetDescription>
          </SheetHeader>

          <div className="px-4 pb-2 space-y-4">
            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">Nome</label>
              <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
            </div>

            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">Descrição</label>
              <Input value={form.description} onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))} placeholder="Opcional" />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Desconto padrão (%)</label>
                <Input
                  value={form.defaultDiscountPercent}
                  onChange={(e) => setForm((p) => ({ ...p, defaultDiscountPercent: e.target.value }))}
                  placeholder="Ex.: 10"
                  inputMode="decimal"
                />
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Condição de pagamento (ID ref)</label>
                <Input
                  value={form.defaultPaymentConditionId}
                  onChange={(e) => setForm((p) => ({ ...p, defaultPaymentConditionId: e.target.value }))}
                  placeholder="Ex.: uuid"
                />
              </div>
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

          <SheetFooter>
            <div className="flex items-center justify-between gap-2">
              <div>
                {drawerMode === "edit" ? (
                  <Button variant="destructive" onClick={remove} disabled={deleting}>
                    {deleting ? "Excluindo..." : "Excluir"}
                  </Button>
                ) : null}
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" onClick={() => setDrawerOpen(false)}>
                  Cancelar
                </Button>
                <Button onClick={save} disabled={saving}>
                  {saving ? "Salvando..." : "Salvar"}
                </Button>
              </div>
            </div>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </RegistryPageLayout>
  );
}
