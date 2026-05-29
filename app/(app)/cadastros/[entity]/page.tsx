"use client";

import { Suspense, useEffect, useMemo, useState } from "react";
import { useParams, useRouter, useSearchParams } from "next/navigation";
import { createRegistryAdapter, type RegistryListResponse, type RegistryRecord } from "@/features/registry/adapters";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import type { RegistryEntityStatus } from "@/features/registry/adapters";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";

function titleFromEntity(entity: string) {
  return entity
    .split(/[-_]/g)
    .filter(Boolean)
    .map((s) => s.charAt(0).toUpperCase() + s.slice(1))
    .join(" ");
}

function CadastrosListPageInner() {
  const router = useRouter();
  const params = useParams<{ entity: string }>();
  const searchParams = useSearchParams();
  const entity = params?.entity ?? "";

  const adapter = useMemo(() => createRegistryAdapter(entity), [entity]);

  const q = searchParams?.get("q") ?? "";
  const [searchText, setSearchText] = useState(q);
  const [statusFilter, setStatusFilter] = useState<RegistryEntityStatus | "all">("all");
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [data, setData] = useState<RegistryListResponse<any> | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const summary = useMemo(() => {
    const items = (data?.items ?? []) as Array<RegistryRecord<any>>;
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

  useEffect(() => {
    setSearchText(q);
  }, [q]);

  useEffect(() => {
    if (!entity) return;

    let alive = true;
    setLoading(true);
    setError(null);

    adapter
      .list({
        page,
        pageSize,
        q,
        status: statusFilter === "all" ? undefined : statusFilter
      })
      .then((res) => {
        if (!alive) return;
        setData(res);
      })
      .catch((e) => {
        if (!alive) return;
        setError(e instanceof Error ? e.message : "Erro ao carregar");
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, page, q, statusFilter, pageSize, entity]);

  const title = titleFromEntity(entity);

  const columns = useMemo(() => {
    return [
      { key: "id", header: "ID" },
      {
        key: "status",
        header: "Status",
        render: (row: RegistryRecord<any>) =>
          row.status === "active" ? "Ativo" : row.status === "inactive" ? "Inativo" : "Bloqueado"
      },
      {
        key: "updatedAt",
        header: "Atualizado",
        render: (row: RegistryRecord<any>) =>
          row.updatedAt ? new Date(row.updatedAt).toLocaleDateString("pt-BR") : "—"
      }
    ];
  }, []);

  const kpis: KpiItem[] = useMemo(
    () => [
      {
        id: `${entity}-total`,
        label: `Total de ${title}`,
        value: String(summary.total),
        trend: "neutral"
      },
      {
        id: `${entity}-active`,
        label: "Ativos",
        value: String(summary.ativos),
        trend: "neutral"
      },
      {
        id: `${entity}-inactive`,
        label: "Inativos",
        value: String(summary.inativos),
        trend: "neutral"
      },
      {
        id: `${entity}-blocked`,
        label: "Bloqueados",
        value: String(summary.bloqueados),
        trend: "neutral"
      },
      {
        id: `${entity}-updated-7d`,
        label: "Atualizados (7d)",
        value: String(summary.updatedLast7d),
        trend: "neutral"
      }
    ],
    [entity, summary.ativos, summary.bloqueados, summary.inativos, summary.total, summary.updatedLast7d, title]
  );

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title={title}
          subtitle="Listagem premium com busca e ações rápidas."
          actions={
            <RegistryActionsBar
              onNew={() => router.push(`/cadastros/${entity}/novo`)}
              onBack={() => router.push("/dashboard")}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "#" },
            { label: title }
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
                value={searchText}
                placeholder="Buscar..."
                onChange={(e) => setSearchText(e.target.value)}
                onKeyDown={(e) => {
                  if (e.key !== "Enter") return;
                  const value = searchText;
                  const next = new URL(window.location.href);
                  if (value.trim()) next.searchParams.set("q", value.trim());
                  else next.searchParams.delete("q");
                  next.searchParams.delete("page");
                  router.push(next.pathname + next.search);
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
                const next = new URL(window.location.href);
                next.searchParams.delete("q");
                setSearchText("");
                router.push(next.pathname + next.search);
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
          rowKey={(r) => (r as RegistryRecord<any>).id}
          isLoading={loading}
          onRowClick={(row) => router.push(`/cadastros/${entity}/${(row as RegistryRecord<any>).id}`)}
          rowActions={(row) => [
            {
              id: "view",
              label: "Detalhe",
              variant: "outline",
              onClick: () => router.push(`/cadastros/${entity}/${(row as RegistryRecord<any>).id}`)
            },
            {
              id: "edit",
              label: "Editar",
              variant: "outline",
              onClick: () => router.push(`/cadastros/${entity}/${(row as RegistryRecord<any>).id}/editar`)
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

export default function CadastrosListPage() {
  return (
    <Suspense fallback={null}>
      <CadastrosListPageInner />
    </Suspense>
  );
}

