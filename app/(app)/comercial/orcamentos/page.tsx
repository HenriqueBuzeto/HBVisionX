"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { useQuotes } from "@/features/commercial/quotes/api";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { useAuth } from "@/components/providers/AuthProvider";
import { QuoteStatusMap } from "@/features/commercial/constants/statusMappings";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Search, Plus } from "lucide-react";
import { formatCurrency } from "@/lib/utils";
import type { RegistryListColumn } from "@/components/registry/registryTypes";
import type { Quote, QuoteFilters } from "@/features/commercial/quotes/types";
import { SellerSelect } from "@/features/commercial/quotes/components/SellerSelect";

export default function QuotesPage() {
  const router = useRouter();
  const { user, loading: authLoading } = useAuth();

  // FRONTEND RBAC INFRASTRUCTURE GAP: 
  // There is no official usePermissions or 'comercial.orcamentos.visualizar' currently available.
  // We use the closest boundary (authenticated user) and allow access.

  const [filters, setFilters] = useState<QuoteFilters>({
    page: 0,
    pageSize: 20,
    sortKey: "createdAt",
    sortOrder: "desc",
    sellerId: "all",
  });

  const { data, isLoading, isError, refetch } = useQuotes(filters);

  if (authLoading) {
    return <div className="p-8 text-center text-muted-foreground">Carregando módulo de orçamentos...</div>;
  }

  const columns: RegistryListColumn<Quote>[] = [
    {
      key: "number",
      label: "Número",
      sortable: true,
      render: (row) => <span className="font-medium">#{row.number}</span>,
    },
    {
      key: "customerOrProspect",
      label: "Cliente / Prospect",
      sortable: false,
      render: (row) => row.prospectName || "Cliente Registrado",
    },
    {
      key: "createdAt",
      label: "Data",
      sortable: true,
      render: (row) => new Date(row.createdAt).toLocaleDateString("pt-BR"),
    },
    {
      key: "validUntil",
      label: "Validade",
      sortable: true,
      render: (row) => row.validUntil ? new Date(row.validUntil).toLocaleDateString("pt-BR") : "-",
    },
    {
      key: "netTotal",
      label: "Valor",
      sortable: true,
      render: (row) => formatCurrency(row.netTotal),
    },
    {
      key: "effectiveStatus",
      label: "Status",
      sortable: false,
      render: (row) => {
        const statusKey = row.effectiveStatus ? String(row.effectiveStatus).toLowerCase() : "";
        const mapping = QuoteStatusMap[statusKey] || { label: row.effectiveStatus || "-", variant: "outline" };
        return <Badge variant={mapping.variant}>{mapping.label}</Badge>;
      },
    },
  ];

  const handleSearch = (e: React.ChangeEvent<HTMLInputElement>) => {
    setFilters((prev) => ({ ...prev, search: e.target.value, page: 0 }));
  };

  const handleStatusChange = (status: string) => {
    setFilters((prev) => ({ ...prev, status: status === "all" ? undefined : status, page: 0 }));
  };

  const handleSellerChange = (sellerId: string) => {
    setFilters((prev) => ({ ...prev, sellerId, page: 0 }));
  };

  const handleDateChange = (field: 'createdFrom' | 'createdTo', value: string) => {
    setFilters((prev) => ({
      ...prev,
      [field]: value ? new Date(value).toISOString() : undefined,
      page: 0
    }));
  };

  const handlePaginationChange = (page: number) => {
    setFilters((prev) => ({ ...prev, page }));
  };

  const handleSortChange = (key: string, order: "asc" | "desc" | null) => {
    setFilters((prev) => ({
      ...prev,
      sortKey: order ? key : undefined,
      sortOrder: order || undefined,
      page: 0,
    }));
  };

  if (isError) {
    return (
      <div className="p-8 text-center space-y-4">
        <p className="text-destructive">Não foi possível carregar os orçamentos.</p>
        <Button onClick={() => refetch()}>Tentar novamente</Button>
      </div>
    );
  }

  const headerActions = true ? (
    <Button onClick={() => router.push("/comercial/orcamentos/novo")}>
      <Plus className="mr-2 h-4 w-4" /> Novo orçamento
    </Button>
  ) : undefined;

  return (
    <RegistryPageLayout 
      header={
        <RegistryHeader 
          title="Orçamentos" 
          subtitle="Gerencie os orçamentos comerciais."
          actions={headerActions}
        />
      }
    >
      <div className="flex flex-col gap-4 py-4 px-6 border-b border-border/50 bg-card/30">
        <div className="flex items-center gap-4 flex-wrap">
          <div className="relative flex-1 min-w-[250px] max-w-sm">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
            <Input
              placeholder="Buscar por número ou nome..."
              className="pl-9 bg-white dark:bg-black/20"
              value={filters.search || ""}
              onChange={handleSearch}
            />
          </div>
          <Select value={filters.status || "all"} onValueChange={handleStatusChange}>
            <SelectTrigger className="w-[180px] bg-white dark:bg-black/20">
              <SelectValue placeholder="Status" />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="all">Todos</SelectItem>
              <SelectItem value="DRAFT">Rascunho</SelectItem>
              <SelectItem value="OPEN">Em aberto</SelectItem>
              <SelectItem value="ACCEPTED">Aceito</SelectItem>
              <SelectItem value="REJECTED">Rejeitado</SelectItem>
              <SelectItem value="EXPIRED">Expirado</SelectItem>
              <SelectItem value="CANCELED">Cancelado</SelectItem>
            </SelectContent>
          </Select>
          
          <div className="w-[200px]">
            <SellerSelect value={filters.sellerId || "all"} onValueChange={handleSellerChange} showAllOption />
          </div>

          <div className="flex items-center gap-2">
            <Input 
              type="date" 
              className="w-[140px]" 
              value={filters.createdFrom ? filters.createdFrom.split("T")[0] : ""} 
              onChange={(e) => handleDateChange('createdFrom', e.target.value)} 
              title="Data inicial"
            />
            <span className="text-muted-foreground">até</span>
            <Input 
              type="date" 
              className="w-[140px]" 
              value={filters.createdTo ? filters.createdTo.split("T")[0] : ""} 
              onChange={(e) => handleDateChange('createdTo', e.target.value)} 
              title="Data final"
            />
          </div>
        </div>
      </div>

      <div className="p-6">
        <RegistryListTable<Quote>
          columns={columns}
          data={data?.items || []}
          rowKey={(row) => row.id}
          isLoading={isLoading}
          emptyMessage={filters.search || filters.status ? "Nenhum resultado para os filtros." : "Nenhum orçamento cadastrado."}
          pageIndex={data?.pageIndex ?? 0}
          pageSize={data?.pageSize ?? 20}
          pageCount={data?.pageCount ?? 0}
          totalCount={data?.totalCount ?? 0}
          onPaginationChange={handlePaginationChange}
          serverSortKey={filters.sortKey}
          serverSortOrder={filters.sortOrder}
          onSortChange={handleSortChange}
          rowActionsAsMenu={true}
          rowActions={(row) => [
            {
              id: "view",
              label: "Visualizar",
              onClick: () => router.push(`/comercial/orcamentos/${String(row.id)}`),
            },
            {
              id: "edit",
              label: "Editar",
              disabled: () => !["DRAFT", "OPEN"].includes(String(row.effectiveStatus)),
              onClick: () => router.push(`/comercial/orcamentos/${String(row.id)}/editar`),
            },
          ]}
        />
      </div>
    </RegistryPageLayout>
  );
}
