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

type CustomerAgreementDto = {
  id: string;
  name: string;
  code?: string | null;
  description?: string | null;
  discountType: "percentage" | "fixed_value" | "price_table" | "custom" | string;
  discountValue?: number | null;
  requiresAuthorization: boolean;
  requiresCardNumber: boolean;
  validityStart?: string | null;
  validityEnd?: string | null;
  maxDiscountPercentage?: number | null;
  active: boolean;
  createdAt?: string;
  updatedAt?: string;
};

type ListResponse = {
  items: CustomerAgreementDto[];
  total: number;
  page: number;
  pageSize: number;
  hasNextPage: boolean;
};

type DrawerMode = "create" | "edit";

type FormState = {
  name: string;
  code: string;
  discountType: "percentage" | "fixed_value" | "price_table" | "custom";
  discountValue: string;
  requiresAuthorization: boolean;
  requiresCardNumber: boolean;
  validityStart: string;
  validityEnd: string;
  active: boolean;
};

function emptyForm(): FormState {
  return {
    name: "",
    code: "",
    discountType: "percentage",
    discountValue: "",
    requiresAuthorization: false,
    requiresCardNumber: false,
    validityStart: "",
    validityEnd: "",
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

export default function CustomerAgreementsRegistryPage() {
  const router = useRouter();
  const { can } = usePermissions();
  const canDelete = can("customers.delete");
  const canCreate = can("customers.create");

  const [q, setQ] = useState("");
  const [activeFilter, setActiveFilter] = useState<"all" | "active" | "inactive">("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<ListResponse | null>(null);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<CustomerAgreementDto | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [form, setForm] = useState<FormState>(() => emptyForm());

  useEffect(() => {
    let alive = true;

    async function load() {
      setLoading(true);
      setError(null);

      try {
        const url = new URL("/api/cadastros/clientes/convenios", window.location.origin);
        if (q.trim()) url.searchParams.set("query", q.trim());
        if (activeFilter !== "all") url.searchParams.set("active", activeFilter === "active" ? "true" : "false");
        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", String(pageSize));

        const res = await fetch(url.toString(), { method: "GET" });
        const payload = await res.json().catch(() => null);

        if (!res.ok) {
          throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar convênios");
        }

        const items = (payload?.items ?? payload?.Items ?? []) as CustomerAgreementDto[];
        const list = Array.isArray(items) ? items : [];
        const hasNextPage = list.length >= pageSize;

        if (!alive) return;
        setData({
          items: list,
          total: page * pageSize + list.length,
          page,
          pageSize,
          hasNextPage
        });
      } catch (e: any) {
        if (!alive) return;
        setError(e?.message ?? "Falha ao carregar convênios");
        setData({ items: [], total: 0, page: 1, pageSize, hasNextPage: false });
      } finally {
        if (!alive) return;
        setLoading(false);
      }
    }

    void load();
    return () => {
      alive = false;
    };
  }, [activeFilter, page, pageSize, q]);

  const rows = useMemo(() => data?.items ?? [], [data?.items]);

  const columns = useMemo(
    () => [
      {
        key: "name",
        header: "Convênio",
        render: (row: CustomerAgreementDto) => (
          <div className="space-y-0.5">
            <div className="font-semibold text-foreground">{row.name ?? "—"}</div>
            <div className="text-xs text-muted-foreground">{row.code?.trim() ? `Código: ${row.code}` : "Sem código"}</div>
          </div>
        )
      },
      {
        key: "discount",
        header: "Desconto",
        render: (row: CustomerAgreementDto) => {
          if (!row.discountType) return "—";
          const val = row.discountValue;
          if (row.discountType === "percentage") return typeof val === "number" ? `${val}%` : "%";
          if (row.discountType === "fixed_value") return typeof val === "number" ? `R$ ${val.toFixed(2)}` : "R$";
          return row.discountType;
        }
      },
      {
        key: "requirements",
        header: "Regras",
        render: (row: CustomerAgreementDto) => {
          const parts: string[] = [];
          if (row.requiresAuthorization) parts.push("Autorização");
          if (row.requiresCardNumber) parts.push("Carteirinha");
          return parts.length ? parts.join(" · ") : "—";
        }
      },
      {
        key: "validity",
        header: "Vigência",
        render: (row: CustomerAgreementDto) => {
          const start = row.validityStart ? row.validityStart : null;
          const end = row.validityEnd ? row.validityEnd : null;
          if (!start && !end) return "—";
          return `${start ?? "—"} → ${end ?? "—"}`;
        }
      },
      {
        key: "active",
        header: "Ativo",
        render: (row: CustomerAgreementDto) => (row.active ? "Sim" : "Não")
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

  const openEdit = (row: CustomerAgreementDto) => {
    setDrawerMode("edit");
    setEditing(row);
    setForm({
      name: row.name ?? "",
      code: row.code ?? "",
      discountType: (row.discountType as any) || "percentage",
      discountValue: row.discountValue === null || row.discountValue === undefined ? "" : String(row.discountValue),
      requiresAuthorization: Boolean(row.requiresAuthorization),
      requiresCardNumber: Boolean(row.requiresCardNumber),
      validityStart: row.validityStart ?? "",
      validityEnd: row.validityEnd ?? "",
      active: Boolean(row.active)
    });
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;
    if (!form.name.trim()) {
      toast.error("Informe o nome do convênio");
      return;
    }

    const discountValue = toOptionalDecimal(form.discountValue);

    setSaving(true);
    try {
      const body = {
        name: form.name.trim(),
        code: form.code.trim() || null,
        discountType: form.discountType,
        discountValue,
        requiresAuthorization: form.requiresAuthorization,
        requiresCardNumber: form.requiresCardNumber,
        validityStart: form.validityStart.trim() || null,
        validityEnd: form.validityEnd.trim() || null,
        active: form.active
      };

      const isEdit = drawerMode === "edit" && editing?.id;
      const url = isEdit ? `/api/cadastros/clientes/convenios/${editing!.id}` : `/api/cadastros/clientes/convenios`;
      const method = isEdit ? "PUT" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar");

      toast.success(isEdit ? "Convênio atualizado" : "Convênio criado");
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
      const res = await fetch(`/api/cadastros/clientes/convenios/${editing.id}`, { method: "DELETE" });

      if (res.status === 204) {
        toast.success("Convênio removido");
        setDrawerOpen(false);
        setPage(1);
        return;
      }

      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir");

      toast.success("Convênio removido");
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
              title={drawerMode === "edit" ? "Editar convênio" : "Novo convênio"}
              subtitle="Este cadastro define regras do convênio. O vínculo do cliente com o convênio é feito separadamente."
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
                { label: "Convênios", href: "/cadastros/clientes" },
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
              <h3 className="text-sm font-semibold text-slate-850 border-b pb-2 mb-2">Informações do Convênio</h3>
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Nome</label>
                  <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Código</label>
                  <Input value={form.code} onChange={(e) => setForm((p) => ({ ...p, code: e.target.value }))} placeholder="Opcional" />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Tipo de desconto</label>
                  <select
                    value={form.discountType}
                    onChange={(e) => setForm((p) => ({ ...p, discountType: e.target.value as any }))}
                    className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  >
                    <option value="percentage">Percentual (%)</option>
                    <option value="fixed_value">Valor fixo (R$)</option>
                    <option value="price_table">Tabela de preço</option>
                    <option value="custom">Custom</option>
                  </select>
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Valor do desconto</label>
                  <Input
                    value={form.discountValue}
                    onChange={(e) => setForm((p) => ({ ...p, discountValue: e.target.value }))}
                    placeholder={form.discountType === "percentage" ? "Ex.: 10" : "Ex.: 25,00"}
                    inputMode="decimal"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Vigência inicial</label>
                  <Input type="date" value={form.validityStart} onChange={(e) => setForm((p) => ({ ...p, validityStart: e.target.value }))} />
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Vigência final</label>
                  <Input type="date" value={form.validityEnd} onChange={(e) => setForm((p) => ({ ...p, validityEnd: e.target.value }))} />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Exige autorização</label>
                  <select
                    value={form.requiresAuthorization ? "yes" : "no"}
                    onChange={(e) => setForm((p) => ({ ...p, requiresAuthorization: e.target.value === "yes" }))}
                    className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  >
                    <option value="no">Não</option>
                    <option value="yes">Sim</option>
                  </select>
                </div>
                <div className="space-y-2">
                  <label className="text-xs font-semibold text-muted-foreground">Exige carteirinha</label>
                  <select
                    value={form.requiresCardNumber ? "yes" : "no"}
                    onChange={(e) => setForm((p) => ({ ...p, requiresCardNumber: e.target.value === "yes" }))}
                    className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                  >
                    <option value="no">Não</option>
                    <option value="yes">Sim</option>
                  </select>
                </div>
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Ativo</label>
                <select
                  value={form.active ? "yes" : "no"}
                  onChange={(e) => setForm((p) => ({ ...p, active: e.target.value === "yes" }))}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="yes">Sim</option>
                  <option value="no">Não</option>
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
              <DialogTitle className="text-destructive font-semibold">Excluir Convênio</DialogTitle>
              <DialogDescription className="text-sm text-muted-foreground pt-2">
                Tem certeza de que deseja excluir o convênio{" "}
                <strong className="text-foreground">{editing?.name}</strong>? Esta ação
                removerá as regras deste convênio do sistema.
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
          title="Convênios"
          subtitle="Cadastro do convênio (regras e vigência). O vínculo com cliente é feito separadamente."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Convênios" }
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
                placeholder="Buscar por nome ou código..."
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
                <option value="all">Ativos e inativos</option>
                <option value="active">Somente ativos</option>
                <option value="inactive">Somente inativos</option>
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
          rowKey={(r) => (r as CustomerAgreementDto).id}
          isLoading={loading}
          onRowClick={(row) => openEdit(row as CustomerAgreementDto)}
          rowActions={(row) => [
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => openEdit(row as CustomerAgreementDto)
            }
          ]}
        />

        <RegistryPagination
          page={data?.page ?? page}
          pageSize={data?.pageSize ?? pageSize}
          total={data?.total ?? rows.length}
          onPageChange={(nextPage) => {
            if (nextPage > (data?.page ?? page) && !data?.hasNextPage) return;
            setPage(nextPage);
          }}
        />
      </div>
    </RegistryPageLayout>
  );
}
