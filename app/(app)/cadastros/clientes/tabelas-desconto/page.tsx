"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { cn } from "@/lib/utils";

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

type DiscountTableDto = {
  id: string;
  name: string;
  description?: string | null;
  scope: string;
  discountType: string;
  discountValue?: number | null;
  validFrom?: string | null;
  validUntil?: string | null;
  isCumulative: boolean;
  requiresApproval: boolean;
  active: boolean;
  createdAt?: string;
  updatedAt?: string;
};

type ListResponse = {
  items: DiscountTableDto[];
  total: number;
  page: number;
  pageSize: number;
  hasNextPage: boolean;
};

type DrawerMode = "create" | "edit";

type FormState = {
  name: string;
  description: string;
  scope: string;
  discountType: "percentage" | "fixed_value";
  discountValue: string;
  validFrom: string;
  validUntil: string;
  isCumulative: boolean;
  requiresApproval: boolean;
  active: boolean;
};

function emptyForm(): FormState {
  return {
    name: "",
    description: "",
    scope: "commercial",
    discountType: "percentage",
    discountValue: "",
    validFrom: "",
    validUntil: "",
    isCumulative: false,
    requiresApproval: false,
    active: true
  };
}

function toOptionalDecimal(value: string) {
  const v = value.trim();
  if (!v) return null;
  const normalized = v.replace(",", ".");
  const n = Number(normalized);
  if (!Number.isFinite(n)) return null;
  return n;
}

export default function DiscountTablesRegistryPage() {
  const router = useRouter();
  const { can } = usePermissions();
  const canDelete = can("pricing.tables.manage") || can("customers.delete");
  const canCreate = can("pricing.tables.manage") || can("customers.create");

  const [loading, setLoading] = useState(true);
  const [rows, setRows] = useState<DiscountTableDto[]>([]);

  const [query, setQuery] = useState("");
  const [activeFilter, setActiveFilter] = useState<"all" | "active" | "inactive">("all");

  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [total, setTotal] = useState(0);
  const [hasNextPage, setHasNextPage] = useState(false);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<DiscountTableDto | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);

  const load = async () => {
    setLoading(true);
    try {
      const url = new URL("/api/cadastros/clientes/tabelas-desconto", window.location.origin);
      if (query.trim()) url.searchParams.set("query", query.trim());
      if (activeFilter !== "all") url.searchParams.set("active", activeFilter === "active" ? "true" : "false");
      url.searchParams.set("page", String(page));
      url.searchParams.set("pageSize", String(pageSize));

      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar tabelas");

      const items = (payload?.items ?? payload?.Items ?? []) as DiscountTableDto[];

      setRows(Array.isArray(items) ? items : []);

      const nextTotal = Number(payload?.total);
      const safeTotal = Number.isFinite(nextTotal) ? Math.max(0, nextTotal) : items.length;
      setTotal(safeTotal);

      const hasNext = typeof payload?.hasNextPage === "boolean" ? payload.hasNextPage : false;
      setHasNextPage(hasNext);
    } catch (e: any) {
      setRows([]);
      setHasNextPage(false);
      setTotal(0);
      toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [query, activeFilter, page, pageSize]);

  const columns = useMemo(
    () => [
      { key: "name", header: "Nome" },
      { key: "scope", header: "Escopo" },
      { key: "discountType", header: "Tipo" },
      { key: "discountValue", header: "Valor" },
      { key: "validity", header: "Vigência" },
      { key: "flags", header: "Regras" },
      { key: "active", header: "Ativo" }
    ],
    []
  );

  const tableRows = useMemo(() => {
    const fmtMoney = (v?: number | null) => {
      if (typeof v !== "number") return "—";
      return new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(v);
    };

    const fmtPct = (v?: number | null) => {
      if (typeof v !== "number") return "—";
      return `${v}%`;
    };

    return rows.map((r) => {
      const valueLabel = r.discountType === "fixed_value" ? fmtMoney(r.discountValue) : fmtPct(r.discountValue);
      const validity = `${r.validFrom ?? "—"} → ${r.validUntil ?? "—"}`;
      const flags = [
        r.isCumulative ? "Acumulativo" : null,
        r.requiresApproval ? "Exige aprovação" : null
      ].filter(Boolean);

      return {
        id: r.id,
        name: r.name,
        scope: r.scope,
        discountType: r.discountType === "fixed_value" ? "Valor fixo" : "Percentual",
        discountValue: valueLabel,
        validity,
        flags: flags.length ? flags.join(" · ") : "—",
        active: r.active ? "Sim" : "Não"
      };
    });
  }, [rows]);

  const openCreate = () => {
    setDrawerMode("create");
    setEditing(null);
    setForm(emptyForm());
    setDrawerOpen(true);
  };

  const openEdit = (id: string) => {
    const found = rows.find((x) => x.id === id) ?? null;
    if (!found) return;

    setDrawerMode("edit");
    setEditing(found);
    setForm({
      name: found.name ?? "",
      description: found.description ?? "",
      scope: found.scope ?? "commercial",
      discountType: (found.discountType as any) === "fixed_value" ? "fixed_value" : "percentage",
      discountValue: typeof found.discountValue === "number" ? String(found.discountValue) : "",
      validFrom: found.validFrom ?? "",
      validUntil: found.validUntil ?? "",
      isCumulative: Boolean(found.isCumulative),
      requiresApproval: Boolean(found.requiresApproval),
      active: Boolean(found.active)
    });
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;
    if (!form.name.trim()) {
      toast.error("Nome é obrigatório");
      return;
    }

    setSaving(true);
    try {
      const body = {
        name: form.name.trim(),
        description: form.description.trim() || null,
        scope: form.scope.trim() || "commercial",
        discountType: form.discountType,
        discountValue: toOptionalDecimal(form.discountValue),
        validFrom: form.validFrom.trim() || null,
        validUntil: form.validUntil.trim() || null,
        isCumulative: form.isCumulative,
        requiresApproval: form.requiresApproval,
        active: form.active
      };

      const isEdit = drawerMode === "edit" && Boolean(editing?.id);
      const url = isEdit
        ? `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(editing!.id)}`
        : "/api/cadastros/clientes/tabelas-desconto";
      const method = isEdit ? "PUT" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });

      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar");

      toast.success(isEdit ? "Tabela atualizada" : "Tabela criada");
      setDrawerOpen(false);
      await load();
      router.refresh();
    } catch (e: any) {
      toast.error("Falha ao salvar", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  };

  const remove = async () => {
    if (deleting) return;
    if (!editing?.id) return;

    setDeleting(true);
    try {
      const res = await fetch(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(editing.id)}`, { method: "DELETE" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir");

      toast.success("Tabela excluída");
      setDrawerOpen(false);
      await load();
      router.refresh();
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
              title={drawerMode === "edit" ? "Editar tabela" : "Nova tabela"}
              subtitle="Configuração geral da tabela de desconto."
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
                { label: "Tabelas de desconto", href: "/cadastros/clientes" },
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
              <h3 className="text-sm font-semibold text-slate-855 border-b pb-2 mb-2">Informações da Tabela</h3>
              
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Nome</label>
                <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Descrição</label>
                <Input value={form.description} onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))} placeholder="Opcional" />
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Status</label>
                <select
                  value={form.active ? "active" : "inactive"}
                  onChange={(e) => setForm((p) => ({ ...p, active: e.target.value === "active" }))}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="active">Ativo</option>
                  <option value="inactive">Inativo</option>
                </select>
              </div>

              <div className="flex flex-col gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setForm((p) => ({ ...p, requiresApproval: !p.requiresApproval }))}
                  className={cn(
                    "flex items-center justify-between gap-3 rounded-xl border px-3 py-2.5 text-sm font-semibold transition-all",
                    form.requiresApproval
                      ? "border-amber-500/30 bg-amber-500/10 text-amber-800"
                      : "border-black/[0.10] bg-white text-zinc-900 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  )}
                >
                  <span>Exigir aprovação do gerente acima do limite</span>
                  <span>{form.requiresApproval ? "Sim" : "Não"}</span>
                </button>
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
              <DialogTitle className="text-destructive font-semibold">Excluir Tabela de Desconto</DialogTitle>
              <DialogDescription className="text-sm text-muted-foreground pt-2">
                Tem certeza de que deseja excluir a tabela de desconto{" "}
                <strong className="text-foreground">{editing?.name}</strong>?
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
          title="Tabelas de desconto"
          subtitle="Tabelas gerais de descontos para produtos e serviços."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Tabelas de desconto" }
          ]}
        />
      }
    >
      <div className="space-y-4">
        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input
                value={query}
                placeholder="Buscar tabela..."
                onChange={(e) => {
                  setQuery(e.target.value);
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
                <option value="all">Todos os status</option>
                <option value="active">Ativo</option>
                <option value="inactive">Inativo</option>
              </select>
            </div>
            <Button
              variant="outline"
              onClick={() => {
                setQuery("");
                setActiveFilter("all");
                setPage(1);
                toast.success("Filtros limpos");
              }}
            >
              Limpar
            </Button>
          </div>
        </RegistryFiltersBar>

        <RegistryListTable
          columns={columns as any}
          data={tableRows as any}
          rowKey={(r: any) => String(r.id)}
          isLoading={loading}
          onRowClick={(row: any) => openEdit(String(row.id))}
        />

        <div className="flex items-center justify-between gap-4 mt-4">
          <RegistryPagination
            page={page}
            pageSize={pageSize}
            total={total}
            onPageChange={(nextPage) => setPage(nextPage)}
          />
          <select
            value={pageSize}
            onChange={(e) => {
              setPageSize(Number(e.target.value));
              setPage(1);
            }}
            className="h-9 rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
          >
            <option value="10">10 / pág.</option>
            <option value="20">20 / pág.</option>
            <option value="50">50 / pág.</option>
          </select>
        </div>
      </div>
    </RegistryPageLayout>
  );
}
