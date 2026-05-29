"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { createRegistryAdapter, type RegistryListResponse } from "@/features/registry/adapters";
import type { ClienteData } from "@/features/registry/entities/clientes/types";
import { buildAuthHeaders, useMockAuthContext } from "@/features/registry/security/mockAuth";
import { can } from "@/features/registry/security/policyEngine";

import {
  CustomersPageHeader,
  CustomersSummaryCards,
  CustomersToolbar,
  CustomersTable,
  CustomersPagination,
  CustomersEmptyState,
  CustomersLoadingState
} from "@/features/customers/components";

function isNewThisMonth(createdAt: string) {
  const created = new Date(createdAt);
  const now = new Date();
  return created.getMonth() === now.getMonth() && created.getFullYear() === now.getFullYear();
}

export default function ClientesListPage() {
  const router = useRouter();
  const auth = useMockAuthContext();
  const adapter = useMemo(
    () => createRegistryAdapter<ClienteData>("clientes", "", { headers: buildAuthHeaders(auth) }),
    [auth]
  );
  const canCreate = can(auth, "customer.create").allowed;
  const canExport = can(auth, "customer.export").allowed;

  const [q, setQ] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [branchFilter, setBranchFilter] = useState<string>("all");
  const [tipoFilter, setTipoFilter] = useState<string>("all");
  const [convenioFilter, setConvenioFilter] = useState<string>("all");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<RegistryListResponse<ClienteData> | null>(null);

  const filteredItems = useMemo(() => {
    let items = data?.items ?? [];

    return items.filter((c) => {
      if (statusFilter !== "all" && c.status !== statusFilter) return false;
      if (branchFilter !== "all" && c.branchName !== branchFilter) return false;
      if (tipoFilter !== "all" && c.data.tipo !== tipoFilter) return false;
      if (convenioFilter === "sem") {
        if (c.data.convenio) return false;
      } else if (convenioFilter !== "all" && c.data.convenio !== convenioFilter) return false;

      if (q.trim()) {
        const hay = `${c.data.name} ${c.data.document} ${c.data.contact.phone} ${c.data.code}`.toLowerCase();
        if (!hay.includes(q.trim().toLowerCase())) return false;
      }
      return true;
    });
  }, [data?.items, q, statusFilter, branchFilter, tipoFilter, convenioFilter]);

  const paginatedItems = useMemo(() => {
    const start = (page - 1) * pageSize;
    return filteredItems.slice(start, start + pageSize);
  }, [filteredItems, page, pageSize]);

  const summaryStats = useMemo(() => {
    const all = data?.items ?? [];
    const total = all.length;
    const ativos = all.filter((c) => c.status === "active").length;
    const inativos = all.filter((c) => c.status === "inactive").length;
    const novosMes = all.filter((c) => isNewThisMonth(c.createdAt)).length;
    const retornoPendente = all.filter((c) => c.data.tags?.includes("Retorno 30d")).length;
    const receitaVencendo = 0;
    return {
      total,
      ativos,
      inativos,
      novosMes,
      retornoPendente,
      receitaVencendo
    };
  }, [data?.items]);

  useEffect(() => {
    let alive = true;
    setLoading(true);
    setError(null);

    adapter
      .list({
        page: 1,
        pageSize: 100,
        q: q || undefined,
        status: statusFilter === "all" ? undefined : (statusFilter as any)
      })
      .then((res) => {
        if (!alive) return;
        setData(res);
      })
      .catch(() => {
        if (!alive) return;
        setError("Não foi possível carregar clientes.");
        setData({ items: [], total: 0, page: 1, pageSize: 100 });
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, q, statusFilter]);

  const handleClearFilters = () => {
    setQ("");
    setStatusFilter("all");
    setBranchFilter("all");
    setTipoFilter("all");
    setConvenioFilter("all");
    setPage(1);
  };

  const handleNew = () => router.push("/cadastros/clientes/novo");
  const handleExport = () =>
    toast.success("Exportação iniciada", {
      description: "O arquivo será gerado com os filtros selecionados."
    });
  const handleRefresh = () => {
    setLoading(true);
    adapter.list({ page: 1, pageSize: 100 }).then((res) => {
      setData(res);
      setLoading(false);
      toast.success("Lista atualizada");
    });
  };
  const handleRowClick = (row: { id: string }) => router.push(`/cadastros/clientes/${row.id}`);
  const handleEdit = (row: { id: string }) => router.push(`/cadastros/clientes/${row.id}/editar`);

  return (
    <div className="space-y-8">
      <CustomersPageHeader
        onNew={canCreate ? handleNew : undefined}
        onExport={canExport ? handleExport : undefined}
        onRefresh={handleRefresh}
        onAdvancedFilters={() => {}}
        canCreate={canCreate}
        canExport={canExport}
      />

      {loading ? (
        <CustomersLoadingState />
      ) : (
        <>
          <CustomersSummaryCards
            total={summaryStats.total}
            ativos={summaryStats.ativos}
            inativos={summaryStats.inativos}
            novosMes={summaryStats.novosMes}
            retornoPendente={summaryStats.retornoPendente}
            receitaVencendo={summaryStats.receitaVencendo}
          />

          <CustomersToolbar
            search={q}
            onSearchChange={setQ}
            statusFilter={statusFilter}
            onStatusFilterChange={setStatusFilter}
            branchFilter={branchFilter}
            onBranchFilterChange={setBranchFilter}
            tipoFilter={tipoFilter}
            onTipoFilterChange={setTipoFilter}
            convenioFilter={convenioFilter}
            onConvenioFilterChange={setConvenioFilter}
            onClear={handleClearFilters}
            resultCount={filteredItems.length}
          />

          {error ? (
            <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
              {error}
            </div>
          ) : filteredItems.length === 0 ? (
            <CustomersEmptyState
              variant={q || statusFilter !== "all" || branchFilter !== "all" || tipoFilter !== "all" || convenioFilter !== "all" ? "no-results" : "empty"}
              onAction={q || statusFilter !== "all" || branchFilter !== "all" || tipoFilter !== "all" || convenioFilter !== "all" ? handleClearFilters : canCreate ? handleNew : undefined}
              actionLabel={q || statusFilter !== "all" || branchFilter !== "all" || tipoFilter !== "all" || convenioFilter !== "all" ? "Limpar filtros" : "Novo cliente"}
            />
          ) : (
            <>
              <CustomersTable
                data={paginatedItems}
                onRowClick={handleRowClick}
                onEdit={handleEdit}
                onView={handleRowClick}
              />

              <CustomersPagination
                page={page}
                pageSize={pageSize}
                total={filteredItems.length}
                onPageChange={setPage}
                onPageSizeChange={setPageSize}
              />
            </>
          )}
        </>
      )}
    </div>
  );
}
