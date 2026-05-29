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

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Tabelas de desconto"
          subtitle="Cadastre tabelas de desconto (sem regras/vínculos nesta tela inicial)."
          breadcrumbs={[
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Tabelas de desconto" }
          ]}
        />
      }
      actionsBar={<RegistryActionsBar onNew={openCreate} />}
    >
      <RegistryFiltersBar>
        <div className="flex flex-wrap gap-2 items-center justify-between">
          <div className="flex gap-2">
            <Input value={query} onChange={(e) => setQuery(e.target.value)} placeholder="Buscar por nome" className="w-[340px]" />
            <select
              value={activeFilter}
              onChange={(e) => setActiveFilter(e.target.value as any)}
              className="h-10 rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
            >
              <option value="all">Todos</option>
              <option value="active">Ativos</option>
              <option value="inactive">Inativos</option>
            </select>
          </div>

          <div className="text-xs text-muted-foreground">
            {loading ? "Carregando..." : `${rows.length} registros`}
          </div>
        </div>
      </RegistryFiltersBar>

      <RegistryListTable
        isLoading={loading}
        columns={columns as any}
        data={tableRows as any}
        rowKey={(row: any) => String(row.id)}
        onRowClick={(row: any) => openEdit(String(row.id))}
      />

      <div className="mt-4 flex items-center justify-between gap-3">
        <RegistryPagination page={page} pageSize={pageSize} total={total} onPageChange={setPage} />
        <select
          value={String(pageSize)}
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

      <Sheet open={drawerOpen} onOpenChange={setDrawerOpen}>
        <SheetContent className="sm:max-w-[720px]">
          <SheetHeader>
            <SheetTitle>{drawerMode === "edit" ? "Editar tabela" : "Nova tabela"}</SheetTitle>
            <SheetDescription>Configuração geral da tabela de desconto.</SheetDescription>
          </SheetHeader>

          <div className="px-4 pb-2 space-y-4">
            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">Nome</label>
              <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
            </div>

            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">Descrição</label>
              <Input value={form.description} onChange={(e) => setForm((p) => ({ ...p, description: e.target.value }))} />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Escopo</label>
                <select
                  value={form.scope}
                  onChange={(e) => setForm((p) => ({ ...p, scope: e.target.value }))}
                  className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                >
                  <option value="commercial">Comercial</option>
                </select>
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Tipo de desconto</label>
                <select
                  value={form.discountType}
                  onChange={(e) => setForm((p) => ({ ...p, discountType: e.target.value as any }))}
                  className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                >
                  <option value="percentage">Percentual</option>
                  <option value="fixed_value">Valor fixo</option>
                </select>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Valor</label>
                <Input value={form.discountValue} onChange={(e) => setForm((p) => ({ ...p, discountValue: e.target.value }))} placeholder="Ex.: 10 ou 25,5" />
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Ativo</label>
                <select
                  value={form.active ? "yes" : "no"}
                  onChange={(e) => setForm((p) => ({ ...p, active: e.target.value === "yes" }))}
                  className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                >
                  <option value="yes">Sim</option>
                  <option value="no">Não</option>
                </select>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Vigência inicial</label>
                <Input type="date" value={form.validFrom} onChange={(e) => setForm((p) => ({ ...p, validFrom: e.target.value }))} />
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Vigência final</label>
                <Input type="date" value={form.validUntil} onChange={(e) => setForm((p) => ({ ...p, validUntil: e.target.value }))} />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Acumulativo</label>
                <select
                  value={form.isCumulative ? "yes" : "no"}
                  onChange={(e) => setForm((p) => ({ ...p, isCumulative: e.target.value === "yes" }))}
                  className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                >
                  <option value="no">Não</option>
                  <option value="yes">Sim</option>
                </select>
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Exige aprovação</label>
                <select
                  value={form.requiresApproval ? "yes" : "no"}
                  onChange={(e) => setForm((p) => ({ ...p, requiresApproval: e.target.value === "yes" }))}
                  className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                >
                  <option value="no">Não</option>
                  <option value="yes">Sim</option>
                </select>
              </div>
            </div>
          </div>

          <SheetFooter>
            <div className="flex items-center justify-between gap-2">
              <div>
                {drawerMode === "edit" ? (
                  <Button variant="destructive" onClick={() => void remove()} disabled={deleting}>
                    {deleting ? "Excluindo..." : "Excluir"}
                  </Button>
                ) : null}
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" onClick={() => setDrawerOpen(false)}>
                  Cancelar
                </Button>
                <Button onClick={() => void save()} disabled={saving}>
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
