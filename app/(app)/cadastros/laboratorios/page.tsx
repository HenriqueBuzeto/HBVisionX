"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { createRegistryAdapter, type RegistryListResponse, type RegistryRecord } from "@/features/registry/adapters";
import type { LaboratorioData } from "@/features/registry/entities/laboratorios/types";
import { mockLaboratorios } from "@/features/registry/entities/laboratorios/mocks";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

function formatPhoneBR(value?: string) {
  if (!value) return "—";
  const digits = value.replace(/\D/g, "");
  if (digits.length === 11) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`;
  }
  if (digits.length === 10) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  }
  return value;
}

export default function LaboratoriosListPage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<LaboratorioData>("laboratorios"), []);

  const [q, setQ] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<RegistryListResponse<LaboratorioData> | null>(null);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    setError(null);

    adapter
      .list({
        page,
        pageSize,
        q: q.trim() ? q.trim() : undefined,
        status: statusFilter === "all" ? undefined : (statusFilter as any)
      })
      .then((res) => {
        if (!alive) return;
        if (res.total === 0) {
          setData({ items: mockLaboratorios, total: mockLaboratorios.length, page: 1, pageSize });
          return;
        }
        setData(res);
      })
      .catch(() => {
        if (!alive) return;
        setData({ items: mockLaboratorios, total: mockLaboratorios.length, page: 1, pageSize });
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, page, pageSize, q, statusFilter]);

  const summary = useMemo(() => {
    const items = (data?.items ?? []) as Array<RegistryRecord<LaboratorioData>>;
    const total = items.length;
    const ativos = items.filter((i) => i.status === "active").length;
    const inativos = items.filter((i) => i.status === "inactive").length;
    const bloqueados = items.filter((i) => i.status === "blocked").length;
    const updatedLast7d = items.filter((i) => {
      if (!i.updatedAt) return false;
      const t = new Date(i.updatedAt).getTime();
      return Date.now() - t <= 7 * 24 * 60 * 60 * 1000;
    }).length;
    return { total, ativos, inativos, bloqueados, updatedLast7d };
  }, [data?.items]);

  const kpis: KpiItem[] = useMemo(
    () => [
      { id: "labs-total", label: "Total de laboratórios", value: String(summary.total), trend: "neutral" },
      { id: "labs-active", label: "Ativos", value: String(summary.ativos), trend: "neutral" },
      { id: "labs-inactive", label: "Inativos", value: String(summary.inativos), trend: "neutral" },
      { id: "labs-blocked", label: "Bloqueados", value: String(summary.bloqueados), trend: "neutral" },
      { id: "labs-updated", label: "Atualizados (7d)", value: String(summary.updatedLast7d), trend: "neutral" }
    ],
    [summary.ativos, summary.bloqueados, summary.inativos, summary.total, summary.updatedLast7d]
  );

  const columns = useMemo(
    () => [
      {
        key: "code",
        header: "Código",
        render: (row: RegistryRecord<LaboratorioData>) => row.data?.code ?? "—"
      },
      {
        key: "name",
        header: "Laboratório",
        render: (row: RegistryRecord<LaboratorioData>) => row.data?.name ?? "—"
      },
      {
        key: "phone",
        header: "Telefone",
        render: (row: RegistryRecord<LaboratorioData>) => formatPhoneBR(onlyDigits(row.data?.phone ?? ""))
      },
      {
        key: "email",
        header: "E-mail",
        render: (row: RegistryRecord<LaboratorioData>) => row.data?.email?.trim() ? row.data.email : "—"
      },
      {
        key: "updatedAt",
        header: "Atualizado",
        render: (row: RegistryRecord<LaboratorioData>) =>
          row.updatedAt ? new Date(row.updatedAt).toLocaleDateString("pt-BR") : "—"
      }
    ],
    []
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Laboratórios"
          subtitle="Cadastro de laboratórios parceiros e prazos."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/cadastros")}
              onNew={() => router.push("/cadastros/laboratorios/novo")}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Laboratórios" }
          ]}
        />
      }
    >
      <div className="space-y-4">
        <section className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
          {kpis.map((item, index) => (
            <KpiCard key={item.id} item={item} index={index} compact />
          ))}
        </section>

        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input
                value={q}
                placeholder="Buscar por nome, telefone, e-mail..."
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
                  setStatusFilter(e.target.value);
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
          data={data?.items ?? []}
          rowKey={(r) => (r as RegistryRecord<LaboratorioData>).id}
          isLoading={loading}
          onRowClick={(row) => router.push(`/cadastros/laboratorios/${(row as RegistryRecord<LaboratorioData>).id}`)}
          rowActions={(row) => [
            {
              id: "view",
              label: "Detalhe",
              variant: "outline",
              onClick: () => router.push(`/cadastros/laboratorios/${(row as RegistryRecord<LaboratorioData>).id}`)
            },
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => router.push(`/cadastros/laboratorios/${(row as RegistryRecord<LaboratorioData>).id}/editar`)
            }
          ]}
        />

        {data ? (
          <RegistryPagination
            page={data.page}
            pageSize={data.pageSize}
            total={data.total}
            onPageChange={(nextPage) => setPage(nextPage)}
          />
        ) : null}
      </div>
    </RegistryPageLayout>
  );
}
