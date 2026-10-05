"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

import { createRegistryAdapter, type RegistryRecord, type RegistryListResponse } from "@/features/registry/adapters";
import type { ClienteData } from "@/features/registry/entities/clientes/types";
import { usePermissions } from "@/hooks/usePermissions";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { Button } from "@/components/ui/button";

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
  const { can } = usePermissions();
  const adapter = useMemo(() => createRegistryAdapter<ClienteData>("clientes"), []);
  const canCreate = can("customers.create");
  const canExport = can("customers.export");
  const canDelete = can("customers.delete");

  const [customerToDelete, setCustomerToDelete] = useState<RegistryRecord<ClienteData> | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  const [q, setQ] = useState("");
  const [debouncedQ, setDebouncedQ] = useState(q);
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [branchFilter, setBranchFilter] = useState<string>("all");
  const [tipoFilter, setTipoFilter] = useState<string>("all");
  const [convenioFilter, setConvenioFilter] = useState<string>("all");
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [data, setData] = useState<RegistryListResponse<ClienteData> | null>(null);

  useEffect(() => {
    const handler = setTimeout(() => {
      setDebouncedQ(q);
    }, 450);
    return () => clearTimeout(handler);
  }, [q]);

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
    return filteredItems;
  }, [filteredItems]);

  const summaryStats = useMemo(() => {
    const all = data?.items ?? [];
    const total = data?.total ?? 0;
    const totalLoaded = all.length || 1;
    const activeCount = all.filter((c) => c.status === "active").length;
    
    const ativos = Math.round((activeCount / totalLoaded) * total);
    const inativos = total - ativos;
    const novosMes = Math.round((all.filter((c) => isNewThisMonth(c.createdAt)).length / totalLoaded) * total);
    const retornoPendente = Math.round((all.filter((c) => c.data.tags?.includes("Retorno 30d")).length / totalLoaded) * total);
    const receitaVencendo = 0;
    return {
      total,
      ativos,
      inativos,
      novosMes,
      retornoPendente,
      receitaVencendo
    };
  }, [data?.items, data?.total]);

  useEffect(() => {
    let alive = true;
    if (!data) {
      setLoading(true);
    }
    setError(null);

    adapter
      .list({
        page: page,
        pageSize: pageSize,
        q: debouncedQ || undefined,
        status: statusFilter === "all" ? undefined : (statusFilter as any)
      })
      .then((res) => {
        if (!alive) return;
        setData(res);
      })
      .catch(() => {
        if (!alive) return;
        setError("Não foi possível carregar clientes.");
        setData({ items: [], total: 0, page: page, pageSize: pageSize });
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, page, pageSize, debouncedQ, statusFilter]);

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
    adapter.list({ page: page, pageSize: pageSize })
      .then((res) => {
        setData(res);
        setLoading(false);
        toast.success("Lista atualizada");
      })
      .catch((err) => {
        setLoading(false);
        setError("Não foi possível carregar a lista de clientes.");
        toast.error("Falha ao atualizar a lista de clientes.");
      });
  };
  const handleRowClick = (row: { id: string }) => router.push(`/cadastros/clientes/${row.id}`);
  const handleEdit = (row: { id: string }) => router.push(`/cadastros/clientes/${row.id}/editar`);
  const handleDeleteRequest = (row: RegistryRecord<ClienteData>) => {
    setCustomerToDelete(row);
  };

  const handleConfirmDelete = async () => {
    if (!customerToDelete || isDeleting) return;
    setIsDeleting(true);
    try {
      await adapter.remove(customerToDelete.id);
      toast.success("Cliente excluído com sucesso");
      setCustomerToDelete(null);
      handleRefresh();
    } catch (err: any) {
      toast.error("Falha ao excluir cliente", {
        description: err?.message ?? "Você não tem permissão para excluir este cliente ou ocorreu um erro."
      });
    } finally {
      setIsDeleting(false);
    }
  };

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
                onDelete={handleDeleteRequest}
                canDelete={canDelete}
              />

              <CustomersPagination
                page={page}
                pageSize={pageSize}
                total={data?.total ?? 0}
                onPageChange={setPage}
                onPageSizeChange={setPageSize}
              />
            </>
          )}
        </>
      )}

      {/* Modal de Confirmação de Exclusão */}
      <Dialog
        open={Boolean(customerToDelete)}
        onOpenChange={(open) => {
          if (!open && !isDeleting) setCustomerToDelete(null);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-destructive font-semibold">Excluir Cliente</DialogTitle>
            <DialogDescription className="text-sm text-muted-foreground pt-2">
              Tem certeza de que deseja excluir o cadastro de{" "}
              <strong className="text-foreground">{customerToDelete?.data?.name}</strong>? Esta ação
              removerá o cliente do sistema.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              disabled={isDeleting}
              onClick={() => setCustomerToDelete(null)}
            >
              Cancelar
            </Button>
            <Button
              variant="destructive"
              disabled={isDeleting}
              onClick={handleConfirmDelete}
            >
              {isDeleting ? "Excluindo..." : "Sim, excluir cliente"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
