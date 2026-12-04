"use client";

import { useState, useMemo } from "react";
import { 
  Search, 
  RefreshCcw, 
  ArrowRightLeft, 
  Filter, 
  Eye, 
  Clock, 
  AlertTriangle,
  Package,
  Layers,
  ChevronRight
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
  useDeadStock, 
  DeadStockItem, 
  RedistributionOpportunity 
} from "@/hooks/useDeadStock";
import { DeadStockDetailDrawer } from "./_components/DeadStockDetailDrawer";
import { RedistributionModal } from "./_components/RedistributionModal";

export default function EstoqueParadosPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [ageRangeFilter, setAgeRangeFilter] = useState("ALL");
  const [situationFilter, setSituationFilter] = useState("ALL");
  const [selectedBranchId, setSelectedBranchId] = useState<string | undefined>(undefined);

  // Gavetas e Modais
  const [detailDrawerOpen, setDetailDrawerOpen] = useState(false);
  const [redistributionModalOpen, setRedistributionModalOpen] = useState(false);
  const [selectedItem, setSelectedItem] = useState<DeadStockItem | null>(null);
  const [selectedOpportunity, setSelectedOpportunity] = useState<RedistributionOpportunity | null>(null);

  const {
    items,
    kpis,
    isLoading,
    refetch,
    redistribute,
  } = useDeadStock({
    branchId: selectedBranchId,
    ageRange: ageRangeFilter,
    situation: situationFilter,
    search: search,
    onlyWithStock: true,
  });

  // 6 KPIs Reais de Produtos Parados
  const kpiItems: KpiItem[] = useMemo(() => {
    return [
      {
        id: "no-sales-90",
        label: "Sem Venda (> 90 dias)",
        value: (kpis?.totalWithoutSales90Days ?? 0).toString(),
        trend: "down",
        comparisonLabel: "Baixo giro",
        comparisonValue: "Aguardando ação comercial",
      },
      {
        id: "never-sold",
        label: "Nunca Vendidos",
        value: (kpis?.totalNeverSold ?? 0).toString(),
        trend: "neutral",
        comparisonLabel: "Sem histórico",
        comparisonValue: "Desde a entrada física",
      },
      {
        id: "over-180",
        label: "Encalhados (> 180 dias)",
        value: (kpis?.totalOver180Days ?? 0).toString(),
        trend: "down",
        comparisonLabel: "Risco de obsolescência",
        comparisonValue: "Candidatos a queima/devolução",
      },
      {
        id: "capital-tied-up",
        label: "Capital Imobilizado",
        value: kpis?.totalCapitalTiedUp !== undefined && kpis?.totalCapitalTiedUp !== null
          ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(kpis.totalCapitalTiedUp)
          : "Sob Sigilo",
        trend: "neutral",
        comparisonLabel: "Valor de Custo",
        comparisonValue: "Estoque parado",
      },
      {
        id: "excess-products",
        label: "Produtos com Excesso",
        value: (kpis?.totalExcessProducts ?? 0).toString(),
        trend: "neutral",
        comparisonLabel: "Acima do máximo",
        comparisonValue: "Sobras para remanejamento",
      },
      {
        id: "redist-opportunities",
        label: "Oportunidades de Remanejamento",
        value: (kpis?.totalRedistributionOpportunities ?? 0).toString(),
        trend: "up",
        comparisonLabel: "Demanda na rede",
        comparisonValue: "Filiais com falta de estoque",
      },
    ];
  }, [kpis]);

  const handleOpenDetail = (item: DeadStockItem) => {
    setSelectedItem(item);
    setDetailDrawerOpen(true);
  };

  const handleOpenRedistribute = (item: DeadStockItem, opp: RedistributionOpportunity) => {
    setSelectedItem(item);
    setSelectedOpportunity(opp);
    setDetailDrawerOpen(false);
    setRedistributionModalOpen(true);
  };

  const paginatedData = useMemo(() => {
    const start = (page - 1) * 20;
    return items.slice(start, start + 20);
  }, [items, page]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Produtos Parados"
          subtitle="Identifique mercadorias com baixa rotatividade e oportunidades de redistribuição."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Produtos Parados" },
          ]}
          actions={
            <Button
              variant="outline"
              className="h-10 border-border/60 shadow-sm"
              onClick={() => refetch()}
            >
              <RefreshCcw className={`mr-2 h-4 w-4 ${isLoading ? "animate-spin" : ""}`} />
              Recalcular Indicadores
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
                  value={ageRangeFilter}
                  onValueChange={(val) => {
                    setAgeRangeFilter(val);
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[190px] h-10 bg-background">
                    <SelectValue placeholder="Faixa de Antiguidade" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ALL">Todas as Faixas</SelectItem>
                    <SelectItem value="UP_TO_30">Até 30 dias</SelectItem>
                    <SelectItem value="31_TO_60">31 a 60 dias</SelectItem>
                    <SelectItem value="61_TO_90">61 a 90 dias</SelectItem>
                    <SelectItem value="91_TO_180">91 a 180 dias</SelectItem>
                    <SelectItem value="OVER_180">Mais de 180 dias</SelectItem>
                  </SelectContent>
                </Select>

                <Select
                  value={situationFilter}
                  onValueChange={(val) => {
                    setSituationFilter(val);
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[210px] h-10 bg-background">
                    <SelectValue placeholder="Situação Comercial" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ALL">Todas as Situações</SelectItem>
                    <SelectItem value="NEVER_SOLD">Nunca Vendidos</SelectItem>
                    <SelectItem value="NO_SALES">Sem Venda (90–179d)</SelectItem>
                    <SelectItem value="DEAD_STOCK">Encalhado (&gt; 180d)</SelectItem>
                    <SelectItem value="SLOW_MOVING">Baixa Rotatividade</SelectItem>
                    <SelectItem value="EXCESS_COVERAGE">Excesso de Cobertura</SelectItem>
                    <SelectItem value="RECENT_NO_HISTORY">Recente (&lt; 30d)</SelectItem>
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
          rowKey={(row: DeadStockItem) => `${row.productId}-${row.branchId}`}
          columns={[
            {
              key: "product",
              label: "Produto",
              sortable: true,
              render: (row: DeadStockItem) => (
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
              render: (row: DeadStockItem) => (
                <span className="text-xs font-medium text-muted-foreground">
                  {row.branchName}
                </span>
              ),
            },
            {
              key: "available",
              label: "Disponível",
              sortable: true,
              render: (row: DeadStockItem) => (
                <div className="flex flex-col">
                  <span className="font-semibold text-foreground">
                    {row.availableQuantity} un
                  </span>
                  {row.currentPhysical !== row.availableQuantity && (
                    <span className="text-[10px] text-muted-foreground">
                      Físico: {row.currentPhysical} un
                    </span>
                  )}
                </div>
              ),
            },
            {
              key: "lastSale",
              label: "Última Venda",
              render: (row: DeadStockItem) => (
                <span className="text-xs text-muted-foreground">
                  {row.lastSaleAt ? new Date(row.lastSaleAt).toLocaleDateString("pt-BR") : "Nunca"}
                </span>
              ),
            },
            {
              key: "daysWithoutSale",
              label: "Dias sem Venda",
              render: (row: DeadStockItem) => {
                if (row.neverSold) {
                  return <Badge variant="outline" className="text-purple-600 border-purple-500/20 text-xs">Nunca Vendido</Badge>;
                }
                const days = row.daysSinceLastSale ?? 0;
                return (
                  <Badge
                    variant="outline"
                    className={
                      days >= 180
                        ? "bg-red-500/10 text-red-500 border-red-500/20"
                        : days >= 90
                        ? "bg-amber-500/10 text-amber-500 border-amber-500/20"
                        : "text-muted-foreground"
                    }
                  >
                    {days} dias
                  </Badge>
                );
              },
            },
            {
              key: "ageRange",
              label: "Antiguidade",
              render: (row: DeadStockItem) => (
                <div className="flex flex-col">
                  <span className="text-xs font-mono">{row.daysInInventory} dias em loja</span>
                  <span className="text-[10px] text-muted-foreground">
                    Desde {row.firstReceivedAt ? new Date(row.firstReceivedAt).toLocaleDateString("pt-BR") : "N/D"}
                  </span>
                </div>
              ),
            },
            {
              key: "totalCost",
              label: "Valor Estoque",
              render: (row: DeadStockItem) => {
                if (row.totalCost === undefined || row.totalCost === null) {
                  return <span className="text-xs text-muted-foreground italic">Restrito</span>;
                }
                return (
                  <span className="text-xs font-semibold text-foreground">
                    {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(row.totalCost)}
                  </span>
                );
              },
            },
            {
              key: "situation",
              label: "Situação",
              render: (row: DeadStockItem) => (
                <Badge
                  variant="outline"
                  className={
                    row.situation === "DEAD_STOCK"
                      ? "bg-red-500/10 text-red-500 border-red-500/20"
                      : row.situation === "NO_SALES" || row.situation === "NEVER_SOLD"
                      ? "bg-amber-500/10 text-amber-500 border-amber-500/20"
                      : "text-muted-foreground"
                  }
                >
                  {row.situationLabel}
                </Badge>
              ),
            },
            {
              key: "actions",
              label: "Ações",
              render: (row: DeadStockItem) => (
                <div className="flex items-center gap-1.5">
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2"
                    title="Ver Diagnóstico de Antiguidade"
                    onClick={() => handleOpenDetail(row)}
                  >
                    <Eye className="h-4 w-4" />
                  </Button>
                  {row.redistributionOpportunities.length > 0 && (
                    <Button
                      variant="default"
                      size="sm"
                      className="h-8 px-2.5 text-xs bg-primary"
                      onClick={() => handleOpenRedistribute(row, row.redistributionOpportunities[0])}
                    >
                      <ArrowRightLeft className="h-3 w-3 mr-1" />
                      Remanejar ({row.redistributionOpportunities.length})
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
              : "Nenhum produto com baixa rotatividade identificado nos parâmetros selecionados."
          }
          isLoading={isLoading}
          pageIndex={page}
          pageSize={20}
          totalCount={items.length}
          onPaginationChange={setPage}
        />
      </div>

      {/* DRAWER DE DIAGNÓSTICO */}
      <DeadStockDetailDrawer
        open={detailDrawerOpen}
        onOpenChange={setDetailDrawerOpen}
        item={selectedItem}
        onRedistribute={handleOpenRedistribute}
      />

      {/* MODAL DE REMANEJAMENTO */}
      <RedistributionModal
        open={redistributionModalOpen}
        onOpenChange={setRedistributionModalOpen}
        item={selectedItem}
        opportunity={selectedOpportunity}
        onConfirm={redistribute}
      />
    </RegistryPageLayout>
  );
}
