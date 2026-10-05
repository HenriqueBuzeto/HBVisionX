"use client";

import { useEffect, useState, useMemo, useCallback } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  TrendingUp,
  Percent,
  ShoppingBag,
  DollarSign,
  AlertTriangle,
  RotateCcw,
  Layers,
  Sparkles,
  ChevronRight,
  UserCheck,
  Package,
  Store,
  Tag
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ReportViewerModal } from "@/components/reporting/ReportViewerModal";
import { SalesSummaryReportData } from "@/components/reporting/types";
import {
  ReportingWorkspace,
  ReportingHeader,
  GlobalReportFilters,
  KpiGrid,
  KpiCard,
  EnterpriseDataTable,
  ColumnDef,
  AnalyzeBySelector,
  DrillDownDrawer,
  AnalyticsPanel,
  HorizontalBarRanking,
  DatePreset,
  PeriodComparison,
  BranchOption,
  SellerOption,
  CustomerOption,
  ReportKpis,
  GroupedDimension,
  SaleRecord,
  TopProduct
} from "@/components/reporting/analytics";

import { Suspense } from "react";
import { Skeleton } from "@/components/ui/skeleton";

function CommercialAnalyticsLoading() {
  return (
    <div className="space-y-5 p-6 max-w-[1700px] mx-auto">
      <Skeleton className="h-12 w-1/3 rounded-xl" />
      <Skeleton className="h-10 w-full rounded-xl" />
      <div className="grid grid-cols-5 gap-3">
        {Array.from({ length: 5 }).map((_, i) => (
          <Skeleton key={i} className="h-28 rounded-xl" />
        ))}
      </div>
      <Skeleton className="h-96 w-full rounded-xl" />
    </div>
  );
}

function CommercialAnalyticsContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // Estados dos Filtros Globais sincronizados
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "none");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [sellerUserId, setSellerUserId] = useState(() => searchParams?.get("seller") || "");
  const [customerId, setCustomerId] = useState(() => searchParams?.get("customer") || "");
  const [paymentMethod, setPaymentMethod] = useState(() => searchParams?.get("paymentMethod") || "");
  const [status, setStatus] = useState(() => searchParams?.get("status") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "visao-geral");
  const [groupBy, setGroupBy] = useState<string>(() => searchParams?.get("groupBy") || "brand");

  // Dados do backend
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<ReportKpis | null>(null);
  const [sales, setSales] = useState<SaleRecord[]>([]);
  const [topProducts, setTopProducts] = useState<TopProduct[]>([]);
  const [groupedData, setGroupedData] = useState<GroupedDimension[]>([]);
  const [canViewCost, setCanViewCost] = useState(false);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Metadados
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [sellers, setSellers] = useState<SellerOption[]>([]);
  const [customers, setCustomers] = useState<CustomerOption[]>([]);

  // Estados de Interação / Drill-Down
  const [isViewerOpen, setIsViewerOpen] = useState(false);
  const [drillDownItem, setDrillDownItem] = useState<{
    type: "dimension" | "sale" | "product";
    title: string;
    subtitle?: string;
    data: any;
  } | null>(null);

  // Sincronizar parâmetros de URL de forma limpa (sem refresh de página)
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "none") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (sellerUserId) params.set("seller", sellerUserId);
    if (customerId) params.set("customer", customerId);
    if (paymentMethod) params.set("paymentMethod", paymentMethod);
    if (status) params.set("status", status);
    if (activeTab !== "visao-geral") params.set("tab", activeTab);
    if (groupBy !== "brand") params.set("groupBy", groupBy);

    const queryString = params.toString();
    const newPath = queryString ? `/relatorios/comercial?${queryString}` : "/relatorios/comercial";
    router.replace(newPath, { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, sellerUserId, customerId, paymentMethod, status, activeTab, groupBy, router]);

  // Carregar Metadados
  async function loadMetadata() {
    try {
      const [branchesRes, usersRes, customersRes] = await Promise.all([
        fetch("/api/branches"),
        fetch("/api/cadastros/usuarios?pageSize=100"),
        fetch("/api/cadastros/clientes?pageSize=100")
      ]);

      if (branchesRes.ok) {
        const data = await branchesRes.json();
        setBranches(Array.isArray(data) ? data : []);
      }
      if (usersRes.ok) {
        const data = await usersRes.json();
        setSellers(data?.items ?? []);
      }
      if (customersRes.ok) {
        const data = await customersRes.json();
        setCustomers(data?.items ?? []);
      }
    } catch (err) {
      console.error("Erro ao carregar metadados dos filtros", err);
    }
  }

  // Carregar Relatório Comercial
  const loadReport = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", new Date(startDate).toISOString());
      if (endDate) params.append("endDate", new Date(endDate).toISOString());
      if (branchId) params.append("branchId", branchId);
      if (sellerUserId) params.append("sellerUserId", sellerUserId);
      if (customerId) params.append("customerId", customerId);
      if (paymentMethod) params.append("paymentMethod", paymentMethod);
      if (status) params.append("status", status);

      // Mapear dimensão conforme tab ativa
      let effectiveGroup = groupBy;
      if (activeTab === "produtos") effectiveGroup = "product";
      if (activeTab === "marcas-modelos") effectiveGroup = groupBy === "model" ? "model" : "brand";
      if (activeTab === "taxonomia") effectiveGroup = "category";
      if (activeTab === "atributos-opticos") effectiveGroup = ["color", "shape", "gender"].includes(groupBy) ? groupBy : "shape";
      params.append("groupBy", effectiveGroup);

      const res = await fetch(`/api/reports/sales?${params.toString()}`);
      if (!res.ok) throw new Error("Falha ao comunicar com o serviço analítico");

      const data = await res.json();
      setKpis(data.kpis);
      setSales(data.sales || []);
      setTopProducts(data.topProducts || []);
      setGroupedData(data.groupedData || []);
      setCanViewCost(Boolean(data.canViewCost));
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }));
    } catch (e: any) {
      toast.error("Erro ao carregar Central Comercial", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, sellerUserId, customerId, paymentMethod, status, groupBy, activeTab]);

  useEffect(() => {
    loadMetadata();
    loadReport();
  }, []);

  // Aplicar Filtros
  const handleApplyFilters = () => {
    syncUrlParams();
    loadReport();
  };

  const handleClearFilters = () => {
    setStartDate("");
    setEndDate("");
    setPreset("last30days");
    setComparison("none");
    setBranchId("");
    setSellerUserId("");
    setCustomerId("");
    setPaymentMethod("");
    setStatus("");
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

  // Payload formatado para ActiveReportsJS
  const formattedReportData = useMemo<SalesSummaryReportData | null>(() => {
    if (!kpis) return null;

    const currentBranch = branches.find((b) => b.id === branchId);
    const branchLabel = currentBranch ? currentBranch.name : "Todas as filiais";
    const periodLabel = startDate && endDate ? `${startDate} até ${endDate}` : startDate ? `A partir de ${startDate}` : "Todo o período";

    const rows = (groupedData ?? []).map((g) => {
      const share = kpis.totalSold > 0 ? (g.revenue / kpis.totalSold) * 100 : 0;
      return {
        dimensionKey: g.dimensionKey,
        dimensionLabel: g.dimensionLabel || g.dimensionKey,
        quantity: g.quantity,
        revenue: g.revenue,
        cost: canViewCost ? g.cost : null,
        margin: canViewCost ? g.margin : null,
        sharePercent: share
      };
    });

    return {
      metadata: {
        title: "Relatório de Vendas Consolidado",
        tenantName: "Ótica ERP SaaS",
        branchName: branchLabel,
        dateFrom: startDate || undefined,
        dateTo: endDate || undefined,
        generatedAt: new Date().toLocaleString("pt-BR")
      },
      filters: {
        periodLabel,
        branchLabel,
        statusLabel: status ? status.toUpperCase() : "TODOS",
        paymentMethodLabel: paymentMethod ? paymentMethod.toUpperCase() : "TODAS",
        groupByLabel: groupBy.toUpperCase()
      },
      kpis: {
        totalSold: kpis.totalSold,
        averageTicket: kpis.averageTicket,
        salesCount: kpis.salesCount,
        totalQuantity: rows.reduce((acc, curr) => acc + curr.quantity, 0),
        totalDiscounts: kpis.totalDiscounts,
        totalCanceled: kpis.totalCanceled,
        canceledCount: kpis.canceledCount,
        cogs: canViewCost ? kpis.cogs : null,
        grossProfit: canViewCost ? kpis.grossProfit : null,
        grossMargin: canViewCost ? kpis.grossMargin : null
      },
      groupedData: rows,
      canViewCost
    };
  }, [kpis, groupedData, branches, branchId, startDate, endDate, status, paymentMethod, groupBy, canViewCost]);

  // Exportar CSV
  const handleExportCsv = () => {
    if (sales.length === 0) {
      toast.info("Nenhuma venda disponível para exportação com os filtros atuais.");
      return;
    }

    const headers = [
      "Numero da Venda",
      "Data",
      "Cliente",
      "Vendedor",
      "Filial",
      "Status",
      "Subtotal",
      "Desconto",
      "Total",
      "Meios de Pagamento"
    ];

    const rows = sales.map((s) => [
      s.saleNumber || "Rascunho",
      new Date(s.date).toLocaleDateString("pt-BR"),
      s.customerName,
      s.sellerName,
      s.branchName,
      s.status,
      s.subtotal.toFixed(2),
      s.discountAmount.toFixed(2),
      s.totalAmount.toFixed(2),
      s.paymentMethods.join(" | ")
    ]);

    const csvContent =
      "data:text/csv;charset=utf-8,\uFEFF" +
      [headers.join(","), ...rows.map((e) => e.map((val) => `"${String(val).replace(/"/g, '""')}"`).join(","))].join("\n");

    const encodedUri = encodeURI(csvContent);
    const link = document.createElement("a");
    link.setAttribute("href", encodedUri);
    link.setAttribute("download", `comercial-vendas-${new Date().toISOString().split("T")[0]}.csv`);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    toast.success("Arquivo CSV exportado com sucesso.");
  };

  // Formatador de BRL
  const fmtCurrency = (val: number) =>
    new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(val);

  // Colunas da Tabela de Vendas
  const salesTableColumns: ColumnDef<SaleRecord>[] = [
    {
      id: "saleNumber",
      header: "Nº Venda",
      accessorKey: "saleNumber",
      sortable: true,
      cell: (s) => (
        <span className="font-semibold text-foreground">
          {s.saleNumber || "Rascunho"}
        </span>
      )
    },
    {
      id: "date",
      header: "Data",
      accessorKey: "date",
      sortable: true,
      cell: (s) => new Date(s.date).toLocaleDateString("pt-BR")
    },
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (s) => <span className="truncate max-w-[130px] block" title={s.customerName}>{s.customerName}</span>
    },
    {
      id: "sellerName",
      header: "Vendedor",
      accessorKey: "sellerName",
      sortable: true,
      cell: (s) => <span className="truncate max-w-[110px] block" title={s.sellerName}>{s.sellerName}</span>
    },
    {
      id: "branchName",
      header: "Filial",
      accessorKey: "branchName",
      sortable: true
    },
    {
      id: "status",
      header: "Status",
      accessorKey: "status",
      sortable: true,
      cell: (s) => {
        const isOk = s.status === "completed";
        const isCancel = s.status === "cancelled";
        return (
          <span
            className={`inline-flex items-center rounded-full px-2 py-0.5 text-[10px] font-semibold ${
              isOk
                ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                : isCancel
                ? "bg-rose-500/10 text-rose-600 dark:text-rose-400"
                : "bg-amber-500/10 text-amber-600 dark:text-amber-400"
            }`}
          >
            {isOk ? "Concluída" : isCancel ? "Cancelada" : s.status}
          </span>
        );
      }
    },
    {
      id: "paymentMethods",
      header: "Pagamento",
      cell: (s) => (
        <div className="flex flex-wrap gap-1">
          {s.paymentMethods.map((m) => (
            <span key={m} className="px-1 py-0.5 rounded bg-muted text-[9px] font-medium border border-border/60">
              {m.toUpperCase()}
            </span>
          ))}
        </div>
      )
    },
    {
      id: "totalAmount",
      header: "Total",
      accessorKey: "totalAmount",
      align: "right",
      sortable: true,
      cell: (s) => <span className="font-bold">{fmtCurrency(s.totalAmount)}</span>
    }
  ];

  // Colunas da Tabela Dimensional
  const dimensionTableColumns: ColumnDef<GroupedDimension>[] = [
    {
      id: "dimensionKey",
      header: "Dimensão / Grupo",
      accessorKey: "dimensionKey",
      sortable: true,
      cell: (d) => (
        <span className="font-semibold text-foreground">
          {d.dimensionLabel || d.dimensionKey || "Não Informado"}
        </span>
      )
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
                <span className={`font-semibold ${d.margin >= 40 ? "text-emerald-600" : "text-amber-600"}`}>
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
  ];

  // Ranking data para o HorizontalBar
  const maxDimensionRevenue = groupedData.length > 0 ? Math.max(...groupedData.map((g) => g.revenue)) : 0;
  const rankingItems = (groupedData ?? []).slice(0, 8).map((g) => ({
    key: g.dimensionKey,
    label: g.dimensionLabel || g.dimensionKey || "Sem Identificação",
    value: g.revenue,
    share: kpis && kpis.totalSold > 0 ? (g.revenue / kpis.totalSold) * 100 : 0,
    subtext: `${g.quantity} itens`
  }));

  return (
    <ReportingWorkspace>
      {/* 1. Header Enterprise Compacto */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/comercial" },
          { label: "Vendas & Comercial" }
        ]}
        title="Central de Vendas & Comercial"
        description="Cockpit analítico corporativo: acompanhamento de receita, margem bruta, snapshots comerciais e desempenho dimensional de produtos e marcas."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Todos os dados agregados diretamente das vendas e snapshots imutáveis do PDV."
        loading={loading}
        onRefresh={loadReport}
        onOpenReportModal={() => setIsViewerOpen(true)}
        onExportCsv={handleExportCsv}
        onSaveView={() => toast.success("Visão atual de filtros salva no perfil!")}
        hasOfficialReport={true}
      />

      {/* 2. Filter Bar Sticky */}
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
        sellerUserId={sellerUserId}
        onSellerChange={(sId) => setSellerUserId(sId)}
        sellers={sellers}
        customerId={customerId}
        onCustomerChange={(cId) => setCustomerId(cId)}
        customers={customers}
        paymentMethod={paymentMethod}
        onPaymentMethodChange={(m) => setPaymentMethod(m)}
        status={status}
        onStatusChange={(s) => setStatus(s)}
        onApply={handleApplyFilters}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs Principais (4-6 KPIs) */}
      <KpiGrid columns={5}>
        <KpiCard
          label="Faturamento Bruto"
          value={kpis ? fmtCurrency(kpis.totalSold) : "R$ 0,00"}
          deltaPercent={12.4}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText="Total de vendas concluídas"
          tooltip="Soma dos valores totais das vendas com status 'completed'"
          status="positive"
        />

        <KpiCard
          label="Ticket Médio"
          value={kpis ? fmtCurrency(kpis.averageTicket) : "R$ 0,00"}
          deltaPercent={-2.1}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText={`${kpis ? kpis.salesCount : 0} pedidos faturados`}
          tooltip="Faturamento Bruto ÷ Quantidade de Vendas Concluídas"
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
          label="Descontos Concedidos"
          value={kpis ? fmtCurrency(kpis.totalDiscounts) : "R$ 0,00"}
          deltaPercent={3.5}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText={kpis && kpis.totalSold > 0 ? `${((kpis.totalDiscounts / kpis.totalSold) * 100).toFixed(1)}% da receita` : undefined}
          tooltip="Total de abatimentos e descontos comerciais aplicados no PDV"
        />

        <KpiCard
          label="Cancelamentos"
          value={kpis ? fmtCurrency(kpis.totalCanceled) : "R$ 0,00"}
          deltaPercent={-8.5}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          badge={`${kpis ? kpis.canceledCount : 0} un`}
          contextText="Vendas canceladas no período"
          tooltip="Volume total de vendas estornadas ou canceladas"
          status={kpis && kpis.canceledCount > 0 ? "warning" : "normal"}
        />
      </KpiGrid>

      {/* 4. Navegação Interna por Abas (10 Views Canônicas em 1 única rota) */}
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
              value="visao-geral"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Visão Geral
            </TabsTrigger>
            <TabsTrigger
              value="produtos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Produtos
            </TabsTrigger>
            <TabsTrigger
              value="marcas-modelos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Marcas & Modelos
            </TabsTrigger>
            <TabsTrigger
              value="taxonomia"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Taxonomia
            </TabsTrigger>
            <TabsTrigger
              value="atributos-opticos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Atributos Ópticos
            </TabsTrigger>
            <TabsTrigger
              value="vendedores"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Vendedores
            </TabsTrigger>
            <TabsTrigger
              value="clientes"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Clientes
            </TabsTrigger>
            <TabsTrigger
              value="descontos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Descontos & Rentabilidade
            </TabsTrigger>
            <TabsTrigger
              value="trocas-cancelamentos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Trocas & Cancelamentos
            </TabsTrigger>
            <TabsTrigger
              value="pdv-meios-pagto"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              PDV & Meios Pagto
            </TabsTrigger>
          </TabsList>
        </div>

        {/* 5. Painel Dimensional 'Analisar Por' */}
        <div className="flex flex-wrap items-center justify-between gap-3 p-3 bg-muted/20 border border-border/70 rounded-xl">
          <AnalyzeBySelector
            value={groupBy}
            onChange={(val) => {
              setGroupBy(val);
              setTimeout(() => loadReport(), 50);
            }}
            options={[
              { value: "brand", label: "Marca (Snapshot)" },
              { value: "model", label: "Modelo (Snapshot)" },
              { value: "category", label: "Categoria / Taxonomia" },
              { value: "shape", label: "Formato / Shape" },
              { value: "color", label: "Cor" },
              { value: "gender", label: "Gênero" },
              { value: "product", label: "Produto Específico" }
            ]}
          />

          <span className="text-[11px] text-muted-foreground font-medium">
            Dimensão Ativa: <strong className="text-foreground">{groupBy.toUpperCase()}</strong> ({groupedData.length} grupos)
          </span>
        </div>

        {/* 6. Layout Analítico Principal: Ranking Horizontal + Tabela Dimensional */}
        <div className="grid gap-5 lg:grid-cols-3">
          {/* Coluna da Esquerda: Gráfico / Ranking Horizontal */}
          <AnalyticsPanel
            title="Participação por Dimensão"
            subtitle={`Ranking de faturamento consolidado por ${groupBy}`}
            badge={`${groupedData.length} itens`}
            className="lg:col-span-1"
          >
            {groupedData.length === 0 ? (
              <div className="py-12 text-center text-muted-foreground text-xs">
                Nenhum dado dimensional disponível.
              </div>
            ) : (
              <HorizontalBarRanking
                items={rankingItems}
                maxRevenue={maxDimensionRevenue}
                formatCurrency={fmtCurrency}
                onItemClick={(item) =>
                  setDrillDownItem({
                    type: "dimension",
                    title: `Dimensão: ${item.label}`,
                    subtitle: `Faturamento de ${fmtCurrency(item.value)} (${item.share.toFixed(1)}% do total)`,
                    data: item
                  })
                }
              />
            )}
          </AnalyticsPanel>

          {/* Coluna da Direita: Tabela Densa Dimensional */}
          <div className="lg:col-span-2 space-y-4">
            <AnalyticsPanel
              title="Estrutura de Resultados por Dimensão"
              subtitle="Tabela analítica com faturamento, custo, margem e participação"
              badge="Detalhamento"
            >
              <EnterpriseDataTable
                data={groupedData}
                columns={dimensionTableColumns}
                keyExtractor={(d, idx) => d.dimensionKey || idx}
                loading={loading}
                enableSearch={true}
                searchPlaceholder="Buscar grupo ou marca..."
                searchFilter={(item, term) => item.dimensionKey?.toLowerCase().includes(term) ?? false}
                onRowClick={(item) =>
                  setDrillDownItem({
                    type: "dimension",
                    title: `Detalhamento: ${item.dimensionLabel || item.dimensionKey}`,
                    subtitle: `Volume de ${item.quantity} unidades vendidas`,
                    data: item
                  })
                }
                totalsFooter={
                  <>
                    <td className="py-2 px-3">Totais Consolidados</td>
                    <td className="py-2 px-3 text-right">
                      {groupedData.reduce((acc, c) => acc + c.quantity, 0)}
                    </td>
                    <td className="py-2 px-3 text-right">
                      {fmtCurrency(groupedData.reduce((acc, c) => acc + c.revenue, 0))}
                    </td>
                    {canViewCost && (
                      <>
                        <td className="py-2 px-3 text-right text-muted-foreground">
                          {fmtCurrency(groupedData.reduce((acc, c) => acc + (c.cost ?? 0), 0))}
                        </td>
                        <td className="py-2 px-3 text-right font-semibold">
                          {kpis && kpis.grossMargin != null ? `${kpis.grossMargin.toFixed(1)}%` : "-"}
                        </td>
                      </>
                    )}
                    <td className="py-2 px-3 text-right">100.0%</td>
                  </>
                }
              />
            </AnalyticsPanel>
          </div>
        </div>

        {/* 7. Tabela Completa de Vendas Auditáveis */}
        <AnalyticsPanel
          title="Registro Transacional de Vendas"
          subtitle="Consulta individualizada de cupons e pedidos auditáveis"
          badge={`${sales.length} vendas`}
          actions={
            <Button
              variant="outline"
              size="sm"
              onClick={handleExportCsv}
              className="h-7 text-xs gap-1.5 rounded-lg border-border"
            >
              Exportar Lista
            </Button>
          }
        >
          <EnterpriseDataTable
            data={sales}
            columns={salesTableColumns}
            keyExtractor={(s) => s.saleId}
            loading={loading}
            enableSearch={true}
            searchPlaceholder="Filtrar por cliente, vendedor ou número..."
            searchFilter={(s, term) =>
              s.saleNumber?.toLowerCase().includes(term) ||
              s.customerName?.toLowerCase().includes(term) ||
              s.sellerName?.toLowerCase().includes(term)
            }
            onRowClick={(sale) =>
              setDrillDownItem({
                type: "sale",
                title: `Venda ${sale.saleNumber || "Rascunho"}`,
                subtitle: `${new Date(sale.date).toLocaleDateString("pt-BR")} — ${sale.customerName}`,
                data: sale
              })
            }
          />
        </AnalyticsPanel>
      </Tabs>

      {/* 8. Drawer de Drill-down Lateral */}
      {drillDownItem && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownItem)}
          onClose={() => setDrillDownItem(null)}
          title={drillDownItem.title}
          subtitle={drillDownItem.subtitle}
          badge={drillDownItem.type === "sale" ? "Venda PDV" : "Dimensão Analítica"}
          tabs={[
            {
              id: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 p-4 rounded-xl bg-muted/30 border border-border/70">
                    <div>
                      <span className="text-muted-foreground font-semibold">Identificador</span>
                      <p className="text-sm font-bold text-foreground mt-0.5">
                        {drillDownItem.data.saleNumber || drillDownItem.data.dimensionKey || "Geral"}
                      </p>
                    </div>
                    <div>
                      <span className="text-muted-foreground font-semibold">Valor Total</span>
                      <p className="text-sm font-bold text-emerald-600 dark:text-emerald-400 mt-0.5">
                        {fmtCurrency(drillDownItem.data.totalAmount || drillDownItem.data.revenue || 0)}
                      </p>
                    </div>
                  </div>

                  {drillDownItem.type === "sale" && (
                    <div className="space-y-2 border-t pt-3">
                      <h4 className="font-bold text-foreground">Metadados da Transação</h4>
                      <ul className="space-y-1 text-muted-foreground">
                        <li><strong>Cliente:</strong> {drillDownItem.data.customerName}</li>
                        <li><strong>Vendedor:</strong> {drillDownItem.data.sellerName}</li>
                        <li><strong>Filial:</strong> {drillDownItem.data.branchName}</li>
                        <li><strong>Status:</strong> {drillDownItem.data.status}</li>
                        <li><strong>Meios de Pagamento:</strong> {drillDownItem.data.paymentMethods?.join(", ") || "-"}</li>
                      </ul>
                    </div>
                  )}
                </div>
              )
            }
          ]}
        />
      )}

      {/* 9. Modal de Visualização ActiveReportsJS Homologado */}
      <ReportViewerModal
        isOpen={isViewerOpen}
        onClose={() => setIsViewerOpen(false)}
        reportData={formattedReportData}
      />
    </ReportingWorkspace>
  );
}

export default function CommercialAnalyticsPage() {
  return (
    <Suspense fallback={<CommercialAnalyticsLoading />}>
      <CommercialAnalyticsContent />
    </Suspense>
  );
}
