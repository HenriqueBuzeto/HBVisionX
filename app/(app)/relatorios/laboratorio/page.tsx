"use client";

import { useEffect, useState, useMemo, useCallback } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  Wrench,
  Clock,
  CheckCircle2,
  AlertOctagon,
  RotateCcw,
  Sparkles,
  Layers,
  ChevronRight,
  ExternalLink,
  ShieldCheck,
  Building2,
  Glasses,
  Flame,
  Search,
  Filter
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  ReportingWorkspace,
  ReportingHeader,
  GlobalReportFilters,
  KpiGrid,
  KpiCard,
  EnterpriseDataTable,
  ColumnDef,
  AnalyzeBySelector,
  AnalyticsPanel,
  HorizontalBarRanking,
  DrillDownDrawer,
  DatePreset,
  PeriodComparison,
  BranchOption
} from "@/components/reporting/analytics";

import { Suspense } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { Badge } from "@/components/ui/badge";
import { formatBRL } from "@/lib/finance/money";

interface OsReportKpis {
  totalOrders: number;
  openOrders: number;
  inLabOrders: number;
  readyForDeliveryOrders: number;
  overdueOrders: number;
  deliveredOrders: number;
  remakeOrders: number;
  remakeRate: number;
  totalRemakeCost: number | null;
  canViewCost: boolean;
  avgCycleDays: number;
  totalInspections: number;
  inspectionApprovalRate: number;
}

interface StatusDistributionItem {
  status: string;
  count: number;
  percentage: number;
}

interface AgingDistribution {
  today: number;
  oneToTwoDays: number;
  threeToFiveDays: number;
  sixToTenDays: number;
  moreThanTenDays: number;
}

interface RemakeReasonItem {
  reason: string;
  count: number;
  percentage: number;
}

interface OpticalMixGroup {
  types: Array<{ key: string; count: number }>;
  indices: Array<{ key: string; count: number }>;
  treatments: Array<{ key: string; count: number }>;
  manufacturers: Array<{ key: string; count: number }>;
}

interface LabPerformanceItem {
  labId: string;
  labName: string;
  totalOrders: number;
  overdueOrders: number;
  remakeOrders: number;
  remakeRate: number;
  averageDays: number;
}

interface OsListItem {
  id: string;
  orderNumber: string;
  branchId: string;
  branchName: string;
  customerId: string;
  customerName: string;
  sellerName: string;
  status: string;
  createdAt: string;
  expectedDeliveryAt: string | null;
  deliveredAt: string | null;
  isOverdue: boolean;
  daysOpen: number;
  labName: string | null;
  remakeCount: number;
  inspectionCount: number;
  hasOpenIssue: boolean;
  netAmount: number;
}

function LaboratoryAnalyticsLoading() {
  return (
    <div className="space-y-5 p-6 max-w-[1700px] mx-auto">
      <Skeleton className="h-12 w-1/3 rounded-xl" />
      <Skeleton className="h-10 w-full rounded-xl" />
      <div className="grid grid-cols-6 gap-3">
        {Array.from({ length: 6 }).map((_, i) => (
          <Skeleton key={i} className="h-24 rounded-xl" />
        ))}
      </div>
      <Skeleton className="h-96 w-full rounded-xl" />
    </div>
  );
}

const STATUS_LABELS: Record<string, { label: string; badgeVariant: "default" | "secondary" | "destructive" | "outline" }> = {
  DRAFT: { label: "Rascunho", badgeVariant: "outline" },
  AWAITING_FRAME: { label: "Aguardando Armação", badgeVariant: "secondary" },
  READY_FOR_LAB: { label: "Pronto para Envio", badgeVariant: "secondary" },
  SENT_TO_LAB: { label: "No Laboratório", badgeVariant: "default" },
  IN_PRODUCTION: { label: "Em Produção", badgeVariant: "default" },
  RECEIVED_FROM_LAB: { label: "Recebido do Lab", badgeVariant: "secondary" },
  IN_INSPECTION: { label: "Em Inspeção", badgeVariant: "secondary" },
  READY_FOR_DELIVERY: { label: "Pronto p/ Entrega", badgeVariant: "default" },
  DELIVERED: { label: "Entregue", badgeVariant: "outline" },
  ON_HOLD: { label: "Em Espera (Hold)", badgeVariant: "destructive" },
  REMAKE: { label: "Refazimento / Retrabalho", badgeVariant: "destructive" },
  CANCELED: { label: "Cancelada", badgeVariant: "outline" }
};

function LaboratoryAnalyticsContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // URL State
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [comparison, setComparison] = useState<PeriodComparison>(() => (searchParams?.get("compare") as PeriodComparison) || "none");
  const [branchId, setBranchId] = useState(() => searchParams?.get("branch") || "");
  const [status, setStatus] = useState(() => searchParams?.get("status") || "");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "visao-geral");

  // Data states
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<OsReportKpis | null>(null);
  const [statusDistribution, setStatusDistribution] = useState<StatusDistributionItem[]>([]);
  const [aging, setAging] = useState<AgingDistribution | null>(null);
  const [remakeReasons, setRemakeReasons] = useState<RemakeReasonItem[]>([]);
  const [opticalMix, setOpticalMix] = useState<OpticalMixGroup | null>(null);
  const [labPerformance, setLabPerformance] = useState<LabPerformanceItem[]>([]);
  const [orders, setOrders] = useState<OsListItem[]>([]);
  const [branches, setBranches] = useState<BranchOption[]>([]);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");
  const [drillDownOrder, setDrillDownOrder] = useState<OsListItem | null>(null);

  // Sync URL state
  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (comparison !== "none") params.set("compare", comparison);
    if (branchId) params.set("branch", branchId);
    if (status) params.set("status", status);
    if (activeTab !== "visao-geral") params.set("tab", activeTab);

    router.replace(`/relatorios/laboratorio?${params.toString()}`, { scroll: false });
  }, [startDate, endDate, preset, comparison, branchId, status, activeTab, router]);

  // Load backend branches
  useEffect(() => {
    async function loadBranches() {
      try {
        const res = await fetch("/api/branches");
        if (res.ok) {
          const data = await res.json();
          if (Array.isArray(data)) {
            setBranches(data.map((b: any) => ({ id: b.id, name: b.name })));
          }
        }
      } catch (err) {
        console.error("Falha ao carregar filiais para filtro:", err);
      }
    }
    loadBranches();
  }, []);

  // Fetch report data
  const fetchData = useCallback(async () => {
    setLoading(true);
    try {
      const q = new URLSearchParams();
      if (startDate) q.set("startDate", startDate);
      if (endDate) q.set("endDate", endDate);
      if (branchId) q.set("branchId", branchId);
      if (status) q.set("status", status);

      const res = await fetch(`/api/reports/os?${q.toString()}`);
      if (!res.ok) {
        if (res.status === 403) {
          toast.error("Acesso não autorizado ao relatório de OS/Laboratório.");
          return;
        }
        throw new Error("Erro na resposta da API de relatórios");
      }

      const data = await res.json();
      setKpis(data.Kpis || data.kpis || null);
      setStatusDistribution(data.StatusDistribution || data.statusDistribution || []);
      setAging(data.Aging || data.aging || null);
      setRemakeReasons(data.RemakeReasons || data.remakeReasons || []);
      setOpticalMix(data.OpticalMix || data.opticalMix || null);
      setLabPerformance(data.LaboratoryPerformance || data.laboratoryPerformance || []);
      setOrders(data.Orders || data.orders || []);
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit", second: "2-digit" }));
    } catch (err) {
      console.error("Erro ao carregar dados analíticos da OS:", err);
      toast.error("Falha ao atualizar dados analíticos do Laboratório.");
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate, branchId, status]);

  useEffect(() => {
    fetchData();
  }, [fetchData]);

  const handleDateChange = (start: string, end: string, newPreset: DatePreset) => {
    setStartDate(start);
    setEndDate(end);
    setPreset(newPreset);
    syncUrlParams();
  };

  const handleClearFilters = () => {
    setStartDate("");
    setEndDate("");
    setPreset("last30days");
    setComparison("none");
    setBranchId("");
    setStatus("");
    syncUrlParams();
  };

  // Table Columns for Backlog & Orders
  const orderColumns: ColumnDef<OsListItem>[] = useMemo(() => [
    {
      id: "orderNumber",
      header: "OS #",
      accessorKey: "orderNumber",
      cell: (row) => (
        <div className="flex items-center gap-1.5 font-mono text-xs font-semibold text-primary">
          <span>{row.orderNumber}</span>
          <button
            onClick={() => router.push(`/laboratorio/ordens-servico?os=${row.orderNumber}`)}
            title="Investigar OS operacional"
            className="text-muted-foreground hover:text-foreground transition-colors"
          >
            <ExternalLink className="w-3 h-3" />
          </button>
        </div>
      )
    },
    {
      id: "customerName",
      header: "Cliente",
      accessorKey: "customerName",
      cell: (row) => <span className="font-medium truncate max-w-[150px] inline-block">{row.customerName}</span>
    },
    {
      id: "branchName",
      header: "Filial",
      accessorKey: "branchName",
      cell: (row) => <span className="text-muted-foreground">{row.branchName}</span>
    },
    {
      id: "status",
      header: "Status Atual",
      accessorKey: "status",
      cell: (row) => {
        const conf = STATUS_LABELS[row.status] || { label: row.status, badgeVariant: "outline" };
        return (
          <Badge variant={conf.badgeVariant} className="text-[10px] px-1.5 py-0">
            {conf.label}
          </Badge>
        );
      }
    },
    {
      id: "labName",
      header: "Laboratório",
      accessorKey: "labName",
      cell: (row) => <span className="text-xs text-muted-foreground">{row.labName || "Interno / Balcão"}</span>
    },
    {
      id: "daysOpen",
      header: "Idade (Dias)",
      accessorKey: "daysOpen",
      align: "right",
      cell: (row) => (
        <span className={row.daysOpen > 5 ? "font-bold text-amber-600 dark:text-amber-400" : ""}>
          {row.daysOpen}d
        </span>
      )
    },
    {
      id: "isOverdue",
      header: "Prazo",
      accessorKey: "isOverdue",
      cell: (row) => row.isOverdue ? (
        <span className="text-[11px] font-semibold text-rose-600 dark:text-rose-400 flex items-center gap-1">
          <AlertOctagon className="w-3 h-3" /> Atrasada
        </span>
      ) : (
        <span className="text-[11px] text-emerald-600 dark:text-emerald-400 flex items-center gap-1">
          <CheckCircle2 className="w-3 h-3" /> No prazo
        </span>
      )
    },
    {
      id: "netAmount",
      header: "Valor (R$)",
      accessorKey: "netAmount",
      align: "right",
      cell: (row) => formatBRL(row.netAmount)
    }
  ], [router]);

  return (
    <ReportingWorkspace>
      {/* 1. Header Executivo de Laboratório & OS */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/bi" },
          { label: "Laboratório & OS" }
        ]}
        title="Central Analítica: Laboratório & OS"
        description="Monitoramento analítico da esteira técnica: backlog de produção, SLA de montagem, qualidade em inspeção, refazimentos e mix de lentes."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Métricas apuradas a partir de eventos, inspeções e snapshots reais de OS."
        loading={loading}
        onRefresh={fetchData}
        onExportCsv={() => toast.info("Exportação do dataset analítico em processamento...")}
      />

      {/* 2. Filtros Globais */}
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
        onApply={fetchData}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid Executivo de KPIs Canônicos (6 prioritários) */}
      <KpiGrid columns={6}>
        <KpiCard
          label="OS em Aberto"
          value={kpis?.openOrders ?? 0}
          contextText="Total fora de status terminal"
          tooltip="Ordens de serviço atualmente ativas no fluxo operacional"
        />
        <KpiCard
          label="Em Laboratório"
          value={kpis?.inLabOrders ?? 0}
          contextText="Envio ou produção ativa"
          tooltip="Ordens enviadas a laboratório externo ou em linha de produção"
        />
        <KpiCard
          label="Prontas para Entrega"
          value={kpis?.readyForDeliveryOrders ?? 0}
          contextText="Aguardando cliente"
          tooltip="Óculos montados e inspecionados aguardando retirada"
          status="positive"
        />
        <KpiCard
          label="OS Atrasadas"
          value={kpis?.overdueOrders ?? 0}
          deltaPercent={kpis && kpis.openOrders > 0 ? (kpis.overdueOrders / kpis.openOrders) * 100 : 0}
          deltaDirection="invert"
          contextText="Prazo previsto excedido"
          tooltip="Ordens cujo prazo prometido já expirou sem entrega final"
          status={kpis?.overdueOrders ? "critical" : "normal"}
        />
        <KpiCard
          label="Taxa de Retrabalho"
          value={`${kpis?.remakeRate ?? 0}%`}
          deltaPercent={kpis?.remakeRate ?? 0}
          deltaDirection="invert"
          contextText={kpis?.canViewCost && kpis?.totalRemakeCost != null ? `Custo: ${formatBRL(kpis.totalRemakeCost)}` : `${kpis?.remakeOrders ?? 0} remakes`}
          isSensitive={true}
          canViewSensitive={kpis?.canViewCost ?? true}
          tooltip="Percentual de ordens que sofreram ao menos um remake ou refazimento"
          status={kpis && kpis.remakeRate > 5 ? "warning" : "normal"}
        />
        <KpiCard
          label="Aprovação em Inspeção"
          value={`${kpis?.inspectionApprovalRate ?? 100}%`}
          deltaPercent={kpis?.inspectionApprovalRate ?? 100}
          deltaDirection="positive"
          contextText={`${kpis?.totalInspections ?? 0} conferências`}
          tooltip="Índice de conformidade na primeira conferência técnica de dioptria e medidas"
          status="positive"
        />
      </KpiGrid>

      {/* 4. Navegação por Views Internas Especializadas */}
      <Tabs value={activeTab} onValueChange={(val) => { setActiveTab(val); syncUrlParams(); }} className="w-full">
        <TabsList className="bg-muted/60 p-1 rounded-lg border border-border/40 grid grid-cols-4 md:grid-cols-8 h-auto gap-1">
          <TabsTrigger value="visao-geral" className="text-xs py-1.5">Visão Geral</TabsTrigger>
          <TabsTrigger value="fila-backlog" className="text-xs py-1.5">Fila & Backlog</TabsTrigger>
          <TabsTrigger value="sla" className="text-xs py-1.5">SLA & Prazos</TabsTrigger>
          <TabsTrigger value="inspecao" className="text-xs py-1.5">Inspeção</TabsTrigger>
          <TabsTrigger value="retrabalho" className="text-xs py-1.5">Retrabalho</TabsTrigger>
          <TabsTrigger value="entregas" className="text-xs py-1.5">Entregas</TabsTrigger>
          <TabsTrigger value="mix-optico" className="text-xs py-1.5">Mix Óptico</TabsTrigger>
          <TabsTrigger value="laboratorios" className="text-xs py-1.5">Laboratórios</TabsTrigger>
        </TabsList>
      </Tabs>

      {/* VIEW 1: VISÃO GERAL */}
      {activeTab === "visao-geral" && (
        <div className="space-y-6">
          {/* Pipeline Analítico de Distribuição */}
          <AnalyticsPanel
            title="Pipeline de Estágios Operacionais"
            subtitle="Distribuição consolidada do fluxo físico e laboratorial das Ordens de Serviço."
          >
            <div className="space-y-4">
              <div className="w-full h-4 bg-muted rounded-full overflow-hidden flex">
                {statusDistribution.map((item, idx) => {
                  const colors = [
                    "bg-blue-500", "bg-indigo-500", "bg-purple-500", "bg-amber-500",
                    "bg-teal-500", "bg-emerald-500", "bg-rose-500", "bg-slate-400"
                  ];
                  return (
                    <div
                      key={item.status}
                      style={{ width: `${item.percentage}%` }}
                      className={`${colors[idx % colors.length]} transition-all`}
                      title={`${STATUS_LABELS[item.status]?.label || item.status}: ${item.count} (${item.percentage}%)`}
                    />
                  );
                })}
              </div>

              <div className="grid grid-cols-3 sm:grid-cols-4 md:grid-cols-6 lg:grid-cols-8 gap-2 pt-2">
                {statusDistribution.map((item) => (
                  <div key={item.status} className="p-2.5 rounded-lg border border-border/50 bg-card/50 text-center">
                    <p className="text-[11px] font-medium text-muted-foreground truncate">
                      {STATUS_LABELS[item.status]?.label || item.status}
                    </p>
                    <p className="text-base font-bold text-foreground mt-0.5">{item.count}</p>
                    <span className="text-[10px] text-muted-foreground">{item.percentage}%</span>
                  </div>
                ))}
              </div>
            </div>
          </AnalyticsPanel>

          {/* Aging Radar */}
          {aging && (
            <AnalyticsPanel
              title="Distribuição por Faixa de Aging (Dias em Aberto)"
              subtitle="Identificação rápida de gargalos de produção e tempos de permanência em aberto."
            >
              <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
                <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                  <span className="text-xs text-muted-foreground">Hoje (&lt; 24h)</span>
                  <p className="text-xl font-bold text-foreground mt-1">{aging.today}</p>
                </div>
                <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                  <span className="text-xs text-muted-foreground">1 a 2 dias</span>
                  <p className="text-xl font-bold text-foreground mt-1">{aging.oneToTwoDays}</p>
                </div>
                <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                  <span className="text-xs text-muted-foreground">3 a 5 dias</span>
                  <p className="text-xl font-bold text-foreground mt-1">{aging.threeToFiveDays}</p>
                </div>
                <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                  <span className="text-xs text-muted-foreground">6 a 10 dias</span>
                  <p className="text-xl font-bold text-amber-600 dark:text-amber-400 mt-1">{aging.sixToTenDays}</p>
                </div>
                <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                  <span className="text-xs text-muted-foreground">&gt; 10 dias (Crítico)</span>
                  <p className="text-xl font-bold text-rose-600 dark:text-rose-400 mt-1">{aging.moreThanTenDays}</p>
                </div>
              </div>
            </AnalyticsPanel>
          )}

          {/* Tabela Resumo do Backlog */}
          <EnterpriseDataTable<OsListItem>
            data={orders}
            columns={orderColumns}
            keyExtractor={(o) => o.id}
            loading={loading}
            onRowClick={setDrillDownOrder}
          />
        </div>
      )}

      {/* VIEW 2: FILA & BACKLOG */}
      {activeTab === "fila-backlog" && (
        <div className="space-y-6">
          <EnterpriseDataTable<OsListItem>
            data={orders.filter(x => x.status !== "DELIVERED" && x.status !== "CANCELED")}
            columns={orderColumns}
            keyExtractor={(o) => o.id}
            loading={loading}
            onRowClick={setDrillDownOrder}
          />
        </div>
      )}

      {/* VIEW 3: SLA & PRAZOS */}
      {activeTab === "sla" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Conformidade de Prazos e SLA de Produção"
            subtitle="Acompanhamento analítico de cumprimento da previsão de entrega acordada com o cliente."
          >
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Ciclo Médio de Atendimento</span>
                <p className="text-3xl font-extrabold text-foreground mt-2">{kpis?.avgCycleDays ?? 0} dias</p>
                <span className="text-xs text-muted-foreground">Do cadastro da OS até a entrega final</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">OS no Prazo</span>
                <p className="text-3xl font-extrabold text-emerald-600 dark:text-emerald-400 mt-2">
                  {(kpis?.totalOrders ?? 0) - (kpis?.overdueOrders ?? 0)}
                </p>
                <span className="text-xs text-muted-foreground">Ordens sem estouro da data prometida</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">OS Atrasadas</span>
                <p className="text-3xl font-extrabold text-rose-600 dark:text-rose-400 mt-2">
                  {kpis?.overdueOrders ?? 0}
                </p>
                <span className="text-xs text-muted-foreground">Necessitam contato e priorização</span>
              </div>
            </div>
          </AnalyticsPanel>

          <EnterpriseDataTable<OsListItem>
            data={orders.filter(x => x.isOverdue)}
            columns={orderColumns}
            keyExtractor={(o) => o.id}
            loading={loading}
            onRowClick={setDrillDownOrder}
          />
        </div>
      )}

      {/* VIEW 4: INSPEÇÃO */}
      {activeTab === "inspecao" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Indicadores de Qualidade em Inspeção Técnica"
            subtitle="Resultados da conferência de medidas (DNP, alturas, dioptrias e montagem física)."
          >
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Taxa de Aprovação</span>
                <p className="text-3xl font-extrabold text-emerald-600 dark:text-emerald-400 mt-2">
                  {kpis?.inspectionApprovalRate ?? 100}%
                </p>
                <span className="text-xs text-muted-foreground">Conferências aprovadas de primeira</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Total de Inspeções Registradas</span>
                <p className="text-3xl font-extrabold text-foreground mt-2">
                  {kpis?.totalInspections ?? 0}
                </p>
                <span className="text-xs text-muted-foreground">Eventos auditados na timeline</span>
              </div>
            </div>
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 5: RETRABALHO & REMAKE */}
      {activeTab === "retrabalho" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Causas e Motivos de Refazimento (Remakes)"
            subtitle="Ranking analítico das razões de retrabalho para mitigação contínua de perdas."
          >
            {remakeReasons.length > 0 ? (
              <div className="space-y-3">
                {remakeReasons.map(r => (
                  <div key={r.reason} className="space-y-1">
                    <div className="flex justify-between text-xs">
                      <span className="font-semibold text-foreground">{r.reason}</span>
                      <span className="text-muted-foreground">{r.count} ocorrências ({r.percentage}%)</span>
                    </div>
                    <div className="w-full h-2 bg-muted rounded-full overflow-hidden">
                      <div className="h-full bg-rose-500 rounded-full" style={{ width: `${r.percentage}%` }} />
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <p className="text-xs text-muted-foreground py-4 text-center">Nenhum refazimento registrado no período selecionado.</p>
            )}
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 6: ENTREGAS */}
      {activeTab === "entregas" && (
        <div className="space-y-6">
          <EnterpriseDataTable<OsListItem>
            data={orders.filter(x => x.status === "DELIVERED")}
            columns={orderColumns}
            keyExtractor={(o) => o.id}
            loading={loading}
            onRowClick={setDrillDownOrder}
          />
        </div>
      )}

      {/* VIEW 7: MIX ÓPTICO */}
      {activeTab === "mix-optico" && (
        <div className="space-y-6">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <AnalyticsPanel
              title="Tipos de Lente mais Utilizados"
              subtitle="Segmentação por monofocal, multifocal, bifocal e visão simples."
            >
              {opticalMix && opticalMix.types.length > 0 ? (
                <div className="space-y-3">
                  {opticalMix.types.map(t => (
                    <div key={t.key} className="flex justify-between items-center py-2 border-b border-border/40 text-xs">
                      <span className="font-medium text-foreground">{t.key}</span>
                      <Badge variant="secondary">{t.count} un</Badge>
                    </div>
                  ))}
                </div>
              ) : (
                <p className="text-xs text-muted-foreground py-4 text-center">Sem especificações de lentes registradas no filtro.</p>
              )}
            </AnalyticsPanel>

            <AnalyticsPanel
              title="Índices de Refração Predominantes"
              subtitle="Distribuição por 1.50, 1.56, 1.59 (Poly), 1.67 e 1.74."
            >
              {opticalMix && opticalMix.indices.length > 0 ? (
                <div className="space-y-3">
                  {opticalMix.indices.map(i => (
                    <div key={i.key} className="flex justify-between items-center py-2 border-b border-border/40 text-xs">
                      <span className="font-medium text-foreground">Índice {i.key}</span>
                      <Badge variant="secondary">{i.count} un</Badge>
                    </div>
                  ))}
                </div>
              ) : (
                <p className="text-xs text-muted-foreground py-4 text-center">Sem dados de índice de refração no filtro.</p>
              )}
            </AnalyticsPanel>

            <AnalyticsPanel
              title="Tratamentos Ópticos Aplicados"
              subtitle="Antirreflexo, Blue UV, Fotossensíveis e Coloridos."
            >
              {opticalMix && opticalMix.treatments.length > 0 ? (
                <div className="space-y-3">
                  {opticalMix.treatments.map(tr => (
                    <div key={tr.key} className="flex justify-between items-center py-2 border-b border-border/40 text-xs">
                      <span className="font-medium text-foreground">{tr.key}</span>
                      <Badge variant="secondary">{tr.count} un</Badge>
                    </div>
                  ))}
                </div>
              ) : (
                <p className="text-xs text-muted-foreground py-4 text-center">Sem dados de tratamento registrados no filtro.</p>
              )}
            </AnalyticsPanel>

            <AnalyticsPanel
              title="Fabricantes & Fornecedores de Lentes"
              subtitle="Participação dos laboratórios fabricantes das especificações."
            >
              {opticalMix && opticalMix.manufacturers.length > 0 ? (
                <div className="space-y-3">
                  {opticalMix.manufacturers.map(m => (
                    <div key={m.key} className="flex justify-between items-center py-2 border-b border-border/40 text-xs">
                      <span className="font-medium text-foreground">{m.key}</span>
                      <Badge variant="secondary">{m.count} un</Badge>
                    </div>
                  ))}
                </div>
              ) : (
                <p className="text-xs text-muted-foreground py-4 text-center">Sem dados de fabricantes no filtro.</p>
              )}
            </AnalyticsPanel>
          </div>
        </div>
      )}

      {/* VIEW 8: PERFORMANCE DE LABORATÓRIO */}
      {activeTab === "laboratorios" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Benchmarking de Laboratórios Terceirizados & Parceiros"
            subtitle="Comparativo de volume, taxa de refazimento, atrasos e prazos médios de entrega."
          >
            {labPerformance.length > 0 ? (
              <div className="overflow-x-auto">
                <table className="w-full text-xs">
                  <thead className="border-b border-border/60 text-muted-foreground uppercase text-[11px]">
                    <tr>
                      <th className="text-left py-2.5 px-3">Laboratório</th>
                      <th className="text-right py-2.5 px-3">Volume de OS</th>
                      <th className="text-right py-2.5 px-3">OS Atrasadas</th>
                      <th className="text-right py-2.5 px-3">Refazimentos</th>
                      <th className="text-right py-2.5 px-3">Taxa de Remake</th>
                      <th className="text-right py-2.5 px-3">Tempo Médio</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border/40">
                    {labPerformance.map(lab => (
                      <tr key={lab.labId} className="hover:bg-muted/40 transition-colors">
                        <td className="py-2.5 px-3 font-semibold text-foreground">{lab.labName}</td>
                        <td className="py-2.5 px-3 text-right">{lab.totalOrders}</td>
                        <td className="py-2.5 px-3 text-right">
                          <span className={lab.overdueOrders > 0 ? "font-bold text-rose-600 dark:text-rose-400" : ""}>
                            {lab.overdueOrders}
                          </span>
                        </td>
                        <td className="py-2.5 px-3 text-right">{lab.remakeOrders}</td>
                        <td className="py-2.5 px-3 text-right">{lab.remakeRate}%</td>
                        <td className="py-2.5 px-3 text-right font-medium">{lab.averageDays} dias</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ) : (
              <p className="text-xs text-muted-foreground py-4 text-center">Nenhum laboratório associado a ordens no período selecionado.</p>
            )}
          </AnalyticsPanel>
        </div>
      )}

      {/* Drawer de Drill-down Lateral de OS */}
      {drillDownOrder && (
        <DrillDownDrawer
          isOpen={Boolean(drillDownOrder)}
          onClose={() => setDrillDownOrder(null)}
          title={`Ordem de Serviço ${drillDownOrder.orderNumber}`}
          subtitle={`Cliente: ${drillDownOrder.customerName} — Filial: ${drillDownOrder.branchName}`}
          badge={STATUS_LABELS[drillDownOrder.status]?.label || drillDownOrder.status}
          tabs={[
            {
              id: "resumo",
              label: "Resumo da OS",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 p-4 rounded-xl bg-muted/30 border border-border/70">
                    <div>
                      <span className="text-muted-foreground font-semibold">Número da OS</span>
                      <p className="text-sm font-bold text-foreground mt-0.5">{drillDownOrder.orderNumber}</p>
                    </div>
                    <div>
                      <span className="text-muted-foreground font-semibold">Valor Líquido</span>
                      <p className="text-sm font-bold text-emerald-600 dark:text-emerald-400 mt-0.5">
                        {formatBRL(drillDownOrder.netAmount)}
                      </p>
                    </div>
                    <div>
                      <span className="text-muted-foreground font-semibold">Laboratório</span>
                      <p className="text-xs font-semibold text-foreground mt-0.5">
                        {drillDownOrder.labName || "Interno / Balcão"}
                      </p>
                    </div>
                    <div>
                      <span className="text-muted-foreground font-semibold">Dias em Aberto</span>
                      <p className="text-xs font-semibold text-foreground mt-0.5">{drillDownOrder.daysOpen} dias</p>
                    </div>
                  </div>

                  <div className="space-y-2 border-t pt-3">
                    <h4 className="font-bold text-foreground">Metadados Técnicos</h4>
                    <ul className="space-y-1.5 text-muted-foreground">
                      <li><strong>Vendedor:</strong> {drillDownOrder.sellerName}</li>
                      <li><strong>Situação do Prazo:</strong> {drillDownOrder.isOverdue ? "Atrasada" : "No prazo acordado"}</li>
                      <li><strong>Refazimentos (Remake):</strong> {drillDownOrder.remakeCount}</li>
                      <li><strong>Inspeções Realizadas:</strong> {drillDownOrder.inspectionCount}</li>
                    </ul>
                  </div>

                  <div className="pt-2">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => router.push(`/laboratorio/ordens-servico?os=${drillDownOrder.orderNumber}`)}
                      className="w-full text-xs gap-1.5"
                    >
                      <ExternalLink className="w-3.5 h-3.5 text-primary" />
                      <span>Abrir OS no Módulo Técnico de Montagem</span>
                    </Button>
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

export default function LaboratoryReportingPage() {
  return (
    <Suspense fallback={<LaboratoryAnalyticsLoading />}>
      <LaboratoryAnalyticsContent />
    </Suspense>
  );
}
