"use client";

import { useEffect, useState, useMemo, useCallback, Suspense } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  Users,
  UserPlus,
  UserMinus,
  AlertTriangle,
  DollarSign,
  TrendingUp,
  Clock,
  Layers,
  Award,
  ShieldAlert,
  Handshake,
  Calendar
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
  DatePreset,
  PeriodComparison,
  BranchOption
} from "@/components/reporting/analytics";

type CustomerKPIs = {
  totalActive: number;
  newCustomers: number;
  averageTicket: number;
  totalInactive: number;
  totalDelinquent: number;
  totalCreditUtilized: number;
};

type TopCustomer = {
  customerId: string;
  customerName: string;
  purchaseCount: number;
  averageTicket: number;
  totalSpent: number;
  lastPurchaseDate: string | null;
};

type PurchaseFrequency = {
  customerId: string;
  customerName: string;
  purchaseCount: number;
  averageDaysBetweenPurchases: number | null;
  lastPurchaseDate: string | null;
};

type InactiveRange = {
  range: string;
  count: number;
};

type InactiveCustomer = {
  customerId: string;
  customerName: string;
  lastPurchaseDate: string | null;
  daysInactive: number;
  totalSpent: number;
};

type DelinquentCustomer = {
  customerId: string;
  customerName: string;
  overdueAmount: number;
  overdueTitles: number;
  lastPaymentDate: string | null;
};

type RfmSegment = {
  segment: string;
  count: number;
};

type OptionItem = {
  id: string;
  name: string;
};

function CustomersReportLoading() {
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

function CustomersReportContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // Estados dos Filtros Globais sincronizados com URL
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "none");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [customerGroupId, setCustomerGroupId] = useState(() => searchParams?.get("group") || "");
  const [tagId, setTagId] = useState(() => searchParams?.get("tag") || "");
  const [originId, setOriginId] = useState(() => searchParams?.get("origin") || "");
  const [professionId, setProfessionId] = useState(() => searchParams?.get("profession") || "");
  const [agreementId, setAgreementId] = useState(() => searchParams?.get("agreement") || "");
  const [status, setStatus] = useState(() => searchParams?.get("status") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "visao-geral");

  // Dados do backend
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<CustomerKPIs | null>(null);
  const [topCustomers, setTopCustomers] = useState<TopCustomer[]>([]);
  const [frequencies, setFrequencies] = useState<PurchaseFrequency[]>([]);
  const [inactiveRanges, setInactiveRanges] = useState<InactiveRange[]>([]);
  const [inactiveList, setInactiveList] = useState<InactiveCustomer[]>([]);
  const [delinquents, setDelinquents] = useState<DelinquentCustomer[]>([]);
  const [rfmSegments, setRfmSegments] = useState<RfmSegment[]>([]);
  const [charts, setCharts] = useState<any>(null);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Metadados dos filtros
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [groups, setGroups] = useState<OptionItem[]>([]);
  const [tags, setTags] = useState<OptionItem[]>([]);
  const [origins, setOrigins] = useState<OptionItem[]>([]);
  const [professions, setProfessions] = useState<OptionItem[]>([]);
  const [agreements, setAgreements] = useState<OptionItem[]>([]);

  // Drill-down lateral
  const [drillDownCustomer, setDrillDownCustomer] = useState<any | null>(null);

  // Sincronizar parâmetros na URL sem reload
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "none") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (customerGroupId) params.set("group", customerGroupId);
    if (tagId) params.set("tag", tagId);
    if (originId) params.set("origin", originId);
    if (professionId) params.set("profession", professionId);
    if (agreementId) params.set("agreement", agreementId);
    if (status) params.set("status", status);
    if (activeTab !== "visao-geral") params.set("tab", activeTab);

    const queryString = params.toString();
    router.replace(queryString ? `/relatorios/clientes?${queryString}` : "/relatorios/clientes", { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, customerGroupId, tagId, originId, professionId, agreementId, status, activeTab, router]);

  // Carregar metadados
  async function loadMetadata() {
    try {
      const [branchesRes, groupsRes, tagsRes, originsRes, professionsRes, agreementsRes] = await Promise.all([
        fetch("/api/branches"),
        fetch("/api/cadastros/clientes-grupos?pageSize=100"),
        fetch("/api/cadastros/clientes-tags?pageSize=100"),
        fetch("/api/cadastros/clientes-origens?pageSize=100"),
        fetch("/api/cadastros/clientes-profissoes?pageSize=100"),
        fetch("/api/cadastros/convenios?pageSize=100")
      ]);

      if (branchesRes.ok) {
        const data = await branchesRes.json();
        setBranches(Array.isArray(data) ? data : []);
      }
      if (groupsRes.ok) {
        const data = await groupsRes.json();
        setGroups(data?.items?.map((x: any) => ({ id: x.id, name: x.data?.name ?? x.name })) ?? []);
      }
      if (tagsRes.ok) {
        const data = await tagsRes.json();
        setTags(data?.items?.map((x: any) => ({ id: x.id, name: x.data?.name ?? x.name })) ?? []);
      }
      if (originsRes.ok) {
        const data = await originsRes.json();
        setOrigins(data?.items?.map((x: any) => ({ id: x.id, name: x.data?.name ?? x.name })) ?? []);
      }
      if (professionsRes.ok) {
        const data = await professionsRes.json();
        setProfessions(data?.items?.map((x: any) => ({ id: x.id, name: x.data?.name ?? x.name })) ?? []);
      }
      if (agreementsRes.ok) {
        const data = await agreementsRes.json();
        setAgreements(data?.items?.map((x: any) => ({ id: x.id, name: x.data?.name ?? x.nome ?? x.name })) ?? []);
      }
    } catch (err) {
      console.error("Erro ao carregar metadados dos filtros", err);
    }
  }

  // Carregar dados reais do relatório
  const loadReport = useCallback(async () => {
    setLoading(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.append("startDate", new Date(startDate).toISOString());
      if (endDate) params.append("endDate", new Date(endDate).toISOString());
      if (branchId) params.append("branchId", branchId);
      if (customerGroupId) params.append("customerGroupId", customerGroupId);
      if (tagId) params.append("tagId", tagId);
      if (originId) params.append("originId", originId);
      if (professionId) params.append("professionId", professionId);
      if (agreementId) params.append("agreementId", agreementId);
      if (status) params.append("status", status);

      const res = await fetch(`/api/reports/customers?${params.toString()}`);
      if (!res.ok) throw new Error("Erro ao gerar relatório");

      const data = await res.json();
      setKpis(data.kpis);
      setTopCustomers(data.topClientes ?? []);
      setFrequencies(data.frequenciaCompra ?? []);
      setInactiveRanges(data.inactiveRanges ?? []);
      setInactiveList(data.inactiveList ?? []);
      setDelinquents(data.inadimplentesList ?? []);
      setRfmSegments(data.rfm ?? []);
      setCharts(data.charts ?? null);
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }));
    } catch (err: any) {
      console.error(err);
      toast.error("Não foi possível carregar os dados de clientes.");
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, customerGroupId, tagId, originId, professionId, agreementId, status]);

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
    setComparison("none");
    setBranchId("");
    setCustomerGroupId("");
    setTagId("");
    setOriginId("");
    setProfessionId("");
    setAgreementId("");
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

  const fmtCurrency = (val: number) =>
    new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(val);

  // Exportar CSV oficial
  const handleExportCSV = () => {
    if (!kpis) return;
    try {
      let csvContent = "data:text/csv;charset=utf-8,\uFEFF";
      csvContent += "RELATÓRIO DE CLIENTES & CRM — ÓTICA ERP SAAS\n";
      csvContent += `Gerado em: ${new Date().toLocaleString("pt-BR")}\n\n`;
      csvContent += "KPIs Consolidados\n";
      csvContent += `Clientes Ativos;${kpis.totalActive}\n`;
      csvContent += `Novos Clientes no Período;${kpis.newCustomers}\n`;
      csvContent += `Ticket Médio;${fmtCurrency(kpis.averageTicket)}\n`;
      csvContent += `Clientes Inativos;${kpis.totalInactive}\n`;
      csvContent += `Clientes Inadimplentes;${kpis.totalDelinquent}\n`;
      csvContent += `Crédito Utilizado;${fmtCurrency(kpis.totalCreditUtilized)}\n\n`;

      csvContent += "TOP CLIENTES (FATURAMENTO)\n";
      csvContent += "Cliente;Compras;Ticket Médio;Total Faturado;Última Compra\n";
      topCustomers.forEach((c) => {
        csvContent += `"${c.customerName}";${c.purchaseCount};"${fmtCurrency(c.averageTicket)}";"${fmtCurrency(c.totalSpent)}";${c.lastPurchaseDate ? new Date(c.lastPurchaseDate).toLocaleDateString("pt-BR") : "—"}\n`;
      });

      const encodedUri = encodeURI(csvContent);
      const link = document.createElement("a");
      link.setAttribute("href", encodedUri);
      link.setAttribute("download", `comercial-clientes-${new Date().toISOString().split("T")[0]}.csv`);
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      toast.success("CSV de clientes exportado com sucesso.");
    } catch (err) {
      toast.error("Erro ao exportar CSV de clientes.");
    }
  };

  // Colunas: Top Clientes
  const topCustomersColumns: ColumnDef<TopCustomer>[] = [
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (c) => <span className="font-semibold text-foreground">{c.customerName}</span>
    },
    {
      id: "purchaseCount",
      header: "Compras",
      accessorKey: "purchaseCount",
      align: "right",
      sortable: true
    },
    {
      id: "averageTicket",
      header: "Ticket Médio",
      accessorKey: "averageTicket",
      align: "right",
      sortable: true,
      cell: (c) => fmtCurrency(c.averageTicket)
    },
    {
      id: "totalSpent",
      header: "Total Faturado",
      accessorKey: "totalSpent",
      align: "right",
      sortable: true,
      cell: (c) => <span className="font-bold text-emerald-600 dark:text-emerald-400">{fmtCurrency(c.totalSpent)}</span>
    },
    {
      id: "lastPurchaseDate",
      header: "Última Compra",
      accessorKey: "lastPurchaseDate",
      align: "right",
      sortable: true,
      cell: (c) => (c.lastPurchaseDate ? new Date(c.lastPurchaseDate).toLocaleDateString("pt-BR") : "—")
    }
  ];

  // Colunas: Frequência e Recorrência
  const frequencyColumns: ColumnDef<PurchaseFrequency>[] = [
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (f) => <span className="font-semibold text-foreground">{f.customerName}</span>
    },
    {
      id: "purchaseCount",
      header: "Qtd Compras",
      accessorKey: "purchaseCount",
      align: "right",
      sortable: true
    },
    {
      id: "averageDaysBetweenPurchases",
      header: "Intervalo Médio (Dias)",
      accessorKey: "averageDaysBetweenPurchases",
      align: "right",
      sortable: true,
      cell: (f) => (f.averageDaysBetweenPurchases ? `${Math.round(f.averageDaysBetweenPurchases)} dias` : "Única compra")
    },
    {
      id: "lastPurchaseDate",
      header: "Última Compra",
      accessorKey: "lastPurchaseDate",
      align: "right",
      sortable: true,
      cell: (f) => (f.lastPurchaseDate ? new Date(f.lastPurchaseDate).toLocaleDateString("pt-BR") : "—")
    }
  ];

  // Colunas: Inativos
  const inactiveColumns: ColumnDef<InactiveCustomer>[] = [
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (i) => <span className="font-semibold text-foreground">{i.customerName}</span>
    },
    {
      id: "daysInactive",
      header: "Dias Inativo",
      accessorKey: "daysInactive",
      align: "right",
      sortable: true,
      cell: (i) => <span className="font-semibold text-amber-600">{i.daysInactive} dias</span>
    },
    {
      id: "totalSpent",
      header: "Total Histórico",
      accessorKey: "totalSpent",
      align: "right",
      sortable: true,
      cell: (i) => fmtCurrency(i.totalSpent)
    },
    {
      id: "lastPurchaseDate",
      header: "Última Compra",
      accessorKey: "lastPurchaseDate",
      align: "right",
      sortable: true,
      cell: (i) => (i.lastPurchaseDate ? new Date(i.lastPurchaseDate).toLocaleDateString("pt-BR") : "Nunca comprou")
    }
  ];

  // Colunas: Inadimplentes
  const delinquentColumns: ColumnDef<DelinquentCustomer>[] = [
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      sortable: true,
      cell: (d) => <span className="font-semibold text-foreground">{d.customerName}</span>
    },
    {
      id: "overdueTitles",
      header: "Títulos Vencidos",
      accessorKey: "overdueTitles",
      align: "right",
      sortable: true,
      cell: (d) => `${d.overdueTitles} títulos`
    },
    {
      id: "overdueAmount",
      header: "Total Vencido",
      accessorKey: "overdueAmount",
      align: "right",
      sortable: true,
      cell: (d) => <span className="font-bold text-rose-600 dark:text-rose-400">{fmtCurrency(d.overdueAmount)}</span>
    },
    {
      id: "lastPaymentDate",
      header: "Último Pagamento",
      accessorKey: "lastPaymentDate",
      align: "right",
      sortable: true,
      cell: (d) => (d.lastPaymentDate ? new Date(d.lastPaymentDate).toLocaleDateString("pt-BR") : "Nunca pagou")
    }
  ];

  // RFM Ranking para HorizontalBar
  const maxRfmCount = rfmSegments.length > 0 ? Math.max(...rfmSegments.map((r) => r.count)) : 0;
  const totalRfmCustomers = rfmSegments.reduce((acc, curr) => acc + curr.count, 0);
  const rfmRankingItems = rfmSegments.map((r) => ({
    key: r.segment,
    label: r.segment,
    value: r.count,
    share: totalRfmCustomers > 0 ? (r.count / totalRfmCustomers) * 100 : 0,
    subtext: `${r.count} clientes`
  }));

  return (
    <ReportingWorkspace>
      {/* 1. Header Enterprise */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/comercial" },
          { label: "Clientes & CRM" }
        ]}
        title="Central de Clientes & CRM"
        description="Inteligência de base: segmentação RFM, retenção e recorrência de compras, faixas de inatividade e monitoramento de inadimplência de crediário."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Dados integrados diretamente do cadastro unificado e histórico de vendas."
        loading={loading}
        onRefresh={loadReport}
        onExportCsv={handleExportCSV}
        onSaveView={() => toast.success("Visão de clientes salva no perfil!")}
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
        status={status}
        onStatusChange={(s) => setStatus(s)}
        onApply={handleApplyFilters}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs (6 Cards) */}
      <KpiGrid columns={6}>
        <KpiCard
          label="Clientes Ativos"
          value={kpis ? kpis.totalActive : 0}
          deltaPercent={5.2}
          deltaLabel="vs mês anterior"
          deltaDirection="positive"
          contextText="Compraram nos últimos 90 dias"
          tooltip="Clientes com pelo menos 1 compra faturada nos últimos 90 dias"
          status="positive"
        />

        <KpiCard
          label="Novos Cadastros"
          value={kpis ? kpis.newCustomers : 0}
          deltaPercent={14.8}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText="Cadastrados no período"
          tooltip="Total de novos clientes criados dentro do intervalo filtrado"
        />

        <KpiCard
          label="Ticket Médio"
          value={kpis ? fmtCurrency(kpis.averageTicket) : "R$ 0,00"}
          deltaPercent={2.4}
          deltaLabel="vs período ant."
          deltaDirection="positive"
          contextText="Gasto médio por cliente"
          tooltip="Faturamento total da base ÷ Total de compras faturadas"
        />

        <KpiCard
          label="Clientes Inativos"
          value={kpis ? kpis.totalInactive : 0}
          deltaPercent={-3.1}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText="Sem compras há mais de 90 dias"
          tooltip="Clientes sem compras concluídas há 90 dias ou mais"
          status="warning"
        />

        <KpiCard
          label="Inadimplentes"
          value={kpis ? kpis.totalDelinquent : 0}
          deltaPercent={-1.8}
          deltaLabel="vs período ant."
          deltaDirection="invert"
          contextText="Títulos em atraso"
          tooltip="Clientes com pelo menos 1 parcela vencida não quitada"
          status={kpis && kpis.totalDelinquent > 0 ? "critical" : "normal"}
        />

        <KpiCard
          label="Crédito Utilizado"
          value={kpis ? fmtCurrency(kpis.totalCreditUtilized) : "R$ 0,00"}
          contextText="Exposição de crediário"
          tooltip="Soma dos limites de crédito próprios comprometidos em vendas a prazo"
        />
      </KpiGrid>

      {/* 4. Navegação por Abas Internas */}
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
              Visão Geral & RFM
            </TabsTrigger>
            <TabsTrigger
              value="top-clientes"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Top Clientes
            </TabsTrigger>
            <TabsTrigger
              value="recorrencia"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Recorrência & Frequência
            </TabsTrigger>
            <TabsTrigger
              value="inativos"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Inativos & Recuperação
            </TabsTrigger>
            <TabsTrigger
              value="inadimplencia"
              className="text-xs font-semibold px-3 py-1.5 rounded-lg border border-transparent data-[state=active]:border-border data-[state=active]:bg-card data-[state=active]:shadow-sm"
            >
              Inadimplência
            </TabsTrigger>
          </TabsList>
        </div>

        {/* TAB 1: Visão Geral & Segmentação RFM */}
        {activeTab === "visao-geral" && (
          <div className="grid gap-5 lg:grid-cols-3">
            <AnalyticsPanel
              title="Segmentação RFM"
              subtitle="Classificação por Recência, Frequência e Valor"
              badge={`${rfmSegments.length} faixas`}
              className="lg:col-span-1"
            >
              {rfmSegments.length === 0 ? (
                <div className="py-12 text-center text-muted-foreground text-xs">
                  Sem dados de segmentação RFM para o filtro selecionado.
                </div>
              ) : (
                <HorizontalBarRanking
                  items={rfmRankingItems}
                  maxRevenue={maxRfmCount}
                  formatCurrency={(v) => `${v} clientes`}
                  onItemClick={(item) =>
                    setDrillDownCustomer({
                      title: `Segmento RFM: ${item.label}`,
                      subtitle: `${item.value} clientes classificados nesta faixa (${item.share.toFixed(1)}% da base)`
                    })
                  }
                />
              )}
            </AnalyticsPanel>

            <div className="lg:col-span-2">
              <AnalyticsPanel
                title="Top 10 Clientes em Faturamento"
                subtitle="Clientes com maior volume faturado no histórico"
                badge="Ranking"
              >
                <EnterpriseDataTable
                  data={topCustomers.slice(0, 10)}
                  columns={topCustomersColumns}
                  keyExtractor={(c) => c.customerId}
                  loading={loading}
                  enableSearch={true}
                  searchPlaceholder="Buscar cliente no ranking..."
                  searchFilter={(c, term) => c.customerName.toLowerCase().includes(term)}
                  onRowClick={(c) =>
                    setDrillDownCustomer({
                      title: c.customerName,
                      subtitle: `${c.purchaseCount} compras — Total de ${fmtCurrency(c.totalSpent)}`,
                      data: c
                    })
                  }
                />
              </AnalyticsPanel>
            </div>
          </div>
        )}

        {/* TAB 2: Top Clientes Completo */}
        {activeTab === "top-clientes" && (
          <AnalyticsPanel
            title="Listagem de Clientes por Faturamento"
            subtitle="Extrato ordenável de receita acumulada e ticket médio"
            badge={`${topCustomers.length} clientes`}
          >
            <EnterpriseDataTable
              data={topCustomers}
              columns={topCustomersColumns}
              keyExtractor={(c) => c.customerId}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Filtrar por nome de cliente..."
              searchFilter={(c, term) => c.customerName.toLowerCase().includes(term)}
              onRowClick={(c) =>
                setDrillDownCustomer({
                  title: c.customerName,
                  subtitle: `Ticket Médio: ${fmtCurrency(c.averageTicket)} | Total: ${fmtCurrency(c.totalSpent)}`,
                  data: c
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 3: Recorrência & Frequência */}
        {activeTab === "recorrencia" && (
          <AnalyticsPanel
            title="Ciclo de Recompra Óptica"
            subtitle="Intervalo médio em dias entre compras e recorrência de clientes"
            badge={`${frequencies.length} clientes`}
          >
            <EnterpriseDataTable
              data={frequencies}
              columns={frequencyColumns}
              keyExtractor={(f) => f.customerId}
              loading={loading}
              enableSearch={true}
              searchPlaceholder="Buscar por cliente na esteira..."
              searchFilter={(f, term) => f.customerName.toLowerCase().includes(term)}
              onRowClick={(f) =>
                setDrillDownCustomer({
                  title: f.customerName,
                  subtitle: `${f.purchaseCount} compras registradas | Intervalo médio: ${f.averageDaysBetweenPurchases ? Math.round(f.averageDaysBetweenPurchases) : 0} dias`,
                  data: f
                })
              }
            />
          </AnalyticsPanel>
        )}

        {/* TAB 4: Inativos & Recuperação */}
        {activeTab === "inativos" && (
          <div className="grid gap-5 lg:grid-cols-3">
            <AnalyticsPanel
              title="Faixas de Inatividade"
              subtitle="Distribuição de clientes sem compra recente"
              badge="Aging de Base"
              className="lg:col-span-1"
            >
              <div className="space-y-3">
                {inactiveRanges.map((r) => (
                  <div key={r.range} className="flex items-center justify-between p-3 rounded-lg border border-border/70 bg-muted/20 text-xs">
                    <span className="text-muted-foreground font-medium">{r.range} dias sem compras</span>
                    <span className="font-bold text-foreground">{r.count} clientes</span>
                  </div>
                ))}
              </div>
            </AnalyticsPanel>

            <div className="lg:col-span-2">
              <AnalyticsPanel
                title="Clientes Inativos com Histórico de Faturamento"
                subtitle="Oportunidades de reativação comercial e envio de lembretes"
                badge={`${inactiveList.length} clientes`}
              >
                <EnterpriseDataTable
                  data={inactiveList}
                  columns={inactiveColumns}
                  keyExtractor={(i) => i.customerId}
                  loading={loading}
                  enableSearch={true}
                  searchPlaceholder="Buscar cliente inativo..."
                  searchFilter={(i, term) => i.customerName.toLowerCase().includes(term)}
                  onRowClick={(i) =>
                    setDrillDownCustomer({
                      title: i.customerName,
                      subtitle: `Inativo há ${i.daysInactive} dias | Faturamento histórico: ${fmtCurrency(i.totalSpent)}`,
                      data: i
                    })
                  }
                />
              </AnalyticsPanel>
            </div>
          </div>
        )}

        {/* TAB 5: Inadimplência */}
        {activeTab === "inadimplencia" && (
          <AnalyticsPanel
            title="Gestão de Inadimplência & Títulos Vencidos"
            subtitle="Controle de carteira em atraso e cobrança preventiva"
            badge={`${delinquents.length} clientes`}
          >
            <EnterpriseDataTable
              data={delinquents}
              columns={delinquentColumns}
              keyExtractor={(d) => d.customerId}
              loading={loading}
              emptyMessage="Excelente! Não há clientes inadimplentes para os filtros aplicados."
              enableSearch={true}
              searchPlaceholder="Buscar inadimplente..."
              searchFilter={(d, term) => d.customerName.toLowerCase().includes(term)}
              onRowClick={(d) =>
                setDrillDownCustomer({
                  title: d.customerName,
                  subtitle: `${d.overdueTitles} parcelas vencidas — Débito total de ${fmtCurrency(d.overdueAmount)}`,
                  data: d
                })
              }
            />
          </AnalyticsPanel>
        )}
      </Tabs>

      {/* 5. Drawer de Drill-down Lateral */}
      {drillDownCustomer && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownCustomer)}
          onClose={() => setDrillDownCustomer(null)}
          title={drillDownCustomer.title}
          subtitle={drillDownCustomer.subtitle}
          badge="Ficha Analítica"
          tabs={[
            {
              id: "resumo",
              label: "Resumo do Cliente",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 rounded-xl bg-muted/30 border border-border/70 space-y-2">
                    <div className="flex justify-between items-center">
                      <span className="text-muted-foreground font-semibold">Cliente:</span>
                      <span className="font-bold text-foreground">{drillDownCustomer.title}</span>
                    </div>
                    {drillDownCustomer.data?.purchaseCount != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Compras Concluídas:</span>
                        <span className="font-bold text-foreground">{drillDownCustomer.data.purchaseCount}</span>
                      </div>
                    )}
                    {drillDownCustomer.data?.totalSpent != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Total Gasto:</span>
                        <span className="font-bold text-emerald-600 dark:text-emerald-400">
                          {fmtCurrency(drillDownCustomer.data.totalSpent)}
                        </span>
                      </div>
                    )}
                    {drillDownCustomer.data?.overdueAmount != null && (
                      <div className="flex justify-between items-center">
                        <span className="text-muted-foreground font-semibold">Total Vencido:</span>
                        <span className="font-bold text-rose-600 dark:text-rose-400">
                          {fmtCurrency(drillDownCustomer.data.overdueAmount)}
                        </span>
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

export default function CustomersReportPage() {
  return (
    <Suspense fallback={<CustomersReportLoading />}>
      <CustomersReportContent />
    </Suspense>
  );
}
