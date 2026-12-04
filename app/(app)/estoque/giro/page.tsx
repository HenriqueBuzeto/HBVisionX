"use client";

import { useState, useMemo } from "react";
import { 
  Search, 
  RefreshCcw, 
  Filter, 
  Eye, 
  TrendingUp, 
  BarChart3, 
  Layers,
  ChevronRight,
  ShieldCheck,
  Calendar,
  Building2,
  DollarSign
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
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useStockTurnover, TurnoverItem } from "@/hooks/useStockTurnover";
import { TurnoverDetailDrawer } from "./_components/TurnoverDetailDrawer";

export default function EstoqueGiroPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [periodDays, setPeriodDays] = useState<number>(30);
  const [abcClassFilter, setAbcClassFilter] = useState("ALL");
  const [abcCriterion, setAbcCriterion] = useState("REVENUE");
  const [activeTab, setActiveTab] = useState("general");
  const [selectedBranchId, setSelectedBranchId] = useState<string | undefined>(undefined);

  // Drawer de diagnóstico detalhado
  const [detailDrawerOpen, setDetailDrawerOpen] = useState(false);
  const [selectedItem, setSelectedItem] = useState<TurnoverItem | null>(null);

  const {
    items,
    kpis,
    isLoading,
    refetch,
  } = useStockTurnover({
    branchId: selectedBranchId,
    abcClass: abcClassFilter !== "ALL" ? abcClassFilter : undefined,
    abcCriterion: abcCriterion,
    periodDays: periodDays,
    search: search,
    onlyWithStock: false,
  });

  // 6 KPIs Reais de Giro e Curva ABC
  const kpiItems: KpiItem[] = useMemo(() => {
    return [
      {
        id: "giro-medio",
        label: "Giro Médio de Estoque",
        value: `${kpis?.averageTurnoverRatio ?? 0}x`,
        trend: (kpis?.averageTurnoverRatio ?? 0) >= 2 ? "up" : "neutral",
        comparisonLabel: "Ciclo de renovação",
        comparisonValue: `Base ${periodDays} dias`,
      },
      {
        id: "cobertura-media",
        label: "Cobertura Média",
        value: `${kpis?.averageCoverageDays ?? 0} dias`,
        trend: (kpis?.averageCoverageDays ?? 0) <= 60 ? "up" : "down",
        comparisonLabel: "Demanda comercial",
        comparisonValue: "Dias de suprimento",
      },
      {
        id: "capital-proprio",
        label: "Estoque Valorizado",
        value: kpis?.totalValuedStock !== undefined && kpis?.totalValuedStock !== null
          ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(kpis.totalValuedStock)
          : "Sob Sigilo",
        trend: "neutral",
        comparisonLabel: "Patrimônio próprio",
        comparisonValue: "A custo médio",
      },
      {
        id: "cmv-periodo",
        label: `CMV (${periodDays}d)`,
        value: kpis?.totalCogsPeriod !== undefined && kpis?.totalCogsPeriod !== null
          ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(kpis.totalCogsPeriod)
          : "Sob Sigilo",
        trend: "up",
        comparisonLabel: "Custo das vendas",
        comparisonValue: "Snapshots imutáveis",
      },
      {
        id: "classe-a",
        label: "Curva A (80% Faturamento)",
        value: (kpis?.classACount ?? 0).toString(),
        trend: "up",
        comparisonLabel: "Produtos estratégicos",
        comparisonValue: "Alta relevância",
      },
      {
        id: "baixa-rotatividade",
        label: "Sem Giro / Risco Ruptura",
        value: `${kpis?.noSalesCount ?? 0} / ${kpis?.lowCoverageAlertCount ?? 0}`,
        trend: (kpis?.lowCoverageAlertCount ?? 0) > 0 ? "down" : "neutral",
        comparisonLabel: "Sem venda / Estoque baixo",
        comparisonValue: "Requer atenção",
      },
    ];
  }, [kpis, periodDays]);

  // Itens filtrados para as abas
  const filteredTabItems = useMemo(() => {
    if (activeTab === "classA") return items.filter(i => i.abcClass === "A");
    if (activeTab === "coverage") return items.filter(i => i.coverageStatus === "LOW" || i.coverageStatus === "EXCESS");
    return items;
  }, [items, activeTab]);

  const handleOpenDetail = (item: TurnoverItem) => {
    setSelectedItem(item);
    setDetailDrawerOpen(true);
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Giro de Estoque e Curva ABC"
          subtitle="Analise a rotatividade, cobertura e concentração do seu estoque com base em CMV e vendas reais."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Giro de Estoque" },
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
                  value={periodDays.toString()}
                  onValueChange={(val) => {
                    setPeriodDays(parseInt(val, 10));
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[170px] h-10 bg-background">
                    <SelectValue placeholder="Período" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="30">Últimos 30 dias</SelectItem>
                    <SelectItem value="60">Últimos 60 dias</SelectItem>
                    <SelectItem value="90">Últimos 90 dias</SelectItem>
                    <SelectItem value="180">Últimos 180 dias</SelectItem>
                    <SelectItem value="365">Últimos 365 dias</SelectItem>
                  </SelectContent>
                </Select>

                <Select
                  value={abcCriterion}
                  onValueChange={(val) => {
                    setAbcCriterion(val);
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[200px] h-10 bg-background">
                    <SelectValue placeholder="Critério ABC" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="REVENUE">ABC por Faturamento</SelectItem>
                    <SelectItem value="COGS">ABC por CMV Real</SelectItem>
                    <SelectItem value="QUANTITY">ABC por Quantidade</SelectItem>
                  </SelectContent>
                </Select>

                <Select
                  value={abcClassFilter}
                  onValueChange={(val) => {
                    setAbcClassFilter(val);
                    setPage(1);
                  }}
                >
                  <SelectTrigger className="w-full sm:w-[170px] h-10 bg-background">
                    <SelectValue placeholder="Classe ABC" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ALL">Todas as Classes</SelectItem>
                    <SelectItem value="A">Curva A (80%)</SelectItem>
                    <SelectItem value="B">Curva B (15%)</SelectItem>
                    <SelectItem value="C">Curva C (5%)</SelectItem>
                    <SelectItem value="SEM_GIRO">Sem Vendas</SelectItem>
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

          {/* ABAS OPERACIONAIS */}
          <Tabs value={activeTab} onValueChange={setActiveTab} className="w-full">
            <TabsList className="bg-card border border-border/60">
              <TabsTrigger value="general" className="text-xs">
                Visão Geral ({items.length})
              </TabsTrigger>
              <TabsTrigger value="classA" className="text-xs">
                Curva A Estratégica ({items.filter(i => i.abcClass === "A").length})
              </TabsTrigger>
              <TabsTrigger value="coverage" className="text-xs">
                Alertas de Cobertura ({items.filter(i => i.coverageStatus === "LOW" || i.coverageStatus === "EXCESS").length})
              </TabsTrigger>
            </TabsList>
          </Tabs>
        </div>
      }
    >
      <div className="min-h-[450px]">
        <RegistryListTable
          rowKey={(row: TurnoverItem) => `${row.productId}-${row.branchId}`}
          columns={[
            {
              key: "product",
              label: "Produto",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col max-w-[280px]">
                  <span className="font-semibold text-foreground text-sm truncate" title={row.productName}>
                    {row.productName}
                  </span>
                  <div className="flex items-center gap-1.5 text-xs text-muted-foreground mt-0.5">
                    <span className="font-mono bg-muted/60 px-1.5 py-0.2 rounded text-[11px]">
                      {row.sku || "S/ SKU"}
                    </span>
                    {row.brandName && (
                      <span className="truncate max-w-[120px]">· {row.brandName}</span>
                    )}
                  </div>
                </div>
              ),
            },
            {
              key: "branch",
              label: "Filial",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                  <Building2 className="h-3.5 w-3.5" />
                  <span className="font-medium text-foreground">{row.branchName}</span>
                </div>
              ),
            },
            {
              key: "stock",
              label: "Disponível / Físico",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs font-mono">
                  <span className="font-bold text-foreground">{row.availableQuantity} un disp.</span>
                  <span className="text-[11px] text-muted-foreground">Físico: {row.physicalQuantity} un</span>
                </div>
              ),
            },
            {
              key: "sales",
              label: `Vendas (${periodDays}d)`,
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs font-mono">
                  <span className="font-bold text-emerald-500">{row.quantitySold} un</span>
                  <span className="text-[11px] text-muted-foreground">
                    R$ {row.grossRevenue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>
                </div>
              ),
            },
            {
              key: "cogs",
              label: "CMV Real",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs font-mono">
                  {row.totalCogs !== undefined && row.totalCogs !== null ? (
                    <>
                      <span className="font-bold text-foreground">
                        R$ {row.totalCogs.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </span>
                      <span className="text-[11px] text-muted-foreground">
                        Unit: R$ {(row.unitCost ?? 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </span>
                    </>
                  ) : (
                    <span className="text-muted-foreground italic">•••• Sob sigilo</span>
                  )}
                </div>
              ),
            },
            {
              key: "turnover",
              label: "Giro",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs font-mono">
                  {row.turnoverRatio !== null && row.turnoverRatio !== undefined ? (
                    <span className="font-bold text-primary text-sm">
                      {row.turnoverRatio}x
                    </span>
                  ) : (
                    <span className="text-muted-foreground text-xs">Sem giro</span>
                  )}
                  <span className="text-[10px] text-muted-foreground">no período</span>
                </div>
              ),
            },
            {
              key: "coverage",
              label: "Cobertura",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs">
                  {row.coverageDays !== null && row.coverageDays !== undefined ? (
                    <Badge
                      variant="outline"
                      className={
                        row.coverageStatus === "LOW" || row.coverageStatus === "STOCKOUT"
                          ? "bg-red-500/10 text-red-500 border-red-500/20 font-mono"
                          : row.coverageStatus === "EXCESS"
                          ? "bg-purple-500/10 text-purple-500 border-purple-500/20 font-mono"
                          : "bg-emerald-500/10 text-emerald-500 border-emerald-500/20 font-mono"
                      }
                    >
                      {row.coverageDays} dias
                    </Badge>
                  ) : (
                    <span className="text-muted-foreground text-xs italic">Sem demanda</span>
                  )}
                </div>
              ),
            },
            {
              key: "abc",
              label: "Classe ABC",
              sortable: true,
              render: (row: TurnoverItem) => (
                <div className="flex flex-col text-xs">
                  <Badge
                    variant="outline"
                    className={
                      row.abcClass === "A"
                        ? "bg-emerald-500/10 text-emerald-500 border-emerald-500/20 font-bold"
                        : row.abcClass === "B"
                        ? "bg-amber-500/10 text-amber-500 border-amber-500/20 font-semibold"
                        : row.abcClass === "C"
                        ? "bg-blue-500/10 text-blue-500 border-blue-500/20 font-medium"
                        : "bg-muted text-muted-foreground border-border"
                    }
                  >
                    Curva {row.abcClass}
                  </Badge>
                  <span className="text-[10px] text-muted-foreground font-mono mt-0.5">
                    {row.cumulativeSharePercentage}% acum.
                  </span>
                </div>
              ),
            },
            {
              key: "actions",
              label: "Ações",
              render: (row: TurnoverItem) => (
                <div className="flex items-center justify-end gap-1">
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2 text-xs hover:bg-muted"
                    onClick={() => handleOpenDetail(row)}
                  >
                    <Eye className="h-3.5 w-3.5 mr-1" />
                    Diagnóstico
                  </Button>
                </div>
              ),
            },
          ]}
          data={filteredTabItems}
          isLoading={isLoading}
          totalCount={filteredTabItems.length}
          pageIndex={page}
          pageSize={20}
          onPaginationChange={setPage}
          emptyMessage="Nenhum produto encontrado com os filtros aplicados."
        />
      </div>

      {/* DRAWER DE DIAGNÓSTICO DETALHADO */}
      <TurnoverDetailDrawer
        open={detailDrawerOpen}
        onOpenChange={setDetailDrawerOpen}
        item={selectedItem}
        periodDays={periodDays}
        abcCriterion={abcCriterion}
      />
    </RegistryPageLayout>
  );
}
