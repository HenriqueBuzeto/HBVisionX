"use client";

import { useState, useMemo } from "react";
import { 
  Search, 
  RefreshCcw, 
  ShoppingCart, 
  ArrowRightLeft, 
  Settings2, 
  Filter, 
  Eye, 
  Building2,
  SlidersHorizontal,
  ChevronRight,
  TrendingDown,
  AlertTriangle,
  Package,
  CheckCircle2,
  Info
} from "lucide-react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { 
  useStockReplenishment, 
  ReplenishmentItem 
} from "@/hooks/useStockReplenishment";
import { ReplenishmentConfigModal } from "./_components/ReplenishmentConfigModal";
import { ReplenishmentDetailDrawer } from "./_components/ReplenishmentDetailDrawer";
import { ReplenishmentActionModal } from "./_components/ReplenishmentActionModal";

export default function EstoqueMinimoPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [selectedBranchId, setSelectedBranchId] = useState<string | undefined>(undefined);

  // Modais e gavetas
  const [configModalOpen, setConfigModalOpen] = useState(false);
  const [detailDrawerOpen, setDetailDrawerOpen] = useState(false);
  const [actionModalOpen, setActionModalOpen] = useState(false);
  const [selectedItem, setSelectedItem] = useState<ReplenishmentItem | null>(null);

  const {
    items,
    kpis,
    isLoading,
    refetch,
    upsertPolicy,
    approveSuggestion,
    ignoreSuggestion,
  } = useStockReplenishment({
    branchId: selectedBranchId,
    stockStatus: statusFilter,
    search: search,
  });

  // KPIs Enterprise
  const kpiItems: KpiItem[] = useMemo(() => {
    return [
      {
        id: "below-min",
        label: "Abaixo do Mínimo",
        value: (kpis?.totalBelowMinimum ?? 0).toString(),
        trend: "down",
        comparisonLabel: "Ruptura iminente",
        comparisonValue: "Necessitam reposição",
      },
      {
        id: "stockout",
        label: "Em Ruptura Real",
        value: (kpis?.totalStockout ?? 0).toString(),
        trend: "down",
        comparisonLabel: "Estoque zerado",
        comparisonValue: "Perda imediata de venda",
      },
      {
        id: "buy-suggestions",
        label: "Sugestões de Compra",
        value: (kpis?.totalBuySuggestions ?? 0).toString(),
        trend: "neutral",
        comparisonLabel: "Ordens prontas",
        comparisonValue: "Com fornecedores homologados",
      },
      {
        id: "transfer-suggestions",
        label: "Sugestões de Abastecimento",
        value: (kpis?.totalTransferSuggestions ?? 0).toString(),
        trend: "up",
        comparisonLabel: "Sobra na rede",
        comparisonValue: "Entre filiais da mesma PJ",
      },
      {
        id: "excess",
        label: "Estoque em Excesso",
        value: (kpis?.totalExcess ?? 0).toString(),
        trend: "neutral",
        comparisonLabel: "Acima do máximo",
        comparisonValue: "Capital imobilizado",
      },
      {
        id: "no-policy",
        label: "Sem Política Definida",
        value: (kpis?.totalNoPolicy ?? 0).toString(),
        trend: "neutral",
        comparisonLabel: "Aguardando setup",
        comparisonValue: "Regras manuais/min-max",
      },
    ];
  }, [kpis]);

  const handleOpenConfig = (item: ReplenishmentItem) => {
    setSelectedItem(item);
    setConfigModalOpen(true);
  };

  const handleOpenDetail = (item: ReplenishmentItem) => {
    setSelectedItem(item);
    setDetailDrawerOpen(true);
  };

  const handleOpenAction = (item: ReplenishmentItem) => {
    setSelectedItem(item);
    setActionModalOpen(true);
  };

  const paginatedData = useMemo(() => {
    const start = (page - 1) * 20;
    return items.slice(start, start + 20);
  }, [items, page]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Estoque Mínimo"
          subtitle="Controle níveis de reposição e evite rupturas de estoque."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Estoque Mínimo" },
          ]}
          actions={
            <Button
              className="bg-primary hover:bg-primary/90 h-10 text-primary-foreground shadow-sm transition-all"
              onClick={() => {
                if (items.length > 0) handleOpenConfig(items[0]);
              }}
            >
              <Settings2 className="mr-2 h-4 w-4" />
              Configurar Reposição
            </Button>
          }
        />
      }
      statusCard={
        <div className="space-y-4">
          {/* BARRA DE FILTROS E PESQUISA */}
          <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm">
            <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
              <div className="flex flex-1 flex-col sm:flex-row items-center gap-3">
                <div className="relative w-full sm:max-w-md">
                  <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                  <Input
                    placeholder="Pesquisar por produto, código ou SKU..."
                    value={search}
                    onChange={(e) => {
                      setSearch(e.target.value);
                      setPage(1);
                    }}
                    className="pl-9 bg-background h-10"
                  />
                </div>

                <Select
                  value={statusFilter}
                  onValueChange={(val) => {
                    setStatusFilter(val);
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[220px] h-10 bg-background">
                    <SelectValue placeholder="Filtrar por Status" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ALL">Todos os Níveis</SelectItem>
                    <SelectItem value="STOCKOUT">Em Ruptura (Zerado)</SelectItem>
                    <SelectItem value="BELOW_MINIMUM">Abaixo do Mínimo</SelectItem>
                    <SelectItem value="NORMAL">Estoque Regular</SelectItem>
                    <SelectItem value="EXCESS">Excesso de Estoque</SelectItem>
                    <SelectItem value="NO_POLICY">Sem Política</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  className="h-10"
                  onClick={() => refetch()}
                  disabled={isLoading}
                >
                  <RefreshCcw className={`h-4 w-4 mr-2 ${isLoading ? "animate-spin" : ""}`} />
                  Atualizar
                </Button>
              </div>
            </div>
          </div>

          {/* GRID DE 6 KPIS OFICIAIS */}
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6 gap-3">
            {kpiItems.map((kpi) => (
              <KpiCard key={kpi.id} item={kpi} />
            ))}
          </div>
        </div>
      }
    >
      <div className="min-h-[450px]">
        <RegistryListTable
          rowKey={(row: ReplenishmentItem) => `${row.productId}-${row.branchId}`}
          columns={[
            {
              key: "product",
              label: "Produto",
              sortable: true,
              render: (row: ReplenishmentItem) => (
                <div className="flex flex-col max-w-[280px]">
                  <span className="font-medium text-foreground truncate">{row.productName}</span>
                  <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                    <span>{row.productSku || "S/N"}</span>
                    <span>•</span>
                    <span>{row.brandName || "Geral"}</span>
                  </div>
                </div>
              ),
            },
            {
              key: "branch",
              label: "Filial",
              sortable: true,
              render: (row: ReplenishmentItem) => (
                <span className="text-xs font-medium text-muted-foreground">
                  {row.branchName}
                </span>
              ),
            },
            {
              key: "available",
              label: "Disponível",
              sortable: true,
              render: (row: ReplenishmentItem) => (
                <div className="flex flex-col">
                  <span className={`font-semibold ${row.availableQuantity === 0 ? "text-rose-500" : "text-foreground"}`}>
                    {row.availableQuantity} un
                  </span>
                  {row.currentPhysical !== row.availableQuantity && (
                    <span className="text-[10px] text-muted-foreground">
                      Físico: {row.currentPhysical}
                    </span>
                  )}
                </div>
              ),
            },
            {
              key: "inTransit",
              label: "Em Trânsito",
              render: (row: ReplenishmentItem) => (
                <span className="text-xs text-muted-foreground">
                  {row.inTransitQuantity > 0 ? `+${row.inTransitQuantity} un` : "-"}
                </span>
              ),
            },
            {
              key: "minStock",
              label: "Mínimo",
              render: (row: ReplenishmentItem) => (
                <span className="text-xs font-mono">{row.minimumStock} un</span>
              ),
            },
            {
              key: "maxStock",
              label: "Máximo",
              render: (row: ReplenishmentItem) => (
                <span className="text-xs font-mono">{row.maximumStock > 0 ? `${row.maximumStock} un` : "-"}</span>
              ),
            },
            {
              key: "reorderPoint",
              label: "Ponto de Pedido",
              render: (row: ReplenishmentItem) => (
                <span className="text-xs font-mono text-muted-foreground">
                  {row.reorderPoint > 0 ? `${row.reorderPoint} un` : "-"}
                </span>
              ),
            },
            {
              key: "suggestion",
              label: "Sugestão",
              render: (row: ReplenishmentItem) => {
                if (row.suggestedQuantity <= 0) {
                  return <span className="text-xs text-muted-foreground">-</span>;
                }
                return (
                  <div className="flex items-center gap-1.5">
                    {row.suggestionType === "TRANSFER" ? (
                      <Badge variant="outline" className="border-blue-500/40 text-blue-600 dark:text-blue-400 bg-blue-500/10">
                        <ArrowRightLeft className="h-3 w-3 mr-1" />
                        +{row.suggestedQuantity} (Abastecer)
                      </Badge>
                    ) : (
                      <Badge variant="outline" className="border-emerald-500/40 text-emerald-600 dark:text-emerald-400 bg-emerald-500/10">
                        <ShoppingCart className="h-3 w-3 mr-1" />
                        +{row.suggestedQuantity} (Comprar)
                      </Badge>
                    )}
                  </div>
                );
              },
            },
            {
              key: "status",
              label: "Status",
              render: (row: ReplenishmentItem) => {
                switch (row.stockStatus) {
                  case "STOCKOUT":
                    return <Badge variant="destructive" className="bg-red-500/10 text-red-500 border-red-500/20">Ruptura</Badge>;
                  case "BELOW_MINIMUM":
                    return <Badge variant="secondary" className="bg-amber-500/10 text-amber-500 border-amber-500/20">Abaixo Mínimo</Badge>;
                  case "EXCESS":
                    return <Badge variant="outline" className="text-purple-600 border-purple-500/20">Excesso</Badge>;
                  case "NO_POLICY":
                    return <Badge variant="outline" className="text-muted-foreground">Sem Política</Badge>;
                  default:
                    return <Badge variant="outline" className="text-emerald-600 border-emerald-500/20">Normal</Badge>;
                }
              },
            },
            {
              key: "actions",
              label: "Ações",
              render: (row: ReplenishmentItem) => (
                <div className="flex items-center gap-1">
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2"
                    title="Ver Diagnóstico e Detalhes"
                    onClick={() => handleOpenDetail(row)}
                  >
                    <Eye className="h-4 w-4" />
                  </Button>
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2"
                    title="Configurar Política"
                    onClick={() => handleOpenConfig(row)}
                  >
                    <Settings2 className="h-4 w-4" />
                  </Button>
                  {row.suggestedQuantity > 0 && (
                    <Button
                      variant="default"
                      size="sm"
                      className="h-8 px-2.5 text-xs bg-primary"
                      onClick={() => handleOpenAction(row)}
                    >
                      {row.suggestionType === "TRANSFER" ? "Abastecer" : "Comprar"}
                    </Button>
                  )}
                </div>
              ),
            },
          ]}
          data={paginatedData}
          emptyMessage={
            search
              ? "Nenhum produto atendeu aos critérios de busca informados."
              : "Nenhum produto cadastrado para análise de reposição de estoque."
          }
          isLoading={isLoading}
          pageIndex={page}
          pageSize={20}
          totalCount={items.length}
          onPaginationChange={setPage}
        />
      </div>

      {/* MODAL DE CONFIGURAÇÃO DE POLÍTICA */}
      <ReplenishmentConfigModal
        open={configModalOpen}
        onOpenChange={setConfigModalOpen}
        item={selectedItem}
        onSave={upsertPolicy}
      />

      {/* DRAWER DE DETALHES E DIAGNÓSTICO */}
      <ReplenishmentDetailDrawer
        open={detailDrawerOpen}
        onOpenChange={setDetailDrawerOpen}
        item={selectedItem}
        onConfigurePolicy={(item) => {
          setDetailDrawerOpen(false);
          handleOpenConfig(item);
        }}
        onApproveAction={(item) => {
          setDetailDrawerOpen(false);
          handleOpenAction(item);
        }}
      />

      {/* MODAL DE AÇÃO: COMPRA OU TRANSFERÊNCIA */}
      <ReplenishmentActionModal
        open={actionModalOpen}
        onOpenChange={setActionModalOpen}
        item={selectedItem}
        onApprove={approveSuggestion}
        onIgnore={ignoreSuggestion}
      />
    </RegistryPageLayout>
  );
}
