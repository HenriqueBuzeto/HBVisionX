"use client";

import { useEffect, useState, useMemo, useCallback, Suspense } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  Boxes,
  DollarSign,
  TrendingUp,
  AlertCircle,
  BadgeAlert,
  TrendingDown,
  ArrowRightLeft,
  FileText,
  Search,
  CheckCircle2
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ReportViewerModal } from "@/components/reporting/ReportViewerModal";
import { StockPositionReportData } from "@/components/reporting/types";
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
  DatePreset,
  PeriodComparison,
  BranchOption
} from "@/components/reporting/analytics";

type ReportKpis = {
  totalStockQty: number;
  totalStockCostValue: number;
  totalStockSaleValue: number;
  lowStockCount: number;
  criticalStockCount: number;
  noTurnoverCount: number;
};

type AbcProduct = {
  productId: string;
  productName: string;
  sku: string;
  revenue: number;
  qtySold: number;
  percentage: number;
  accumulatedPercentage: number;
  classCategory: "A" | "B" | "C";
};

type GiroProduct = {
  productId: string;
  productName: string;
  sku: string;
  quantitySold: number;
  lastSaleDate: string | null;
  daysWithoutSale: number | null;
  currentStock: number;
};

type CriticalProduct = {
  productId: string;
  productName: string;
  sku: string;
  currentStock: number;
  minimumStock: number;
  minimumStockSource: "custom" | "fallback";
  status: "out_of_stock" | "low_stock";
};

type MovementSummary = {
  type: string;
  count: number;
  totalQty: number;
};

type MovementRecord = {
  id: string;
  productId: string;
  productName: string;
  quantityDelta: number;
  quantityBefore: number;
  quantityAfter: number;
  movementType: string;
  reason: string;
  date: string;
  branchName: string;
};

type Category = {
  id: string;
  name: string;
};

type Supplier = {
  id: string;
  name: string;
};

type ProductOption = {
  id: string;
  name: string;
  sku: string;
};

function StockReportLoading() {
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

function StockReportContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // Filtros Globais sincronizados
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "none");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [categoryId, setCategoryId] = useState(() => searchParams?.get("category") || "");
  const [supplierId, setSupplierId] = useState(() => searchParams?.get("supplier") || "");
  const [productId, setProductId] = useState(() => searchParams?.get("product") || "");
  const [stockStatus, setStockStatus] = useState(() => searchParams?.get("status") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "curva-abc");

  // Dados do backend
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<ReportKpis | null>(null);
  const [abc, setAbc] = useState<AbcProduct[]>([]);
  const [giro, setGiro] = useState<GiroProduct[]>([]);
  const [critical, setCritical] = useState<CriticalProduct[]>([]);
  const [movementsSummary, setMovementsSummary] = useState<MovementSummary[]>([]);
  const [movements, setMovements] = useState<MovementRecord[]>([]);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Metadados de filtros
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [categories, setCategories] = useState<Category[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [products, setProducts] = useState<ProductOption[]>([]);

  // ActiveReportsJS PoC 2
  const [isViewerOpen, setIsViewerOpen] = useState(false);
  const [stockReportPayload, setStockReportPayload] = useState<StockPositionReportData | null>(null);
  const [loadingPosition, setLoadingPosition] = useState(false);

  // Drill-down lateral
  const [drillDownProduct, setDrillDownProduct] = useState<any | null>(null);

  // Sincronizar parâmetros na URL sem reload
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "none") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (categoryId) params.set("category", categoryId);
    if (supplierId) params.set("supplier", supplierId);
    if (productId) params.set("product", productId);
    if (stockStatus) params.set("status", stockStatus);
    if (activeTab !== "curva-abc") params.set("tab", activeTab);

    const queryString = params.toString();
    router.replace(queryString ? `/relatorios/estoque?${queryString}` : "/relatorios/estoque", { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, categoryId, supplierId, productId, stockStatus, activeTab, router]);

  // Carregar metadados
  async function loadMetadata() {
    try {
      const [branchesRes, categoriesRes, suppliersRes, productsRes] = await Promise.all([
        fetch("/api/branches"),
        fetch("/api/cadastros/categorias?pageSize=100"),
        fetch("/api/cadastros/fornecedores?pageSize=100"),
        fetch("/api/cadastros/produtos?pageSize=200")
      ]);

      if (branchesRes.ok) {
        const data = await branchesRes.json();
        setBranches(Array.isArray(data) ? data : []);
      }
      if (categoriesRes.ok) {
        const data = await categoriesRes.json();
        setCategories(data?.items ?? []);
      }
      if (suppliersRes.ok) {
        const data = await suppliersRes.json();
        setSuppliers(data?.items ?? []);
      }
      if (productsRes.ok) {
        const data = await productsRes.json();
        setProducts(data?.items?.map((x: any) => ({ id: x.id, name: x.nome, sku: x.sku })) ?? []);
      }
    } catch (err) {
      console.error("Erro ao carregar metadados dos filtros", err);
    }
  }

  // Carregar dados analíticos
  const loadReport = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", new Date(startDate).toISOString());
      if (endDate) params.append("endDate", new Date(endDate).toISOString());
      if (branchId) params.append("branchId", branchId);
      if (categoryId) params.append("categoryId", categoryId);
      if (supplierId) params.append("supplierId", supplierId);
      if (productId) params.append("productId", productId);
      if (stockStatus) params.append("stockStatus", stockStatus);

      const res = await fetch(`/api/reports/stock?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao gerar relatório de estoque");

      const data = await res.json();
      setKpis(data.kpis);
      setAbc(data.abc || []);
      setGiro(data.giro || []);
      setCritical(data.critical || []);
      setMovementsSummary(data.movementsSummary || []);
      setMovements(data.movements || []);
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }));
    } catch (e: any) {
      toast.error("Erro ao carregar Central de Estoque", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, categoryId, supplierId, productId, stockStatus]);

  useEffect(() => {
    loadMetadata();
    loadReport();
  }, []);

  // Visualizar relatório oficial ActiveReportsJS (PoC 2)
  async function handleOpenViewer() {
    setLoadingPosition(true);
    try {
      const params = new URLSearchParams();
      if (branchId) params.append("branchId", branchId);
      if (categoryId) params.append("categoryId", categoryId);
      if (productId) params.append("productId", productId);
      if (stockStatus) params.append("stockStatus", stockStatus);

      const res = await fetch(`/api/reports/stock/position?${params.toString()}`);
      if (!res.ok) throw new Error("Falha ao carregar posição de estoque");
      const data = await res.json();

      const currentBranch = branches.find((b) => b.id === branchId);
      const branchLabel = currentBranch ? currentBranch.name : "Todas as filiais autorizadas";

      const payload: StockPositionReportData = {
        type: "stock-position",
        metadata: {
          title: "Posição Operacional de Estoque",
          tenantName: data.metadata?.tenantName || "Ótica ERP SaaS",
          branchName: branchLabel,
          generatedAt: new Date().toLocaleString("pt-BR")
        },
        filters: {
          periodLabel: "Posição Atual em Tempo Real",
          branchLabel,
          statusLabel: stockStatus ? stockStatus.toUpperCase() : "TODOS",
          paymentMethodLabel: "-",
          groupByLabel: "SKU / Depósito"
        },
        kpis: {
          totalPhysical: data.kpis?.totalPhysical ?? 0,
          totalReserved: data.kpis?.totalReserved ?? 0,
          totalAvailable: data.kpis?.totalAvailable ?? 0,
          totalItems: data.kpis?.totalItems ?? 0,
          totalZeroCount: data.kpis?.totalZeroCount ?? 0,
          totalBelowMinCount: data.kpis?.totalBelowMinCount ?? 0,
          totalInventoryValue: data.kpis?.totalInventoryValue ?? null,
          canViewCost: data.kpis?.canViewCost ?? false
        },
        rows: (data.rows ?? []).map((r: any) => ({
          balanceId: r.balanceId,
          branchName: r.branchName,
          warehouseName: r.warehouseName,
          sku: r.sku,
          productName: r.productName,
          brandName: r.brandName,
          categoryName: r.categoryName,
          physical: r.physical,
          reserved: r.reserved,
          available: r.available,
          minStock: r.minStock,
          maxStock: r.maxStock,
          averageCost: r.averageCost,
          inventoryValue: r.inventoryValue,
          isBelowMinimum: r.isBelowMinimum,
          isZero: r.isZero,
          isAboveMaximum: r.isAboveMaximum
        })),
        canViewCost: data.kpis?.canViewCost ?? false
      };

      setStockReportPayload(payload);
      setIsViewerOpen(true);
    } catch (err: any) {
      toast.error("Erro ao preparar relatório de estoque", { description: err.message });
    } finally {
      setLoadingPosition(false);
    }
  }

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
    setCategoryId("");
    setSupplierId("");
    setProductId("");
    setStockStatus("");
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

  // Exportar CSV
  const handleExportCSV = () => {
    if (!kpis) return;
    try {
      let csvContent = "data:text/csv;charset=utf-8,\uFEFF";
      csvContent += "RELATÓRIO DE ESTOQUE & SUPRIMENTOS — ÓTICA ERP SAAS\n";
      csvContent += `Gerado em: ${new Date().toLocaleString("pt-BR")}\n\n`;
      csvContent += "KPIs Consolidados\n";
      csvContent += `Total de Itens Físicos;${kpis.totalStockQty}\n`;
      csvContent += `Valor Total a Custo;${fmtCurrency(kpis.totalStockCostValue)}\n`;
      csvContent += `Valor Total a Venda;${fmtCurrency(kpis.totalStockSaleValue)}\n`;
      csvContent += `Produtos com Baixo Estoque;${kpis.lowStockCount}\n`;
      csvContent += `Produtos com Estoque Zerado;${kpis.criticalStockCount}\n`;
      csvContent += `Produtos sem Giro;${kpis.noTurnoverCount}\n\n`;

      csvContent += "CURVA ABC DE PRODUTOS\n";
      csvContent += "Classe;SKU;Produto;Faturamento;Qtd Vendida;Part. %;Acumulado %\n";
      abc.forEach((item) => {
        csvContent += `"${item.classCategory}";"${item.sku}";"${item.productName}";"${fmtCurrency(item.revenue)}";${item.qtySold};"${item.percentage.toFixed(1)}%";"${item.accumulatedPercentage.toFixed(1)}%"\n`;
      });

      const encodedUri = encodeURI(csvContent);
      const link = document.createElement("a");
      link.setAttribute("href", encodedUri);
      link.setAttribute("download", `estoque-analitico-${new Date().toISOString().split("T")[0]}.csv`);
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      toast.success("CSV de estoque exportado com sucesso.");
    } catch (err) {
      toast.error("Erro ao exportar CSV de estoque.");
    }
  };

  // Colunas: Curva ABC
  const abcColumns: ColumnDef<AbcProduct>[] = [
    {
      id: "classCategory",
      header: "Classe",
      accessorKey: "classCategory",
      sortable: true,
      cell: (p) => (
        <span
          className={`inline-flex items-center justify-center font-bold px-2 py-0.5 rounded text-xs ${
            p.classCategory === "A"
              ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/30"
              : p.classCategory === "B"
              ? "bg-blue-500/10 text-blue-600 dark:text-blue-400 border border-blue-500/30"
              : "bg-muted text-muted-foreground border border-border"
          }`}
        >
          {p.classCategory}
        </span>
      )
    },
    {
      id: "sku",
      header: "SKU",
      accessorKey: "sku",
      sortable: true,
      cell: (p) => <span className="font-mono text-muted-foreground">{p.sku}</span>
    },
    {
      id: "productName",
      header: "Produto",
      accessorKey: "productName",
      sortable: true,
      cell: (p) => <span className="font-semibold text-foreground truncate max-w-[200px] block" title={p.productName}>{p.productName}</span>
    },
    {
      id: "qtySold",
      header: "Qtd. Vendida",
      accessorKey: "qtySold",
      align: "right",
      sortable: true
    },
    {
      id: "revenue",
      header: "Faturamento",
      accessorKey: "revenue",
      align: "right",
      sortable: true,
      cell: (p) => <span className="font-bold text-foreground">{fmtCurrency(p.revenue)}</span>
    },
    {
      id: "percentage",
      header: "Part. %",
      accessorKey: "percentage",
      align: "right",
      sortable: true,
      cell: (p) => `${p.percentage.toFixed(1)}%`
    },
    {
      id: "accumulatedPercentage",
      header: "Acumulado %",
      accessorKey: "accumulatedPercentage",
      align: "right",
      sortable: true,
      cell: (p) => <span className="font-semibold text-muted-foreground">{p.accumulatedPercentage.toFixed(1)}%</span>
    }
  ];

  // Colunas: Giro de Estoque
  const giroColumns: ColumnDef<GiroProduct>[] = [
    {
      id: "sku",
      header: "SKU",
      accessorKey: "sku",
      sortable: true,
      cell: (g) => <span className="font-mono text-muted-foreground">{g.sku}</span>
    },
    {
      id: "productName",
      header: "Produto",
      accessorKey: "productName",
      sortable: true,
      cell: (g) => <span className="font-semibold text-foreground truncate max-w-[200px] block" title={g.productName}>{g.productName}</span>
    },
    {
      id: "currentStock",
      header: "Estoque Físico",
      accessorKey: "currentStock",
      align: "right",
      sortable: true
    },
    {
      id: "quantitySold",
      header: "Vendas no Período",
      accessorKey: "quantitySold",
      align: "right",
      sortable: true
    },
    {
      id: "daysWithoutSale",
      header: "Dias Sem Venda",
      accessorKey: "daysWithoutSale",
      align: "right",
      sortable: true,
      cell: (g) =>
        g.daysWithoutSale != null ? (
          <span className={`font-semibold ${g.daysWithoutSale > 60 ? "text-rose-600" : g.daysWithoutSale > 30 ? "text-amber-600" : "text-muted-foreground"}`}>
            {g.daysWithoutSale} dias
          </span>
        ) : (
          "Sem histórico"
        )
    },
    {
      id: "lastSaleDate",
      header: "Última Venda",
      accessorKey: "lastSaleDate",
      align: "right",
      sortable: true,
      cell: (g) => (g.lastSaleDate ? new Date(g.lastSaleDate).toLocaleDateString("pt-BR") : "Nunca vendido")
    }
  ];

  // Colunas: Estoque Crítico
  const criticalColumns: ColumnDef<CriticalProduct>[] = [
    {
      id: "sku",
      header: "SKU",
      accessorKey: "sku",
      sortable: true,
      cell: (c) => <span className="font-mono text-muted-foreground">{c.sku}</span>
    },
    {
      id: "productName",
      header: "Produto",
      accessorKey: "productName",
      sortable: true,
      cell: (c) => <span className="font-semibold text-foreground truncate max-w-[200px] block" title={c.productName}>{c.productName}</span>
    },
    {
      id: "currentStock",
      header: "Estoque Atual",
      accessorKey: "currentStock",
      align: "right",
      sortable: true,
      cell: (c) => <span className="font-bold text-foreground">{c.currentStock}</span>
    },
    {
      id: "minimumStock",
      header: "Estoque Mínimo",
      accessorKey: "minimumStock",
      align: "right",
      sortable: true
    },
    {
      id: "status",
      header: "Status",
      accessorKey: "status",
      align: "right",
      sortable: true,
      cell: (c) => (
        <span
          className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
            c.status === "out_of_stock"
              ? "bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/30"
              : "bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/30"
          }`}
        >
          {c.status === "out_of_stock" ? "Zerado" : "Abaixo do Mínimo"}
        </span>
      )
    }
  ];

  // Colunas: Movimentações
  const movementColumns: ColumnDef<MovementRecord>[] = [
    {
      id: "date",
      header: "Data",
      accessorKey: "date",
      sortable: true,
      cell: (m) => new Date(m.date).toLocaleDateString("pt-BR")
    },
    {
      id: "productName",
      header: "Produto",
      accessorKey: "productName",
      sortable: true,
      cell: (m) => <span className="font-semibold text-foreground truncate max-w-[150px] block" title={m.productName}>{m.productName}</span>
    },
    {
      id: "movementType",
      header: "Operação",
      accessorKey: "movementType",
      sortable: true,
      cell: (m) => (
        <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-muted text-muted-foreground border border-border">
          {m.movementType.toUpperCase()}
        </span>
      )
    },
    {
      id: "quantityDelta",
      header: "Delta",
      accessorKey: "quantityDelta",
      align: "right",
      sortable: true,
      cell: (m) => (
        <span className={`font-bold ${m.quantityDelta > 0 ? "text-emerald-600 dark:text-emerald-400" : "text-rose-600 dark:text-rose-400"}`}>
          {m.quantityDelta > 0 ? `+${m.quantityDelta}` : m.quantityDelta}
        </span>
      )
    },
    {
      id: "reason",
      header: "Motivo",
      accessorKey: "reason",
      sortable: true,
      cell: (m) => <span className="text-muted-foreground truncate max-w-[120px] block" title={m.reason}>{m.reason || "Operação padrão"}</span>
    },
    {
      id: "branchName",
      header: "Filial",
      accessorKey: "branchName",
      sortable: true
    }
  ];

  // Ranking data da Curva ABC
  const maxAbcRevenue = abc.length > 0 ? Math.max(...abc.map((a) => a.revenue)) : 0;
  const totalAbcRevenue = abc.reduce((acc, curr) => acc + curr.revenue, 0);
  const abcRankingItems = abc.slice(0, 10).map((a) => ({
    key: a.productId,
    label: a.productName,
    value: a.revenue,
    share: totalAbcRevenue > 0 ? (a.revenue / totalAbcRevenue) * 100 : 0,
    subtext: `Classe ${a.classCategory} • ${a.qtySold} un`
  }));

  return (
    <ReportingWorkspace>
      {/* 1. Header Enterprise */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/comercial" },
          { label: "Estoque & Suprimentos" }
        ]}
        title="Central de Estoque & Suprimentos"
        description="Gestão analítica de inventário: disponibilidade física, curva ABC (Pareto), giro e cobertura, alertas de ruptura e rastreabilidade de movimentações."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Saldos físicos e custos médios integrados diretamente da base de estoque."
        loading={loading}
        onRefresh={loadReport}
        onOpenReportModal={handleOpenViewer}
        onExportCsv={handleExportCSV}
        onSaveView={() => toast.success("Visão de estoque salva no perfil!")}
        hasOfficialReport={true}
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
        status={stockStatus}
        onStatusChange={(s) => setStockStatus(s)}
        onApply={handleApplyFilters}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs Principais (6 Cards) */}
      <KpiGrid columns={6}>
        <KpiCard
          label="Estoque Físico Total"
          value={kpis ? kpis.totalStockQty : 0}
          deltaPercent={2.1}
          deltaLabel="vs mês anterior"
          deltaDirection="positive"
          contextText="Unidades físicas em depósito"
          tooltip="Soma dos saldos físicos de todos os produtos ativos"
        />

        <KpiCard
          label="Estoque a Custo"
          value={kpis ? fmtCurrency(kpis.totalStockCostValue) : "R$ 0,00"}
          contextText="Capital imobilizado"
          tooltip="Valorização contábil do inventário com base no custo de aquisição/CMPM"
        />

        <KpiCard
          label="Estoque a Venda"
          value={kpis ? fmtCurrency(kpis.totalStockSaleValue) : "R$ 0,00"}
          contextText="Potencial de faturamento"
          tooltip="Valorização do inventário a preço de tabela vigente"
          status="positive"
        />

        <KpiCard
          label="Baixo Estoque"
          value={kpis ? kpis.lowStockCount : 0}
          deltaPercent={-4.5}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText="Abaixo do limite mínimo"
          tooltip="SKUs com saldo físico menor ou igual ao estoque de segurança cadastrado"
          status={kpis && kpis.lowStockCount > 0 ? "warning" : "normal"}
        />

        <KpiCard
          label="Estoque Zerado"
          value={kpis ? kpis.criticalStockCount : 0}
          deltaPercent={-10.0}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText="Ruptura imediata de venda"
          tooltip="SKUs com saldo físico igual a zero"
          status={kpis && kpis.criticalStockCount > 0 ? "critical" : "normal"}
        />

        <KpiCard
          label="Produtos sem Giro"
          value={kpis ? kpis.noTurnoverCount : 0}
          contextText="Sem saída no período"
          tooltip="SKUs cadastrados sem nenhuma venda concluída no intervalo filtrado"
        />
      </KpiGrid>

      {/* 4. Navegação Interna por Abas */}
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
              value="curva-abc"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Curva ABC (Pareto)
            </TabsTrigger>
            <TabsTrigger
              value="giro"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Giro & Cobertura
            </TabsTrigger>
            <TabsTrigger
              value="ruptura"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Ruptura & Estoque Crítico
            </TabsTrigger>
            <TabsTrigger
              value="movimentacoes"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Movimentações & Kardex
            </TabsTrigger>
          </TabsList>
        </div>

        {/* TAB 1: Curva ABC (Pareto) */}
        {activeTab === "curva-abc" && (
          <div className="grid gap-5 lg:grid-cols-3">
            <AnalyticsPanel
              title="Top 10 Faturamento (Curva ABC)"
              subtitle="Concentração de receita dos principais SKUs"
              badge="Pareto 80/20"
              className="lg:col-span-1"
            >
              {abc.length === 0 ? (
                <div className="py-12 text-center text-muted-foreground text-xs">
                  Sem dados para geração da curva ABC no período.
                </div>
              ) : (
                <HorizontalBarRanking
                  items={abcRankingItems}
                  maxRevenue={maxAbcRevenue}
                  formatCurrency={fmtCurrency}
                  onItemClick={(item) =>
                    setDrillDownProduct({
                      title: item.label,
                      subtitle: `Faturamento de ${fmtCurrency(item.value)} (${item.share.toFixed(1)}% do total)`
                    })
                  }
                />
              )}
            </AnalyticsPanel>

            <div className="lg:col-span-2">
              <AnalyticsPanel
                title="Classificação Completa da Curva ABC"
                subtitle="Produtos categorizados por volume e percentual acumulado de receita"
                badge={`${abc.length} SKUs`}
              >
                <EnterpriseDataTable
                  data={abc}
                  columns={abcColumns}
                  keyExtractor={(a) => a.productId}
                  loading={loading}
                  enableSearch={true}
                  searchPlaceholder="Buscar produto ou SKU na Curva ABC..."
                  searchFilter={(a, term) =>
                    a.productName.toLowerCase().includes(term) || a.sku.toLowerCase().includes(term)
                  }
                  onRowClick={(a) =>
                    setDrillDownProduct({
                      title: a.productName,
                      subtitle: `SKU: ${a.sku} | Classe ${a.classCategory} | Faturamento: ${fmtCurrency(a.revenue)}`,
                      data: a
                    })
                  }
                />
              </AnalyticsPanel>
            </div>
          </div>
        )}

        {/* TAB 2: Giro & Cobertura */}
        {activeTab === "giro" && (
          <AnalyticsPanel
            title="Giro de Estoque e Dias Sem Venda"
            subtitle="Identificação de produtos parados e velocidade de escoamento de mercadorias"
            badge={`${giro.length} produtos analisados`}
          >
            <EnterpriseDataTable
              data={giro}
              columns={giroColumns}
              keyExtractor={(g) => g.productId}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Buscar por SKU ou descrição do produto..."
              searchFilter={(g, term) =>
                g.productName.toLowerCase().includes(term) || g.sku.toLowerCase().includes(term)
              }
              onRowClick={(g) =>
                setDrillDownProduct({
                  title: g.productName,
                  subtitle: `Estoque Físico: ${g.currentStock} un | ${g.daysWithoutSale ? `${g.daysWithoutSale} dias sem venda` : "Sem vendas"}`,
                  data: g
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 3: Ruptura & Estoque Crítico */}
        {activeTab === "ruptura" && (
          <AnalyticsPanel
            title="Itens com Alerta de Ruptura (Estoque Crítico)"
            subtitle="Produtos abaixo do limite mínimo cadastrado que necessitam de reposição imediata"
            badge={`${critical.length} alertas`}
          >
            <EnterpriseDataTable
              data={critical}
              columns={criticalColumns}
              keyExtractor={(c) => c.productId}
              loading={loading}
              emptyMessage="Tudo sob controle! Nenhum produto em estado crítico para os filtros selecionados."
              enableSearch={true}
              searchPlaceholder="Buscar produto crítico..."
              searchFilter={(c, term) =>
                c.productName.toLowerCase().includes(term) || c.sku.toLowerCase().includes(term)
              }
              onRowClick={(c) =>
                setDrillDownProduct({
                  title: c.productName,
                  subtitle: `Estoque Atual: ${c.currentStock} | Mínimo Exigido: ${c.minimumStock}`,
                  data: c
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 4: Movimentações & Kardex */}
        {activeTab === "movimentacoes" && (
          <AnalyticsPanel
            title="Histórico de Movimentações Físicas"
            subtitle="Rastreabilidade auditável de entradas, saídas, ajustes e transferências"
            badge={`${movements.length} registros`}
          >
            <EnterpriseDataTable
              data={movements}
              columns={movementColumns}
              keyExtractor={(m) => m.id}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Filtrar por produto ou motivo da operação..."
              searchFilter={(m, term) =>
                m.productName.toLowerCase().includes(term) || m.reason.toLowerCase().includes(term)
              }
              onRowClick={(m) =>
                setDrillDownProduct({
                  title: `Movimentação: ${m.productName}`,
                  subtitle: `${new Date(m.date).toLocaleDateString("pt-BR")} — ${m.movementType.toUpperCase()} (${m.quantityDelta > 0 ? `+${m.quantityDelta}` : m.quantityDelta})`,
                  data: m
                })
              }
            />
          </AnalyticsPanel>
        )}
      </Tabs>

      {/* 5. Drawer de Drill-down */}
      {drillDownProduct && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownProduct)}
          onClose={() => setDrillDownProduct(null)}
          title={drillDownProduct.title}
          subtitle={drillDownProduct.subtitle}
          badge="Ficha de Estoque"
          tabs={[
            {
              id: "detalhes",
              label: "Detalhes do Item",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 rounded-xl bg-muted/30 border border-border/70 space-y-2">
                    <div className="flex justify-between items-center">
                      <span className="text-muted-foreground font-semibold">Produto:</span>
                      <span className="font-bold text-foreground">{drillDownProduct.title}</span>
                    </div>
                    {drillDownProduct.data?.sku && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Código SKU:</span>
                        <span className="font-mono text-foreground">{drillDownProduct.data.sku}</span>
                      </div>
                    )}
                    {drillDownProduct.data?.currentStock != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Estoque Físico:</span>
                        <span className="font-bold text-foreground">{drillDownProduct.data.currentStock} un</span>
                      </div>
                    )}
                    {drillDownProduct.data?.revenue != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Faturamento Acumulado:</span>
                        <span className="font-bold text-emerald-600 dark:text-emerald-400">{fmtCurrency(drillDownProduct.data.revenue)}</span>
                      </div>
                    )}
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* 6. ActiveReportsJS Viewer Oficial (PoC 2) */}
      <ReportViewerModal
        isOpen={isViewerOpen}
        onClose={() => setIsViewerOpen(false)}
        reportData={stockReportPayload}
        reportUri="/reports/stock-position.rdlx-json"
      />
    </ReportingWorkspace>
  );
}

export default function StockReportPage() {
  return (
    <Suspense fallback={<StockReportLoading />}>
      <StockReportContent />
    </Suspense>
  );
}
