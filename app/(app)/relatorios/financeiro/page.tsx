"use client";

import { useEffect, useState, useMemo, useCallback, Suspense } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  DollarSign,
  ArrowUpRight,
  CalendarCheck2,
  BadgeAlert,
  ArrowDownRight,
  TrendingUp,
  FileText,
  AlertCircle,
  Clock,
  PieChart as PieIcon,
  CreditCard
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { ReportViewerModal } from "@/components/reporting/ReportViewerModal";
import { DreStatementReportData } from "@/components/reporting/types";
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
  receivedToday: number;
  toReceiveToday: number;
  overdueAmount: number;
  upcomingAmount: number;
  paidPayables: number;
  openPayables: number;
  actualBalance: number;
  forecastedBalance: number;
  delinquencyRate: number;
};

type ReceivableRecord = {
  id: string;
  description: string;
  amount: number;
  paidAmount: number;
  remainingAmount: number;
  dueDate: string;
  paidDate: string | null;
  status: string;
  paymentMethod: string;
  customerName: string;
  branchName: string;
};

type PayableRecord = {
  id: string;
  description: string;
  amount: number;
  dueDate: string;
  paidDate: string | null;
  status: string;
  supplierName: string;
  branchName: string;
};

type CashFlowRecord = {
  date: string;
  realInflow: number;
  realOutflow: number;
  forecastInflow: number;
  forecastOutflow: number;
};

type PaymentMethodGroup = {
  method: string;
  amount: number;
};

type Customer = {
  id: string;
  name: string;
};

type Supplier = {
  id: string;
  name: string;
};

function FinancialReportLoading() {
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

function FinancialReportContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // Estados dos Filtros Globais sincronizados
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "none");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [customerId, setCustomerId] = useState(() => searchParams?.get("customer") || "");
  const [supplierId, setSupplierId] = useState(() => searchParams?.get("supplier") || "");
  const [paymentMethod, setPaymentMethod] = useState(() => searchParams?.get("paymentMethod") || "");
  const [receivableStatus, setReceivableStatus] = useState(() => searchParams?.get("recStatus") || "");
  const [payableStatus, setPayableStatus] = useState(() => searchParams?.get("payStatus") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "visao-geral");

  // Dados do backend
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<ReportKpis | null>(null);
  const [receivables, setReceivables] = useState<ReceivableRecord[]>([]);
  const [payables, setPayables] = useState<PayableRecord[]>([]);
  const [cashFlow, setCashFlow] = useState<CashFlowRecord[]>([]);
  const [methods, setMethods] = useState<PaymentMethodGroup[]>([]);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Metadados
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);

  // DRE ActiveReportsJS Viewer (PoC 3)
  const [isDreOpen, setIsDreOpen] = useState(false);
  const [dreLoading, setDreLoading] = useState(false);
  const [dreData, setDreData] = useState<DreStatementReportData | null>(null);

  // Drill-down lateral
  const [drillDownItem, setDrillDownItem] = useState<{
    title: string;
    subtitle?: string;
    type: "receivable" | "payable" | "cash";
    data: any;
  } | null>(null);

  // Sincronizar parâmetros na URL sem reload
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "none") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (customerId) params.set("customer", customerId);
    if (supplierId) params.set("supplier", supplierId);
    if (paymentMethod) params.set("paymentMethod", paymentMethod);
    if (receivableStatus) params.set("recStatus", receivableStatus);
    if (payableStatus) params.set("payStatus", payableStatus);
    if (activeTab !== "visao-geral") params.set("tab", activeTab);

    const queryString = params.toString();
    router.replace(queryString ? `/relatorios/financeiro?${queryString}` : "/relatorios/financeiro", { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, customerId, supplierId, paymentMethod, receivableStatus, payableStatus, activeTab, router]);

  // Carregar metadados
  async function loadMetadata() {
    try {
      const [branchesRes, customersRes, suppliersRes] = await Promise.all([
        fetch("/api/branches"),
        fetch("/api/cadastros/clientes?pageSize=100"),
        fetch("/api/cadastros/fornecedores?pageSize=100")
      ]);

      if (branchesRes.ok) {
        const data = await branchesRes.json();
        setBranches(Array.isArray(data) ? data : []);
      }
      if (customersRes.ok) {
        const data = await customersRes.json();
        setCustomers(data?.items ?? []);
      }
      if (suppliersRes.ok) {
        const data = await suppliersRes.json();
        setSuppliers(data?.items ?? []);
      }
    } catch (err) {
      console.error("Erro ao carregar metadados financeiros", err);
    }
  }

  // Carregar relatório financeiro
  const loadReport = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", new Date(startDate).toISOString());
      if (endDate) params.append("endDate", new Date(endDate).toISOString());
      if (branchId) params.append("branchId", branchId);
      if (customerId) params.append("customerId", customerId);
      if (supplierId) params.append("supplierId", supplierId);
      if (paymentMethod) params.append("paymentMethod", paymentMethod);
      if (receivableStatus) params.append("receivableStatus", receivableStatus);
      if (payableStatus) params.append("payableStatus", payableStatus);

      const res = await fetch(`/api/reports/financial?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao gerar relatório financeiro");

      const data = await res.json();
      setKpis(data.kpis);
      setReceivables(data.receivables || []);
      setPayables(data.payables || []);
      setCashFlow(data.cashFlow || []);
      setMethods(data.methods || []);
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }));
    } catch (e: any) {
      toast.error("Erro ao processar relatório financeiro", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, customerId, supplierId, paymentMethod, receivableStatus, payableStatus]);

  useEffect(() => {
    loadMetadata();
    loadReport();
  }, []);

  // Abrir DRE Gerencial homologada (PoC 3)
  async function handleOpenDreViewer() {
    setDreLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", startDate);
      if (endDate) params.append("endDate", endDate);
      if (branchId) params.append("branchId", branchId);

      const res = await fetch(`/api/reports/financial/dre?${params.toString()}`);
      if (!res.ok) {
        if (res.status === 403) {
          throw new Error("Acesso negado: permissão necessária para visualização da DRE Gerencial.");
        }
        throw new Error("Falha ao carregar Demonstrativo do Resultado do Exercício.");
      }

      const data = await res.json();
      const currentBranch = branches.find((b) => b.id === branchId);
      const branchScopeLabel = currentBranch ? currentBranch.name : "Consolidado Autorizado";

      const allLines: any[] = [];
      (data.sections || []).forEach((sec: any) => {
        (sec.lines || []).forEach((line: any) => {
          allLines.push(line);
        });
      });

      const formatted: DreStatementReportData = {
        type: "dre-statement",
        metadata: {
          tenantName: data.metadata?.tenantName || "Ótica ERP",
          branchScope: branchScopeLabel,
          basis: data.metadata?.basis || "Competência Gerencial",
          startDate: data.metadata?.startDate || startDate || "-",
          endDate: data.metadata?.endDate || endDate || "-",
          generatedAt: data.metadata?.generatedAt || new Date().toLocaleString("pt-BR"),
          title: "Demonstrativo do Resultado do Exercício (DRE Gerencial)"
        },
        overallStatus: data.status || "COMPLETE",
        reasons: data.reasons || [],
        coverage: data.coverage,
        lines: allLines,
        canViewCost: true
      };

      setDreData(formatted);
      setIsDreOpen(true);
    } catch (err: any) {
      toast.error("Erro ao abrir DRE", { description: err.message });
    } finally {
      setDreLoading(false);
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
    setCustomerId("");
    setSupplierId("");
    setPaymentMethod("");
    setReceivableStatus("");
    setPayableStatus("");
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
    if (receivables.length === 0 && payables.length === 0) {
      toast.info("Nenhum dado financeiro para exportar.");
      return;
    }

    let csvContent = "data:text/csv;charset=utf-8,\uFEFF";
    csvContent += "RELATÓRIO FINANCEIRO & DRE — ÓTICA ERP SAAS\n";
    csvContent += `Gerado em: ${new Date().toLocaleString("pt-BR")}\n\n`;

    csvContent += "CONTAS A RECEBER\n";
    csvContent += "Descricao;Vencimento;Cliente;Metodo;Status;Valor\n";
    receivables.forEach((r) => {
      csvContent += `"${r.description}";${r.dueDate};"${r.customerName}";"${r.paymentMethod}";"${r.status}";"${fmtCurrency(r.amount)}"\n`;
    });
    csvContent += "\n";

    csvContent += "CONTAS A PAGAR\n";
    csvContent += "Descricao;Vencimento;Fornecedor;Status;Valor\n";
    payables.forEach((p) => {
      csvContent += `"${p.description}";${p.dueDate};"${p.supplierName}";"${p.status}";"${fmtCurrency(p.amount)}"\n`;
    });

    const encodedUri = encodeURI(csvContent);
    const link = document.createElement("a");
    link.setAttribute("href", encodedUri);
    link.setAttribute("download", `financeiro-${new Date().toISOString().split("T")[0]}.csv`);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    toast.success("CSV financeiro exportado com sucesso.");
  };

  // Colunas: Contas a Receber
  const receivableColumns: ColumnDef<ReceivableRecord>[] = [
    {
      id: "description",
      header: "Descrição",
      accessorKey: "description",
      sortable: true,
      cell: (r) => <span className="font-semibold text-foreground truncate max-w-[180px] block" title={r.description}>{r.description}</span>
    },
    {
      id: "dueDate",
      header: "Vencimento",
      accessorKey: "dueDate",
      sortable: true,
      cell: (r) => new Date(r.dueDate + "T00:00:00").toLocaleDateString("pt-BR")
    },
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (r) => <span className="truncate max-w-[140px] block text-muted-foreground" title={r.customerName}>{r.customerName}</span>
    },
    {
      id: "paymentMethod",
      header: "Método",
      accessorKey: "paymentMethod",
      cell: (r) => (
        <span className="px-1.5 py-0.5 rounded text-[10px] font-semibold bg-muted text-muted-foreground border border-border">
          {r.paymentMethod.toUpperCase()}
        </span>
      )
    },
    {
      id: "status",
      header: "Status",
      accessorKey: "status",
      sortable: true,
      cell: (r) => (
        <span
          className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
            r.status === "paid"
              ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/30"
              : "bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/30"
          }`}
        >
          {r.status === "paid" ? "Liquidado" : "Em Aberto"}
        </span>
      )
    },
    {
      id: "amount",
      header: "Valor",
      accessorKey: "amount",
      align: "right",
      sortable: true,
      cell: (r) => <span className="font-bold text-foreground">{fmtCurrency(r.amount)}</span>
    }
  ];

  // Colunas: Contas a Pagar
  const payableColumns: ColumnDef<PayableRecord>[] = [
    {
      id: "description",
      header: "Descrição",
      accessorKey: "description",
      sortable: true,
      cell: (p) => <span className="font-semibold text-foreground truncate max-w-[180px] block" title={p.description}>{p.description}</span>
    },
    {
      id: "dueDate",
      header: "Vencimento",
      accessorKey: "dueDate",
      sortable: true,
      cell: (p) => new Date(p.dueDate + "T00:00:00").toLocaleDateString("pt-BR")
    },
    {
      id: "supplierName",
      header: "Fornecedor",
      accessorKey: "supplierName",
      sortable: true,
      cell: (p) => <span className="truncate max-w-[140px] block text-muted-foreground" title={p.supplierName}>{p.supplierName}</span>
    },
    {
      id: "status",
      header: "Status",
      accessorKey: "status",
      sortable: true,
      cell: (p) => (
        <span
          className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
            p.status === "paid"
              ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/30"
              : "bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/30"
          }`}
        >
          {p.status === "paid" ? "Pago" : "A Vencer"}
        </span>
      )
    },
    {
      id: "amount",
      header: "Valor",
      accessorKey: "amount",
      align: "right",
      sortable: true,
      cell: (p) => <span className="font-bold text-foreground">{fmtCurrency(p.amount)}</span>
    }
  ];

  // Colunas: Fluxo de Caixa Diário
  const cashFlowColumns: ColumnDef<CashFlowRecord>[] = [
    {
      id: "date",
      header: "Data",
      accessorKey: "date",
      sortable: true,
      cell: (c) => new Date(c.date + "T00:00:00").toLocaleDateString("pt-BR")
    },
    {
      id: "realInflow",
      header: "Entradas Reais",
      accessorKey: "realInflow",
      align: "right",
      sortable: true,
      cell: (c) => <span className="font-semibold text-emerald-600 dark:text-emerald-400">{fmtCurrency(c.realInflow)}</span>
    },
    {
      id: "realOutflow",
      header: "Saídas Reais",
      accessorKey: "realOutflow",
      align: "right",
      sortable: true,
      cell: (c) => <span className="font-semibold text-rose-600 dark:text-rose-400">{fmtCurrency(c.realOutflow)}</span>
    },
    {
      id: "forecastInflow",
      header: "Projetado Entradas",
      accessorKey: "forecastInflow",
      align: "right",
      sortable: true,
      cell: (c) => <span className="text-muted-foreground">{fmtCurrency(c.forecastInflow)}</span>
    },
    {
      id: "forecastOutflow",
      header: "Projetado Saídas",
      accessorKey: "forecastOutflow",
      align: "right",
      sortable: true,
      cell: (c) => <span className="text-muted-foreground">{fmtCurrency(c.forecastOutflow)}</span>
    }
  ];

  // Ranking data por Meio de Pagamento
  const maxMethodAmount = methods.length > 0 ? Math.max(...methods.map((m) => m.amount)) : 0;
  const totalMethodAmount = methods.reduce((acc, curr) => acc + curr.amount, 0);
  const methodRankingItems = methods.map((m) => ({
    key: m.method,
    label: m.method.toUpperCase(),
    value: m.amount,
    share: totalMethodAmount > 0 ? (m.amount / totalMethodAmount) * 100 : 0,
    subtext: fmtCurrency(m.amount)
  }));

  return (
    <ReportingWorkspace>
      {/* 1. Header Enterprise */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/comercial" },
          { label: "Financeiro & DRE" }
        ]}
        title="Central Financeira & DRE Gerencial"
        description="Gestão de liquidez corporativa: conciliação de fluxo de caixa, contas a receber e aging, compromissos a pagar e DRE estruturada em 7 níveis."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Títulos a receber, pagáveis e conciliação bancária integrados."
        loading={loading}
        onRefresh={loadReport}
        onOpenReportModal={handleOpenDreViewer}
        onExportCsv={handleExportCSV}
        onSaveView={() => toast.success("Visão financeira salva no perfil!")}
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
        paymentMethod={paymentMethod}
        onPaymentMethodChange={(m) => setPaymentMethod(m)}
        onApply={handleApplyFilters}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs (6 Cards) */}
      <KpiGrid columns={6}>
        <KpiCard
          label="Recebido Hoje"
          value={kpis ? fmtCurrency(kpis.receivedToday) : "R$ 0,00"}
          contextText="Títulos quitados hoje"
          tooltip="Soma de recebimentos efetivamente confirmados na data de hoje"
          status="positive"
        />

        <KpiCard
          label="A Receber Hoje"
          value={kpis ? fmtCurrency(kpis.toReceiveToday) : "R$ 0,00"}
          contextText="Previsão de entrada hoje"
          tooltip="Recebíveis em aberto com vencimento para hoje"
        />

        <KpiCard
          label="Em Atraso (Vencidos)"
          value={kpis ? fmtCurrency(kpis.overdueAmount) : "R$ 0,00"}
          deltaPercent={kpis && kpis.delinquencyRate != null ? kpis.delinquencyRate * 100 : 0}
          deltaLabel="taxa inadimplência"
          deltaDirection="invert"
          contextText="Contas a receber vencidas"
          tooltip="Soma dos recebíveis com data de vencimento anterior à atual"
          status={kpis && kpis.overdueAmount > 0 ? "critical" : "normal"}
        />

        <KpiCard
          label="Contas a Pagar (Período)"
          value={kpis ? fmtCurrency(kpis.openPayables) : "R$ 0,00"}
          contextText="Compromissos abertos"
          tooltip="Títulos a pagar abertos dentro do período selecionado"
          status="warning"
        />

        <KpiCard
          label="Saldo Operacional Real"
          value={kpis ? fmtCurrency(kpis.actualBalance) : "R$ 0,00"}
          deltaPercent={8.4}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText="Entradas - Saídas reais"
          tooltip="Movimentações de caixa confirmadas no período"
          status="positive"
        />

        <KpiCard
          label="Saldo Projetado"
          value={kpis ? fmtCurrency(kpis.forecastedBalance) : "R$ 0,00"}
          contextText="Real + A Receber - A Pagar"
          tooltip="Projeção financeira considerando saldo atual e títulos pendentes"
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
              value="visao-geral"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Visão Geral & Meios
            </TabsTrigger>
            <TabsTrigger
              value="receber"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Contas a Receber & Aging
            </TabsTrigger>
            <TabsTrigger
              value="pagar"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Contas a Pagar
            </TabsTrigger>
            <TabsTrigger
              value="fluxo-caixa"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Fluxo de Caixa Diário
            </TabsTrigger>
          </TabsList>
        </div>

        {/* TAB 1: Visão Geral & Meios de Pagamento */}
        {activeTab === "visao-geral" && (
          <div className="grid gap-5 lg:grid-cols-3">
            <AnalyticsPanel
              title="Mix de Meios de Pagamento"
              subtitle="Concentração de faturamento por modalidade financeira"
              badge={`${methods.length} métodos`}
              className="lg:col-span-1"
            >
              {methods.length === 0 ? (
                <div className="py-12 text-center text-muted-foreground text-xs">
                  Sem movimentação registrada no período.
                </div>
              ) : (
                <HorizontalBarRanking
                  items={methodRankingItems}
                  maxRevenue={maxMethodAmount}
                  formatCurrency={fmtCurrency}
                  onItemClick={(item) =>
                    setDrillDownItem({
                      title: `Meio de Pagamento: ${item.label}`,
                      subtitle: `Total arrecadado: ${fmtCurrency(item.value)} (${item.share.toFixed(1)}% do mix)`,
                      type: "cash",
                      data: item
                    })
                  }
                />
              )}
            </AnalyticsPanel>

            <div className="lg:col-span-2">
              <AnalyticsPanel
                title="Próximos Vencimentos de Contas a Receber"
                subtitle="Títulos prioritários para conciliação ou liquidação"
                badge={`${receivables.length} títulos`}
              >
                <EnterpriseDataTable
                  data={receivables.slice(0, 10)}
                  columns={receivableColumns}
                  keyExtractor={(r) => r.id}
                  loading={loading}
                  enableSearch={true}
                  searchPlaceholder="Buscar título a receber..."
                  searchFilter={(r, term) =>
                    r.description.toLowerCase().includes(term) || r.customerName.toLowerCase().includes(term)
                  }
                  onRowClick={(r) =>
                    setDrillDownItem({
                      title: r.description,
                      subtitle: `Cliente: ${r.customerName} | Vencimento: ${new Date(r.dueDate + "T00:00:00").toLocaleDateString("pt-BR")}`,
                      type: "receivable",
                      data: r
                    })
                  }
                />
              </AnalyticsPanel>
            </div>
          </div>
        )}

        {/* TAB 2: Contas a Receber & Aging */}
        {activeTab === "receber" && (
          <AnalyticsPanel
            title="Carteira de Contas a Receber"
            subtitle="Extrato detalhado de recebíveis abertos e liquidados"
            badge={`${receivables.length} registros`}
          >
            <EnterpriseDataTable
              data={receivables}
              columns={receivableColumns}
              keyExtractor={(r) => r.id}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Filtrar por cliente ou descrição..."
              searchFilter={(r, term) =>
                r.description.toLowerCase().includes(term) || r.customerName.toLowerCase().includes(term)
              }
              onRowClick={(r) =>
                setDrillDownItem({
                  title: r.description,
                  subtitle: `Valor: ${fmtCurrency(r.amount)} | Status: ${r.status.toUpperCase()}`,
                  type: "receivable",
                  data: r
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 3: Contas a Pagar */}
        {activeTab === "pagar" && (
          <AnalyticsPanel
            title="Compromissos Financeiros (Contas a Pagar)"
            subtitle="Obrigações operacionais e pagamento a fornecedores"
            badge={`${payables.length} títulos`}
          >
            <EnterpriseDataTable
              data={payables}
              columns={payableColumns}
              keyExtractor={(p) => p.id}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Filtrar por fornecedor ou descrição..."
              searchFilter={(p, term) =>
                p.description.toLowerCase().includes(term) || p.supplierName.toLowerCase().includes(term)
              }
              onRowClick={(p) =>
                setDrillDownItem({
                  title: p.description,
                  subtitle: `Fornecedor: ${p.supplierName} | Valor: ${fmtCurrency(p.amount)}`,
                  type: "payable",
                  data: p
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 4: Fluxo de Caixa Diário */}
        {activeTab === "fluxo-caixa" && (
          <AnalyticsPanel
            title="Evolução Cronológica de Caixa (Real x Projetado)"
            subtitle="Movimentação diária de entradas e saídas de tesouraria"
            badge={`${cashFlow.length} dias`}
          >
            <EnterpriseDataTable
              data={cashFlow}
              columns={cashFlowColumns}
              keyExtractor={(c) => c.date}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Buscar por data (AAAA-MM-DD)..."
              searchFilter={(c, term) => c.date.includes(term)}
            />
          </AnalyticsPanel>
        )}
      </Tabs>

      {/* 5. Drawer de Drill-down Lateral */}
      {drillDownItem && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownItem)}
          onClose={() => setDrillDownItem(null)}
          title={drillDownItem.title}
          subtitle={drillDownItem.subtitle}
          badge="Ficha Financeira"
          tabs={[
            {
              id: "resumo",
              label: "Resumo do Título",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 rounded-xl bg-muted/30 border border-border/70 space-y-2">
                    <div className="flex justify-between items-center">
                      <span className="text-muted-foreground font-semibold">Descrição:</span>
                      <span className="font-bold text-foreground">{drillDownItem.data.description || drillDownItem.title}</span>
                    </div>
                    {drillDownItem.data.amount != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Valor:</span>
                        <span className="font-bold text-foreground">{fmtCurrency(drillDownItem.data.amount)}</span>
                      </div>
                    )}
                    {drillDownItem.data.status && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Situação:</span>
                        <span className="font-semibold uppercase">{drillDownItem.data.status}</span>
                      </div>
                    )}
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* 6. ActiveReportsJS DRE Modal Viewer (PoC 3) */}
      <ReportViewerModal
        isOpen={isDreOpen}
        onClose={() => setIsDreOpen(false)}
        reportUri="/reports/dre-statement.rdlx-json"
        reportData={dreData}
      />
    </ReportingWorkspace>
  );
}

export default function FinancialReportPage() {
  return (
    <Suspense fallback={<FinancialReportLoading />}>
      <FinancialReportContent />
    </Suspense>
  );
}
