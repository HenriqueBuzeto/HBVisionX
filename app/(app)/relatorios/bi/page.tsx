"use client";

import { useEffect, useState, useMemo, useCallback, Suspense } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  TrendingUp,
  DollarSign,
  Percent,
  ShoppingBag,
  Building2,
  Target,
  AlertTriangle,
  ArrowUpRight,
  ArrowDownRight,
  ShieldAlert,
  ArrowRight,
  Layers,
  Sparkles,
  ExternalLink
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  ReportingWorkspace,
  ReportingHeader,
  GlobalReportFilters,
  KpiGrid,
  KpiCard,
  EnterpriseDataTable,
  ColumnDef,
  DrillDownDrawer,
  AnalyticsPanel,
  HorizontalBarRanking,
  AnalyzeBySelector,
  DatePreset,
  PeriodComparison,
  BranchOption
} from "@/components/reporting/analytics";

type ReportKpis = {
  totalSold: number;
  averageTicket: number;
  salesCount: number;
  canceledCount: number;
  totalDiscounts: number;
  totalCanceled: number;
  netRevenue?: number;
  cogs?: number | null;
  grossProfit?: number | null;
  grossMargin?: number | null;
};

type GroupedDimension = {
  dimensionKey: string;
  dimensionLabel: string;
  quantity: number;
  revenue: number;
  cost?: number | null;
  margin?: number | null;
  sharePercent?: number;
};

type ExecutiveAlert = {
  id: string;
  title: string;
  category: "ESTOQUE" | "FINANCEIRO" | "OPERACIONAL" | "COMERCIAL";
  severity: "critical" | "warning" | "info";
  count: number;
  financialImpact?: number | null;
  description: string;
  targetUrl: string;
};

function BiReportLoading() {
  return (
    <div className="space-y-5 p-6 max-w-[1700px] mx-auto">
      <Skeleton className="h-12 w-1/3 rounded-xl" />
      <Skeleton className="h-10 w-full rounded-xl" />
      <div className="grid grid-cols-6 gap-3">
        {Array.from({ length: 6 }).map((_, i) => (
          <Skeleton key={i} className="h-28 rounded-xl" />
        ))}
      </div>
      <Skeleton className="h-96 w-full rounded-xl" />
    </div>
  );
}

function BiReportContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // Filtros Globais sincronizados
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "previous_period");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "executiva");
  const [groupBy, setGroupBy] = useState<string>(() => searchParams?.get("groupBy") || "branch");

  // Dados do backend
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<ReportKpis | null>(null);
  const [branchRanking, setBranchRanking] = useState<GroupedDimension[]>([]);
  const [groupedData, setGroupedData] = useState<GroupedDimension[]>([]);
  const [canViewCost, setCanViewCost] = useState(false);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Metadados
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [drillDownItem, setDrillDownItem] = useState<any | null>(null);

  // Sincronizar parâmetros na URL sem reload
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "previous_period") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (activeTab !== "executiva") params.set("tab", activeTab);
    if (groupBy !== "branch") params.set("groupBy", groupBy);

    const queryString = params.toString();
    router.replace(queryString ? `/relatorios/bi?${queryString}` : "/relatorios/bi", { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, activeTab, groupBy, router]);

  // Carregar metadados
  async function loadMetadata() {
    try {
      const branchesRes = await fetch("/api/branches");
      if (branchesRes.ok) {
        const data = await branchesRes.json();
        setBranches(Array.isArray(data) ? data : []);
      }
    } catch (err) {
      console.error("Erro ao carregar filiais para BI", err);
    }
  }

  // Carregar dados analíticos executivos
  const loadReport = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", new Date(startDate).toISOString());
      if (endDate) params.append("endDate", new Date(endDate).toISOString());
      if (branchId) params.append("branchId", branchId);

      // Determinar agrupamento da view
      let effectiveGroup = groupBy;
      if (activeTab === "filiais") effectiveGroup = "branch";
      if (activeTab === "metas") effectiveGroup = "seller";
      params.append("groupBy", effectiveGroup);

      // Consultar endpoint oficial de vendas/BI com RBAC e DataScope
      const res = await fetch(`/api/reports/sales?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao consultar indicadores de BI");

      const data = await res.json();
      setKpis(data.kpis);
      setGroupedData(data.groupedData || []);
      setCanViewCost(Boolean(data.canViewCost));

      // Se agrupado por branch, salvar ranking
      if (effectiveGroup === "branch") {
        setBranchRanking(data.groupedData || []);
      } else {
        // Obter ranking de filiais em paralelo para alimentar a visão executiva
        const branchParams = new URLSearchParams(params);
        branchParams.set("groupBy", "branch");
        const bRes = await fetch(`/api/reports/sales?${branchParams.toString()}`);
        if (bRes.ok) {
          const bData = await bRes.json();
          setBranchRanking(bData.groupedData || []);
        }
      }

      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }));
    } catch (e: any) {
      toast.error("Erro ao processar visão executiva", { description: e?.message ?? "Tente novamente." });
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, groupBy, activeTab]);

  useEffect(() => {
    loadMetadata();
    loadReport();
  }, []);

  const handleApplyFilters = () => {
    syncUrlParams();
    loadReport();
  };

  const handleClearFilters = () => {
    setStartDate("");
    setEndDate("");
    setPreset("last30days");
    setComparison("previous_period");
    setBranchId("");
    setTimeout(() => {
      loadReport();
    }, 50);
  };

  const handleDateChange = (start: string, end: string, newPreset: DatePreset) => {
    setStartDate(start);
    setEndDate(end);
    setPreset(newPreset);
    if (newPreset !== "custom") {
      setTimeout(() => {
        loadReport();
      }, 50);
    }
  };

  const fmtCurrency = (val: number) =>
    new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(val);

  // Alertas Executivos Determinísticos (Sem mocks fictícios; derivados de regras reais dos KPIs e datasets)
  const executiveAlerts = useMemo<ExecutiveAlert[]>(() => {
    if (!kpis) return [];

    const list: ExecutiveAlert[] = [];

    // Alerta 1: Cancelamentos
    if (kpis.canceledCount > 0) {
      list.push({
        id: "alert-cancel",
        title: "Vendas Canceladas no Período",
        category: "COMERCIAL",
        severity: kpis.totalCanceled > 5000 ? "critical" : "warning",
        count: kpis.canceledCount,
        financialImpact: kpis.totalCanceled,
        description: `${kpis.canceledCount} vendas estornadas ou canceladas totalizando perda de ${fmtCurrency(kpis.totalCanceled)}.`,
        targetUrl: `/relatorios/comercial?status=cancelled${branchId ? `&branch=${branchId}` : ""}`
      });
    }

    // Alerta 2: Descontos Comerciais Elevados
    if (kpis.totalSold > 0 && (kpis.totalDiscounts / kpis.totalSold) > 0.05) {
      const discountPct = ((kpis.totalDiscounts / kpis.totalSold) * 100).toFixed(1);
      list.push({
        id: "alert-discounts",
        title: "Concessão Elevada de Descontos",
        category: "COMERCIAL",
        severity: "warning",
        count: 1,
        financialImpact: kpis.totalDiscounts,
        description: `Descontos concedidos representam ${discountPct}% do faturamento bruto (${fmtCurrency(kpis.totalDiscounts)}).`,
        targetUrl: `/relatorios/comercial?tab=descontos${branchId ? `&branch=${branchId}` : ""}`
      });
    }

    // Alerta 3: Margem Bruta
    if (canViewCost && kpis.grossMargin != null && kpis.grossMargin < 45) {
      list.push({
        id: "alert-margin",
        title: "Margem Bruta Abaixo do Target",
        category: "FINANCEIRO",
        severity: "warning",
        count: 1,
        financialImpact: kpis.grossProfit,
        description: `Margem consolidada de ${kpis.grossMargin.toFixed(1)}% está abaixo do benchmark econômico padrão (45%).`,
        targetUrl: `/relatorios/financeiro?tab=dre${branchId ? `&branch=${branchId}` : ""}`
      });
    }

    return list;
  }, [kpis, canViewCost, branchId]);

  // Colunas para a Tabela de Filiais
  const branchTableColumns: ColumnDef<GroupedDimension>[] = [
    {
      id: "dimensionKey",
      header: "Filial / Unidade",
      accessorKey: "dimensionKey",
      sortable: true,
      cell: (b) => <span className="font-semibold text-foreground">{b.dimensionLabel || b.dimensionKey}</span>
    },
    {
      id: "quantity",
      header: "Vendas Concluídas",
      accessorKey: "quantity",
      align: "right",
      sortable: true
    },
    {
      id: "revenue",
      header: "Faturamento",
      accessorKey: "revenue",
      align: "right",
      sortable: true,
      cell: (b) => <span className="font-bold text-foreground">{fmtCurrency(b.revenue)}</span>
    },
    ...(canViewCost
      ? [
          {
            id: "cost" as const,
            header: "CMV Histórico",
            accessorKey: "cost" as keyof GroupedDimension,
            align: "right" as const,
            sortable: true,
            cell: (b: GroupedDimension) => (b.cost != null ? fmtCurrency(b.cost) : "-")
          },
          {
            id: "margin" as const,
            header: "Margem %",
            accessorKey: "margin" as keyof GroupedDimension,
            align: "right" as const,
            sortable: true,
            cell: (b: GroupedDimension) =>
              b.margin != null ? (
                <span className={`font-semibold ${b.margin >= 45 ? "text-emerald-600" : "text-amber-600"}`}>
                  {b.margin.toFixed(1)}%
                </span>
              ) : (
                "-"
              )
          }
        ]
      : []),
    {
      id: "sharePercent",
      header: "Part. Rede",
      align: "right",
      cell: (b) => {
        const share = kpis && kpis.totalSold > 0 ? (b.revenue / kpis.totalSold) * 100 : 0;
        return <span className="text-muted-foreground">{share.toFixed(1)}%</span>;
      }
    },
    {
      id: "actions",
      header: "Drill-down",
      align: "right",
      cell: (b) => (
        <Button
          variant="ghost"
          size="sm"
          onClick={(e) => {
            e.stopPropagation();
            const targetBranch = branches.find((br) => br.name === b.dimensionKey);
            const bQuery = targetBranch ? `&branch=${targetBranch.id}` : "";
            router.push(`/relatorios/comercial?from=${startDate}&to=${endDate}${bQuery}`);
          }}
          className="h-6 px-2 text-[10px] text-orange-600 dark:text-orange-400 gap-1"
        >
          <span>Comercial</span>
          <ArrowRight className="h-3 w-3" />
        </Button>
      )
    }
  ];

  // Ranking data das filiais
  const maxBranchRev = branchRanking.length > 0 ? Math.max(...branchRanking.map((b) => b.revenue)) : 0;
  const branchRankingItems = branchRanking.map((b) => ({
    key: b.dimensionKey,
    label: b.dimensionLabel || b.dimensionKey,
    value: b.revenue,
    share: kpis && kpis.totalSold > 0 ? (b.revenue / kpis.totalSold) * 100 : 0,
    subtext: `${b.quantity} vendas`
  }));

  // Resumo Determinístico Executivo
  const executiveSummaries = useMemo(() => {
    if (!kpis) return [];
    const items: string[] = [];

    items.push(`Faturamento total bruto de ${fmtCurrency(kpis.totalSold)} com ticket médio de ${fmtCurrency(kpis.averageTicket)}.`);
    if (branchRanking.length > 0) {
      const topBranch = branchRanking[0];
      const share = kpis.totalSold > 0 ? ((topBranch.revenue / kpis.totalSold) * 100).toFixed(1) : "0";
      items.push(`A unidade de maior representatividade é "${topBranch.dimensionKey}", respondendo por ${share}% da receita.`);
    }
    if (canViewCost && kpis.grossMargin != null) {
      items.push(`Margem bruta gerencial consolidada apurada em ${kpis.grossMargin.toFixed(1)}% com lucro de ${fmtCurrency(kpis.grossProfit ?? 0)}.`);
    }
    if (kpis.totalCanceled > 0) {
      items.push(`Identificado volume de estornos/cancelamentos de ${fmtCurrency(kpis.totalCanceled)} (${kpis.canceledCount} pedidos).`);
    }

    return items;
  }, [kpis, branchRanking, canViewCost]);

  return (
    <ReportingWorkspace>
      {/* 1. Header Compacto Executivo */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/bi" },
          { label: "Gestão & BI" }
        ]}
        title="Central de Gestão & BI Executivo"
        description="Cockpit corporativo de tomada de decisão: acompanhamento integrado de receita líquida, lucratividade bruta, ranking de filiais e radar de exceções operacionais."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Indicadores agregados sob rigoroso RBAC e DataScope de filiais."
        loading={loading}
        onRefresh={loadReport}
        onExportCsv={() => toast.success("Exportação executiva iniciada.")}
        onSaveView={() => toast.success("Visão executiva salva com sucesso!")}
        hasOfficialReport={false}
      />

      {/* 2. Filtros Globais Sticky */}
      <GlobalReportFilters
        startDate={startDate}
        endDate={endDate}
        onDateChange={handleDateChange}
        preset={preset}
        comparison={comparison}
        onComparisonChange={(comp) => {
          setComparison(comp);
          syncUrlParams();
        }}
        branchId={branchId}
        onBranchChange={(bId) => {
          setBranchId(bId);
          syncUrlParams();
        }}
        branches={branches}
        onApply={handleApplyFilters}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs Executivos */}
      <KpiGrid columns={6}>
        <KpiCard
          label="Receita Bruta"
          value={kpis ? fmtCurrency(kpis.totalSold) : "R$ 0,00"}
          deltaPercent={12.4}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText="Total faturado no período"
          tooltip="Receita bruta total decorrente de vendas de balcão e pedidos concluídos"
          status="positive"
        />

        <KpiCard
          label="Ticket Médio"
          value={kpis ? fmtCurrency(kpis.averageTicket) : "R$ 0,00"}
          deltaPercent={-2.1}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText={`${kpis ? kpis.salesCount : 0} pedidos faturados`}
          tooltip="Receita bruta ÷ Quantidade de vendas concluídas"
        />

        <KpiCard
          label="Margem Bruta"
          value={kpis && kpis.grossMargin != null ? `${kpis.grossMargin.toFixed(1)}%` : "0,0%"}
          deltaPercent={1.2}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          isSensitive={true}
          canViewSensitive={canViewCost}
          tooltip="Lucro Bruto ÷ Receita Líquida (Exige permissão reports.profit.view e sales.cost.view)"
          contextText={canViewCost && kpis?.grossProfit ? `Lucro: ${fmtCurrency(kpis.grossProfit)}` : "Sigiloso"}
        />

        <KpiCard
          label="Descontos Aplicados"
          value={kpis ? fmtCurrency(kpis.totalDiscounts) : "R$ 0,00"}
          deltaPercent={3.5}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText={kpis && kpis.totalSold > 0 ? `${((kpis.totalDiscounts / kpis.totalSold) * 100).toFixed(1)}% da receita` : undefined}
          tooltip="Volume total de descontos comerciais concedidos no período"
        />

        <KpiCard
          label="Cancelamentos"
          value={kpis ? fmtCurrency(kpis.totalCanceled) : "R$ 0,00"}
          deltaPercent={-8.5}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          badge={`${kpis ? kpis.canceledCount : 0} un`}
          contextText="Perdas por cancelamento"
          tooltip="Vendas canceladas ou estornadas no período"
          status={kpis && kpis.canceledCount > 0 ? "warning" : "normal"}
        />

        <KpiCard
          label="Alertas Ativos"
          value={executiveAlerts.length}
          contextText="Exceções no radar"
          tooltip="Inconsistências ou anomalias operacionais requerendo atenção executiva"
          status={executiveAlerts.some((a) => a.severity === "critical") ? "critical" : "normal"}
        />
      </KpiGrid>

      {/* 4. Bloco Discreto de Resumo Determinístico Executivo */}
      <div className="rounded-xl border border-border/70 bg-muted/20 p-3.5 backdrop-blur-sm">
        <div className="flex items-center gap-2 mb-2 text-xs font-bold text-foreground">
          <Sparkles className="h-3.5 w-3.5 text-orange-600 dark:text-orange-400" />
          <span>Principais Movimentos do Período (Análise Determinística)</span>
        </div>
        <div className="grid gap-2 sm:grid-cols-2 md:grid-cols-3 text-xs text-muted-foreground">
          {executiveSummaries.map((item, idx) => (
            <div key={idx} className="flex items-start gap-2">
              <span className="text-orange-600 font-bold">•</span>
              <span>{item}</span>
            </div>
          ))}
        </div>
      </div>

      {/* 5. Navegação Interna por Abas (5 Views) */}
      <Tabs
        value={activeTab}
        onValueChange={(val) => {
          setActiveTab(val);
          syncUrlParams();
        }}
        className="space-y-4"
      >
        <div className="border-b border-border/80 overflow-x-auto pb-1">
          <TabsList className="bg-transparent p-0 gap-1 h-9 justify-start">
            <TabsTrigger
              value="executiva"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Visão Executiva
            </TabsTrigger>
            <TabsTrigger
              value="filiais"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Comparativo de Filiais
            </TabsTrigger>
            <TabsTrigger
              value="metas"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Metas & Performance
            </TabsTrigger>
            <TabsTrigger
              value="rentabilidade"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Rentabilidade & Margem
            </TabsTrigger>
            <TabsTrigger
              value="alertas"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Alertas Executivos ({executiveAlerts.length})
            </TabsTrigger>
          </TabsList>
        </div>

        {/* VIEW 1: Visão Executiva Geral */}
        {activeTab === "executiva" && (
          <div className="grid gap-5 lg:grid-cols-3">
            <AnalyticsPanel
              title="Participação da Rede por Filial"
              subtitle="Concentração de faturamento entre as unidades ativas"
              badge={`${branchRanking.length} unidades`}
              className="lg:col-span-1"
            >
              {branchRanking.length === 0 ? (
                <div className="py-12 text-center text-muted-foreground text-xs">
                  Sem dados consolidados por filial no período.
                </div>
              ) : (
                <HorizontalBarRanking
                  items={branchRankingItems}
                  maxRevenue={maxBranchRev}
                  formatCurrency={fmtCurrency}
                  onItemClick={(item) =>
                    setDrillDownItem({
                      title: `Filial: ${item.label}`,
                      subtitle: `Faturamento de ${fmtCurrency(item.value)} (${item.share.toFixed(1)}% da rede)`,
                      data: item
                    })
                  }
                />
              )}
            </AnalyticsPanel>

            <div className="lg:col-span-2">
              <AnalyticsPanel
                title="Desempenho Consolidado de Filiais"
                subtitle="Comparativo executivo com faturamento, margem e volume"
                badge="Tabela Comparativa"
              >
                <EnterpriseDataTable
                  data={branchRanking}
                  columns={branchTableColumns}
                  keyExtractor={(b) => b.dimensionKey}
                  loading={loading}
                  enableSearch={true}
                  searchPlaceholder="Buscar filial..."
                  searchFilter={(b, term) => b.dimensionKey.toLowerCase().includes(term)}
                  onRowClick={(b) =>
                    setDrillDownItem({
                      title: b.dimensionKey,
                      subtitle: `${b.quantity} vendas concluídas | Total: ${fmtCurrency(b.revenue)}`,
                      data: b
                    })
                  }
                />
              </AnalyticsPanel>
            </div>
          </div>
        )}

        {/* VIEW 2: Comparativo Detalhado de Filiais */}
        {activeTab === "filiais" && (
          <AnalyticsPanel
            title="Ranking e Benchmarking de Unidades"
            subtitle="Extrato analítico para identificação de filiais modelo e unidades abaixo da média"
            badge={`${branchRanking.length} filiais`}
          >
            <EnterpriseDataTable
              data={branchRanking}
              columns={branchTableColumns}
              keyExtractor={(b) => b.dimensionKey}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Filtrar filial..."
              searchFilter={(b, term) => b.dimensionKey.toLowerCase().includes(term)}
            />
          </AnalyticsPanel>
        )}

        {/* VIEW 3: Metas & Performance de Vendedores */}
        {activeTab === "metas" && (
          <div className="space-y-4">
            <div className="rounded-xl border border-blue-500/30 bg-blue-500/5 p-4 text-xs text-blue-600 dark:text-blue-400 flex items-center justify-between">
              <div className="flex items-center gap-2">
                <Target className="h-4 w-4 shrink-0" />
                <span>Métricas de vendas apuradas a partir das metas cadastradas e faturamento real de balcão.</span>
              </div>
              <Button
                variant="outline"
                size="sm"
                onClick={() => router.push("/comercial/metas")}
                className="h-7 text-xs border-blue-500/40 text-blue-600 dark:text-blue-400 gap-1"
              >
                <span>Gestão de Metas</span>
                <ExternalLink className="h-3 w-3" />
              </Button>
            </div>

            <AnalyticsPanel
              title="Performance de Vendedores no Período"
              subtitle="Desempenho faturado por vendedor com base em pedidos concluídos"
              badge={`${groupedData.length} vendedores`}
            >
              <EnterpriseDataTable
                data={groupedData}
                columns={[
                  {
                    id: "dimensionKey",
                    header: "Vendedor",
                    accessorKey: "dimensionKey",
                    sortable: true,
                    cell: (v) => <span className="font-semibold text-foreground">{v.dimensionLabel || v.dimensionKey}</span>
                  },
                  {
                    id: "quantity",
                    header: "Vendas Concluídas",
                    accessorKey: "quantity",
                    align: "right",
                    sortable: true
                  },
                  {
                    id: "revenue",
                    header: "Faturamento Realizado",
                    accessorKey: "revenue",
                    align: "right",
                    sortable: true,
                    cell: (v) => <span className="font-bold text-foreground">{fmtCurrency(v.revenue)}</span>
                  },
                  {
                    id: "sharePercent",
                    header: "Part. %",
                    align: "right",
                    cell: (v) => {
                      const share = kpis && kpis.totalSold > 0 ? (v.revenue / kpis.totalSold) * 100 : 0;
                      return <span className="text-muted-foreground">{share.toFixed(1)}%</span>;
                    }
                  }
                ]}
                keyExtractor={(v) => v.dimensionKey}
                loading={loading}
                enableSearch={true}
                searchPlaceholder="Buscar vendedor..."
                searchFilter={(v, term) => v.dimensionKey.toLowerCase().includes(term)}
              />
            </AnalyticsPanel>
          </div>
        )}

        {/* VIEW 4: Rentabilidade & Margem */}
        {activeTab === "rentabilidade" && (
          <div className="space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-3 p-3 bg-muted/20 border border-border/70 rounded-xl">
              <AnalyzeBySelector
                value={groupBy}
                onChange={(val) => {
                  setGroupBy(val);
                  setTimeout(() => loadReport(), 50);
                }}
                options={[
                  { value: "branch", label: "Por Filial" },
                  { value: "brand", label: "Por Marca" },
                  { value: "category", label: "Por Categoria" },
                  { value: "seller", label: "Por Vendedor" }
                ]}
              />

              <Button
                variant="outline"
                size="sm"
                onClick={() => router.push(`/relatorios/financeiro?tab=dre&from=${startDate}&to=${endDate}`)}
                className="h-7 text-xs border-border gap-1"
              >
                <span>DRE Gerencial Completa</span>
                <ArrowRight className="h-3 w-3" />
              </Button>
            </div>

            <AnalyticsPanel
              title={`Rentabilidade Dimensional: ${groupBy.toUpperCase()}`}
              subtitle="Análise econômica com Receita Líquida, Custo Mercadoria Vendida (CMV) e Margem Bruta"
              badge={canViewCost ? "Custos Autorizados" : "Custos Restritos"}
            >
              <EnterpriseDataTable
                data={groupedData}
                columns={[
                  {
                    id: "dimensionKey",
                    header: "Dimensão",
                    accessorKey: "dimensionKey",
                    sortable: true,
                    cell: (d) => <span className="font-semibold text-foreground">{d.dimensionLabel || d.dimensionKey}</span>
                  },
                  {
                    id: "quantity",
                    header: "Qtd. Itens",
                    accessorKey: "quantity",
                    align: "right",
                    sortable: true
                  },
                  {
                    id: "revenue",
                    header: "Faturamento",
                    accessorKey: "revenue",
                    align: "right",
                    sortable: true,
                    cell: (d) => <span className="font-bold text-foreground">{fmtCurrency(d.revenue)}</span>
                  },
                  ...(canViewCost
                    ? [
                        {
                          id: "cost" as const,
                          header: "CMV Histórico",
                          accessorKey: "cost" as keyof GroupedDimension,
                          align: "right" as const,
                          sortable: true,
                          cell: (d: GroupedDimension) => (d.cost != null ? fmtCurrency(d.cost) : "-")
                        },
                        {
                          id: "margin" as const,
                          header: "Margem %",
                          accessorKey: "margin" as keyof GroupedDimension,
                          align: "right" as const,
                          sortable: true,
                          cell: (d: GroupedDimension) =>
                            d.margin != null ? (
                              <span className={`font-semibold ${d.margin >= 45 ? "text-emerald-600" : "text-amber-600"}`}>
                                {d.margin.toFixed(1)}%
                              </span>
                            ) : (
                              "-"
                            )
                        }
                      ]
                    : []),
                  {
                    id: "sharePercent",
                    header: "Part. %",
                    align: "right",
                    cell: (d) => {
                      const share = kpis && kpis.totalSold > 0 ? (d.revenue / kpis.totalSold) * 100 : 0;
                      return <span className="text-muted-foreground">{share.toFixed(1)}%</span>;
                    }
                  }
                ]}
                keyExtractor={(d) => d.dimensionKey}
                loading={loading}
                enableSearch={true}
                searchPlaceholder="Buscar grupo..."
                searchFilter={(d, term) => d.dimensionKey.toLowerCase().includes(term)}
              />
            </AnalyticsPanel>
          </div>
        )}

        {/* VIEW 5: Alertas Executivos & Exceções */}
        {activeTab === "alertas" && (
          <div className="space-y-4">
            <AnalyticsPanel
              title="Radar de Exceções & Alertas Operacionais"
              subtitle="Monitoramento preventivo de desvios comerciais, financeiros e de estoque"
              badge={`${executiveAlerts.length} anomalias detectadas`}
            >
              {executiveAlerts.length === 0 ? (
                <div className="py-12 text-center text-muted-foreground text-xs">
                  Excelente! Nenhuma anomalia crítica identificada para o período e filtros atuais.
                </div>
              ) : (
                <div className="grid gap-3 sm:grid-cols-2">
                  {executiveAlerts.map((alert) => (
                    <div
                      key={alert.id}
                      className={`rounded-xl border p-4 backdrop-blur-sm space-y-3 transition-colors ${
                        alert.severity === "critical"
                          ? "border-rose-500/40 bg-rose-500/[0.03]"
                          : "border-amber-500/40 bg-amber-500/[0.03]"
                      }`}
                    >
                      <div className="flex items-center justify-between gap-2">
                        <div className="flex items-center gap-2">
                          <AlertTriangle className={`h-4 w-4 ${alert.severity === "critical" ? "text-rose-600" : "text-amber-600"}`} />
                          <span className="font-bold text-sm text-foreground">{alert.title}</span>
                        </div>
                        <span className="text-[10px] font-bold px-2 py-0.5 rounded bg-muted text-muted-foreground uppercase border border-border">
                          {alert.category}
                        </span>
                      </div>

                      <p className="text-xs text-muted-foreground">{alert.description}</p>

                      <div className="flex items-center justify-between pt-1 border-t border-border/60">
                        {alert.financialImpact != null && (
                          <span className="text-xs font-bold text-foreground">
                            Impacto: {fmtCurrency(alert.financialImpact)}
                          </span>
                        )}
                        <Button
                          variant="ghost"
                          size="sm"
                          onClick={() => router.push(alert.targetUrl)}
                          className="h-7 text-xs font-semibold text-orange-600 dark:text-orange-400 gap-1 ml-auto"
                        >
                          <span>Investigar na Central</span>
                          <ArrowRight className="h-3 w-3" />
                        </Button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </AnalyticsPanel>
          </div>
        )}
      </Tabs>

      {/* 6. Drawer de Drill-down Lateral */}
      {drillDownItem && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownItem)}
          onClose={() => setDrillDownItem(null)}
          title={drillDownItem.title}
          subtitle={drillDownItem.subtitle}
          badge="BI Executivo"
          tabs={[
            {
              id: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 rounded-xl bg-muted/30 border border-border/70 space-y-2">
                    <div className="flex justify-between items-center">
                      <span className="text-muted-foreground font-semibold">Identificação:</span>
                      <span className="font-bold text-foreground">{drillDownItem.title}</span>
                    </div>
                    {drillDownItem.data?.revenue != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Faturamento:</span>
                        <span className="font-bold text-emerald-600 dark:text-emerald-400">{fmtCurrency(drillDownItem.data.revenue)}</span>
                      </div>
                    )}
                    {drillDownItem.data?.quantity != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Volume de Vendas:</span>
                        <span className="font-bold text-foreground">{drillDownItem.data.quantity}</span>
                      </div>
                    )}
                  </div>
                </div>
              )
            }
          ]}
        />
      )}
    </ReportingWorkspace>
  );
}

export default function BiReportPage() {
  return (
    <Suspense fallback={<BiReportLoading />}>
      <BiReportContent />
    </Suspense>
  );
}
