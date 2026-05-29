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
import { cn } from "@/utils/cn";
import { CustomerStatusBadge } from "@/features/customers/components/CustomerStatusBadge";

type CustomerCreditLimitDto = {
  id: string;
  customerId: string;
  creditLimit: number;
  usedCredit: number;
  riskLevel: string;
  requiresApprovalOverLimit: boolean;
  allowCredit: boolean;
  active: boolean;
  startsAt?: string | null;
  endsAt?: string | null;
  createdAt: string;
  updatedAt: string;
};

type CustomerCreditLimitListResponse = {
  items: CustomerCreditLimitDto[];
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

type CreditLimitFormState = {
  customerId: string;
  creditLimit: string;
  usedCredit: string;
  riskLevel: string;
  requiresApprovalOverLimit: boolean;
  allowCredit: boolean;
  startsAt: string;
  endsAt: string;
  active: boolean;
};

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

function fmtDate(value?: string | null) {
  if (!value) return "—";
  const d = new Date(value);
  return Number.isFinite(d.getTime()) ? d.toLocaleDateString("pt-BR") : "—";
}

function formatBRL(value: number) {
  if (!Number.isFinite(value)) return "—";
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function emptyForm(): CreditLimitFormState {
  return {
    customerId: "",
    creditLimit: "0",
    usedCredit: "0",
    riskLevel: "low",
    requiresApprovalOverLimit: false,
    allowCredit: true,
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

function toNumberOrZero(input: string) {
  const raw = String(input ?? "").replace(/\./g, "").replace(/,/g, ".");
  const n = Number(raw);
  return Number.isFinite(n) ? n : 0;
}

function riskLabel(value: string) {
  switch ((value ?? "").toLowerCase()) {
    case "low":
      return "Baixo";
    case "medium":
      return "Médio";
    case "high":
      return "Alto";
    default:
      return value || "—";
  }
}

function CustomerCreditLimitsPageContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  const [q, setQ] = useState("");
  const [activeFilter, setActiveFilter] = useState<"all" | "active" | "inactive">("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<CustomerCreditLimitListResponse | null>(null);

  const [customerLookupLoading, setCustomerLookupLoading] = useState(false);
  const [customerLookup, setCustomerLookup] = useState<CustomerLookup | null>(null);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [drawerMode, setDrawerMode] = useState<DrawerMode>("create");
  const [editing, setEditing] = useState<CustomerCreditLimitDto | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [form, setForm] = useState<CreditLimitFormState>(() => emptyForm());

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
        const url = new URL("/api/cadastros/clientes/limites-credito", window.location.origin);
        if (q.trim()) url.searchParams.set("customerId", q.trim());
        if (activeParam !== undefined) url.searchParams.set("active", String(activeParam));
        url.searchParams.set("page", String(page));
        url.searchParams.set("pageSize", String(pageSize));

        const res = await fetch(url.toString(), { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar limites");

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
        setError(e?.message ?? "Falha ao carregar limites");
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

  const rows = useMemo(() => data?.items ?? [], [data?.items]);

  const columns = useMemo(
    () => [
      {
        key: "customerId",
        header: "Cliente",
        render: (row: CustomerCreditLimitDto) => {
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
        key: "creditLimit",
        header: "Limite",
        render: (row: CustomerCreditLimitDto) => formatBRL(row.creditLimit)
      },
      {
        key: "usedCredit",
        header: "Usado (ref.)",
        render: (row: CustomerCreditLimitDto) => formatBRL(row.usedCredit)
      },
      {
        key: "available",
        header: "Disponível (ref.)",
        render: (row: CustomerCreditLimitDto) => formatBRL((row.creditLimit ?? 0) - (row.usedCredit ?? 0))
      },
      {
        key: "riskLevel",
        header: "Risco",
        render: (row: CustomerCreditLimitDto) => riskLabel(row.riskLevel)
      },
      {
        key: "allowCredit",
        header: "Crédito",
        render: (row: CustomerCreditLimitDto) => (row.allowCredit ? "Permitido" : "Bloqueado")
      },
      {
        key: "active",
        header: "Ativo",
        render: (row: CustomerCreditLimitDto) => (row.active ? "Sim" : "Não")
      },
      {
        key: "period",
        header: "Período",
        render: (row: CustomerCreditLimitDto) => {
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

  const openEdit = (row: CustomerCreditLimitDto) => {
    setDrawerMode("edit");
    setEditing(row);
    setForm({
      customerId: row.customerId ?? "",
      creditLimit: String(row.creditLimit ?? 0),
      usedCredit: String(row.usedCredit ?? 0),
      riskLevel: row.riskLevel ?? "low",
      requiresApprovalOverLimit: Boolean(row.requiresApprovalOverLimit),
      allowCredit: Boolean(row.allowCredit),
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
        creditLimit: toNumberOrZero(form.creditLimit),
        usedCredit: toNumberOrZero(form.usedCredit),
        riskLevel: form.riskLevel,
        requiresApprovalOverLimit: form.requiresApprovalOverLimit,
        allowCredit: form.allowCredit,
        startsAt: toIsoOrNull(form.startsAt),
        endsAt: toIsoOrNull(form.endsAt),
        active: form.active
      };

      const isEdit = drawerMode === "edit" && editing?.id;
      const url = isEdit
        ? `/api/cadastros/clientes/limites-credito/${editing!.id}`
        : `/api/cadastros/clientes/limites-credito`;

      const method = isEdit ? "PUT" : "POST";
      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar limite");

      toast.success(isEdit ? "Limite atualizado" : "Limite criado");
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
      const res = await fetch(`/api/cadastros/clientes/limites-credito/${editing.id}`, { method: "DELETE" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir limite");

      toast.success("Limite removido");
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
          title="Limites de crédito"
          subtitle="Controle comercial de crédito por cliente (fonte de verdade será calculada via financeiro no commercial-context)."
          actions={<RegistryActionsBar onBack={() => router.push("/cadastros")} onNew={openCreate} />}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Limites de crédito" }
          ]}
        />
      }
    >
      <div className="space-y-4">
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
          rowKey={(r) => (r as CustomerCreditLimitDto).id}
          isLoading={loading}
          onRowClick={(row) => openEdit(row as CustomerCreditLimitDto)}
          rowActions={(row) => [
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => openEdit(row as CustomerCreditLimitDto)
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
        <SheetContent className="sm:max-w-[560px]">
          <SheetHeader>
            <SheetTitle>{drawerMode === "edit" ? "Editar limite" : "Novo limite"}</SheetTitle>
            <SheetDescription>
              Observação: `usedCredit` aqui é referência. O valor real usado/disponível será calculado pelo `commercial-context` quando a integração financeira estiver pronta.
            </SheetDescription>
          </SheetHeader>

          <div className="px-4 pb-2 space-y-4">
            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">CustomerId</label>
              <Input
                value={form.customerId}
                placeholder="GUID do cliente"
                onChange={(e) => setForm((p) => ({ ...p, customerId: e.target.value }))}
                disabled={drawerMode === "edit"}
              />
              {drawerMode === "edit" ? (
                <p className="text-xs text-muted-foreground">Para alterar o cliente, crie um novo limite.</p>
              ) : null}
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Limite (R$)</label>
                <Input
                  value={form.creditLimit}
                  onChange={(e) => setForm((p) => ({ ...p, creditLimit: e.target.value }))}
                  placeholder="0"
                />
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Usado (ref.) (R$)</label>
                <Input
                  value={form.usedCredit}
                  onChange={(e) => setForm((p) => ({ ...p, usedCredit: e.target.value }))}
                  placeholder="0"
                />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Risco</label>
                <select
                  value={form.riskLevel}
                  onChange={(e) => setForm((p) => ({ ...p, riskLevel: e.target.value }))}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="low">Baixo</option>
                  <option value="medium">Médio</option>
                  <option value="high">Alto</option>
                </select>
              </div>

              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Ações</label>
                <div className="space-y-2">
                  <button
                    type="button"
                    onClick={() => setForm((p) => ({ ...p, allowCredit: !p.allowCredit }))}
                    className={cn(
                      "flex w-full items-center justify-between gap-3 rounded-xl border px-3 py-2 text-sm font-semibold",
                      form.allowCredit
                        ? "border-emerald-500/30 bg-emerald-500/10 text-emerald-700"
                        : "border-red-500/25 bg-red-500/10 text-red-700"
                    )}
                  >
                    <span>Crédito</span>
                    <span>{form.allowCredit ? "Permitido" : "Bloqueado"}</span>
                  </button>

                  <button
                    type="button"
                    onClick={() => setForm((p) => ({ ...p, requiresApprovalOverLimit: !p.requiresApprovalOverLimit }))}
                    className={cn(
                      "flex w-full items-center justify-between gap-3 rounded-xl border px-3 py-2 text-sm font-semibold",
                      form.requiresApprovalOverLimit
                        ? "border-amber-500/30 bg-amber-500/10 text-amber-800"
                        : "border-black/[0.10] bg-white text-zinc-900 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                    )}
                  >
                    <span>Exige aprovação acima do limite</span>
                    <span>{form.requiresApprovalOverLimit ? "Sim" : "Não"}</span>
                  </button>
                </div>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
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

export default function CustomerCreditLimitsPage() {
  return (
    <Suspense fallback={<div>Carregando...</div>}>
      <CustomerCreditLimitsPageContent />
    </Suspense>
  );
}
