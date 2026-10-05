"use client";

import { useEffect, useState, useMemo, useCallback } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import { toast } from "sonner";
import {
  ShieldCheck,
  ShieldAlert,
  FileSearch,
  KeyRound,
  Database,
  Layers,
  AlertTriangle,
  ServerCrash,
  CheckCircle2,
  ExternalLink,
  Copy,
  Clock,
  Sparkles,
  UserCheck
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
  AnalyticsPanel,
  AuditDiffViewer,
  DatePreset,
  PeriodComparison,
  BranchOption
} from "@/components/reporting/analytics";

import { Suspense } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { Badge } from "@/components/ui/badge";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";

interface GovernanceKpis {
  totalAuditEvents: number;
  criticalEventsCount: number;
  totalProducts: number;
  activeProducts: number;
  totalUsers: number;
  totalOverrides: number;
  activeGrantOverrides: number;
  idempotencyRecords: number;
  idempotencyFailures: number;
}

interface CatalogQualityData {
  totalProducts: number;
  activeProducts: number;
  missingBrand: number;
  missingModel: number;
  missingCategory: number;
  missingPrice: number;
  missingCost: number;
}

interface PermissionsAnalyticsData {
  totalUsers: number;
  lockedUsers: number;
  usersWithoutProfiles: number;
  totalOverrides: number;
  activeGrantOverrides: number;
}

interface TechnicalIntegrityData {
  totalIdempotency: number;
  idempotencyFailures: number;
  recentMigrations: Array<{ eventName: string; description: string; performedAt: string }>;
}

interface GovernanceException {
  type: string;
  category: string;
  severity: "Critical" | "High" | "Medium" | "Low";
  count: number;
  description: string;
  route: string;
}

interface AuditItem {
  id: string;
  occurredAt: string;
  action: string;
  entityType: string | null;
  entityId: string | null;
  actorName: string;
  ipAddress: string | null;
  source: string | null;
  before: string | null;
  after: string | null;
}

function GovernanceLoading() {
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

function GovernanceAnalyticsContent() {
  const router = useRouter();
  const searchParams = useSearchParams();

  // URL States
  const [startDate, setStartDate] = useState(() => searchParams?.get("from") || "");
  const [endDate, setEndDate] = useState(() => searchParams?.get("to") || "");
  const [preset, setPreset] = useState<DatePreset>(() => (searchParams?.get("preset") as DatePreset) || "last30days");
  const [activeTab, setActiveTab] = useState(() => searchParams?.get("tab") || "auditoria");

  // Data states
  const [loading, setLoading] = useState(true);
  const [kpis, setKpis] = useState<GovernanceKpis | null>(null);
  const [catalog, setCatalog] = useState<CatalogQualityData | null>(null);
  const [permissions, setPermissions] = useState<PermissionsAnalyticsData | null>(null);
  const [integrity, setIntegrity] = useState<TechnicalIntegrityData | null>(null);
  const [exceptions, setExceptions] = useState<GovernanceException[]>([]);
  const [auditItems, setAuditItems] = useState<AuditItem[]>([]);
  const [lastUpdated, setLastUpdated] = useState<string>("Carregando...");

  // Modal de Detalhe de Auditoria (Before x After)
  const [selectedAudit, setSelectedAudit] = useState<AuditItem | null>(null);

  const syncUrlParams = useCallback(() => {
    const params = new URLSearchParams();
    if (startDate) params.set("from", startDate);
    if (endDate) params.set("to", endDate);
    if (preset !== "last30days") params.set("preset", preset);
    if (activeTab !== "auditoria") params.set("tab", activeTab);

    router.replace(`/relatorios/governanca?${params.toString()}`, { scroll: false });
  }, [startDate, endDate, preset, activeTab, router]);

  const fetchData = useCallback(async () => {
    setLoading(true);
    try {
      const q = new URLSearchParams();
      if (startDate) q.set("startDate", startDate);
      if (endDate) q.set("endDate", endDate);

      const res = await fetch(`/api/reports/governance?${q.toString()}`);
      if (!res.ok) {
        if (res.status === 403) {
          toast.error("Acesso negado aos relatórios de Auditoria e Governança.");
          return;
        }
        throw new Error("Erro na resposta da API de governança");
      }

      const data = await res.json();
      setKpis(data.Kpis || data.kpis || null);
      setCatalog(data.CatalogQuality || data.catalogQuality || null);
      setPermissions(data.PermissionsAnalytics || data.permissionsAnalytics || null);
      setIntegrity(data.TechnicalIntegrity || data.technicalIntegrity || null);
      setExceptions(data.Exceptions || data.exceptions || []);
      setAuditItems(data.AuditItems || data.auditItems || []);
      setLastUpdated(new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit", second: "2-digit" }));
    } catch (err) {
      console.error("Erro ao carregar dados de governança:", err);
      toast.error("Falha ao atualizar dados de Auditoria & Governança.");
    } finally {
      setLoading(false);
    }
  }, [startDate, endDate]);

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
    syncUrlParams();
  };

  const copyToClipboard = (text: string) => {
    navigator.clipboard.writeText(text);
    toast.success("Identificador copiado para a área de transferência.");
  };

  // Colunas da Tabela de Auditoria
  const auditColumns: ColumnDef<AuditItem>[] = useMemo(() => [
    {
      id: "occurredAt",
      header: "Data / Hora",
      accessorKey: "occurredAt",
      cell: (row) => (
        <span className="font-mono text-xs text-muted-foreground whitespace-nowrap">
          {new Date(row.occurredAt).toLocaleString("pt-BR")}
        </span>
      )
    },
    {
      id: "actorName",
      header: "Usuário",
      accessorKey: "actorName",
      cell: (row) => <span className="font-semibold text-foreground truncate max-w-[140px] inline-block">{row.actorName}</span>
    },
    {
      id: "action",
      header: "Ação Realizada",
      accessorKey: "action",
      cell: (row) => {
        const isCritical = row.action.includes("delete") || row.action.includes("cancel") || row.action.includes("override");
        return (
          <Badge variant={isCritical ? "destructive" : "secondary"} className="text-[10px] font-mono">
            {row.action}
          </Badge>
        );
      }
    },
    {
      id: "entityType",
      header: "Entidade",
      accessorKey: "entityType",
      cell: (row) => <span className="text-xs text-muted-foreground">{row.entityType || "N/A"}</span>
    },
    {
      id: "entityId",
      header: "ID Alvo",
      accessorKey: "entityId",
      cell: (row) => {
        if (!row.entityId) return <span className="text-muted-foreground">-</span>;
        const shortId = `${row.entityId.substring(0, 4)}…${row.entityId.substring(row.entityId.length - 4)}`;
        return (
          <div className="flex items-center gap-1 font-mono text-[11px] text-muted-foreground">
            <span>{shortId}</span>
            <button
              onClick={(e) => {
                e.stopPropagation();
                copyToClipboard(row.entityId!);
              }}
              title="Copiar ID completo"
              className="hover:text-foreground transition-colors"
            >
              <Copy className="w-3 h-3" />
            </button>
          </div>
        );
      }
    },
    {
      id: "diffAction",
      header: "Inspeção",
      cell: (row) => (
        <Button
          variant="outline"
          size="sm"
          onClick={() => setSelectedAudit(row)}
          className="h-6 px-2 text-[10px] gap-1"
        >
          <FileSearch className="w-3 h-3 text-primary" />
          <span>Before / After</span>
        </Button>
      )
    }
  ], []);

  return (
    <ReportingWorkspace>
      {/* 1. Header Executivo de Auditoria & Governança */}
      <ReportingHeader
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Relatórios", href: "/relatorios/bi" },
          { label: "Auditoria & Governança" }
        ]}
        title="Central de Auditoria, Governança & Qualidade"
        description="Monitoramento analítico de trilha de auditoria, conformidade de permissões corporativas, qualidade cadastral do catálogo e integridade de dados."
        freshnessText={`Atualizado às ${lastUpdated}`}
        coverageStatus="COMPLETE"
        coverageText="Auditoria append-only e indicadores de qualidade calculados deterministicamente."
        loading={loading}
        onRefresh={fetchData}
        onExportCsv={() => toast.info("Exportação da trilha de auditoria em processamento...")}
      />

      {/* 2. Filtros Globais */}
      <GlobalReportFilters
        startDate={startDate}
        endDate={endDate}
        onDateChange={handleDateChange}
        preset={preset}
        comparison="none"
        onComparisonChange={() => {}}
        branchId=""
        onBranchChange={() => {}}
        branches={[]}
        onApply={fetchData}
        onClear={handleClearFilters}
        loading={loading}
      />

      {/* 3. Grid de KPIs de Governança */}
      <KpiGrid columns={6}>
        <KpiCard
          label="Eventos Auditados"
          value={kpis?.totalAuditEvents ?? 0}
          contextText="Trilha de auditoria no período"
          tooltip="Total de mutações de estado auditadas e persistidas"
        />
        <KpiCard
          label="Ações Críticas"
          value={kpis?.criticalEventsCount ?? 0}
          contextText="Exclusões, cancelamentos e estornos"
          deltaPercent={kpis && kpis.totalAuditEvents > 0 ? (kpis.criticalEventsCount / kpis.totalAuditEvents) * 100 : 0}
          deltaDirection="invert"
          tooltip="Eventos que exigem maior rigor de fiscalização interna"
          status={kpis?.criticalEventsCount ? "warning" : "normal"}
        />
        <KpiCard
          label="Produtos sem Preço"
          value={catalog?.missingPrice ?? 0}
          contextText="Risco imediato de PDV"
          tooltip="Produtos ativos sem preço de venda preenchido"
          status={catalog?.missingPrice ? "critical" : "normal"}
        />
        <KpiCard
          label="Produtos sem Custo"
          value={catalog?.missingCost ?? 0}
          contextText="Impacta DRE e Margem"
          tooltip="Produtos sem custo unitário ou histórico registrado"
          status={catalog?.missingCost ? "warning" : "normal"}
        />
        <KpiCard
          label="Usuários sem Perfil"
          value={permissions?.usersWithoutProfiles ?? 0}
          contextText="Acessos não atribuídos"
          tooltip="Contas de usuário ativas sem perfis de segurança associados"
          status={permissions?.usersWithoutProfiles ? "warning" : "normal"}
        />
        <KpiCard
          label="Falhas de Idempotência"
          value={integrity?.idempotencyFailures ?? 0}
          contextText="Requisições com erro de concorrência"
          tooltip="Falhas ou bloqueios registrados na proteção contra dupla cobrança/duplo envio"
          status={integrity?.idempotencyFailures ? "critical" : "normal"}
        />
      </KpiGrid>

      {/* 4. Abas de Especialização */}
      <Tabs value={activeTab} onValueChange={(val) => { setActiveTab(val); syncUrlParams(); }} className="w-full">
        <TabsList className="bg-muted/60 p-1 rounded-lg border border-border/40 grid grid-cols-3 sm:grid-cols-6 h-auto gap-1">
          <TabsTrigger value="auditoria" className="text-xs py-1.5">Auditoria</TabsTrigger>
          <TabsTrigger value="permissoes" className="text-xs py-1.5">Permissões</TabsTrigger>
          <TabsTrigger value="catalogo" className="text-xs py-1.5">Qualidade do Catálogo</TabsTrigger>
          <TabsTrigger value="dados" className="text-xs py-1.5">Qualidade de Dados</TabsTrigger>
          <TabsTrigger value="integridade" className="text-xs py-1.5">Integridade Técnica</TabsTrigger>
          <TabsTrigger value="excecoes" className="text-xs py-1.5">Exceções ({exceptions.length})</TabsTrigger>
        </TabsList>
      </Tabs>

      {/* VIEW 1: AUDITORIA */}
      {activeTab === "auditoria" && (
        <div className="space-y-6">
          <EnterpriseDataTable<AuditItem>
            data={auditItems}
            columns={auditColumns}
            keyExtractor={(a) => a.id}
            loading={loading}
            onRowClick={setSelectedAudit}
          />
        </div>
      )}

      {/* VIEW 2: PERMISSÕES ENTERPRISE */}
      {activeTab === "permissoes" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Métricas de Segurança e Perfis de Acesso"
            subtitle="Conformidade da estrutura RBAC de usuários e overrides explícitos."
          >
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Total de Usuários</span>
                <p className="text-3xl font-extrabold text-foreground mt-2">{permissions?.totalUsers ?? 0}</p>
                <span className="text-xs text-muted-foreground">Cadastros ativos no tenant</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Overrides Explícitos</span>
                <p className="text-3xl font-extrabold text-amber-600 dark:text-amber-400 mt-2">
                  {permissions?.totalOverrides ?? 0}
                </p>
                <span className="text-xs text-muted-foreground">Exceções de permissão por usuário</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Usuários Bloqueados</span>
                <p className="text-3xl font-extrabold text-rose-600 dark:text-rose-400 mt-2">
                  {permissions?.lockedUsers ?? 0}
                </p>
                <span className="text-xs text-muted-foreground">Contas com bloqueio administrativo</span>
              </div>
            </div>
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 3: QUALIDADE DO CATÁLOGO */}
      {activeTab === "catalogo" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Completude Cadastral de Produtos & Master Data"
            subtitle="Identificação determinística de lacunas cadastrais que impedem precificação ou relatórios precisos."
          >
            <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
              <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                <span className="text-xs text-muted-foreground">Sem Marca</span>
                <p className="text-xl font-bold text-foreground mt-1">{catalog?.missingBrand ?? 0}</p>
              </div>
              <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                <span className="text-xs text-muted-foreground">Sem Modelo</span>
                <p className="text-xl font-bold text-foreground mt-1">{catalog?.missingModel ?? 0}</p>
              </div>
              <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                <span className="text-xs text-muted-foreground">Sem Categoria</span>
                <p className="text-xl font-bold text-foreground mt-1">{catalog?.missingCategory ?? 0}</p>
              </div>
              <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                <span className="text-xs text-muted-foreground">Sem Preço (Crítico)</span>
                <p className="text-xl font-bold text-rose-600 dark:text-rose-400 mt-1">{catalog?.missingPrice ?? 0}</p>
              </div>
              <div className="p-3 rounded-lg border border-border/60 bg-card/60">
                <span className="text-xs text-muted-foreground">Sem Custo Unitário</span>
                <p className="text-xl font-bold text-amber-600 dark:text-amber-400 mt-1">{catalog?.missingCost ?? 0}</p>
              </div>
            </div>
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 4: QUALIDADE DE DADOS */}
      {activeTab === "dados" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Diagnóstico Transversal de Integridade de Dados"
            subtitle="Detecção de anomalias relacionais e referências incompletas entre módulos."
          >
            <div className="p-4 rounded-xl border border-border/60 bg-card/50 text-xs space-y-2">
              <p className="font-semibold text-foreground">Relacionamentos Auditados:</p>
              <ul className="list-disc pl-4 space-y-1 text-muted-foreground">
                <li>Vínculos de produtos com marcas e taxonomias de Master Data.</li>
                <li>Atribuição bilateral de perfis a usuários operacionais.</li>
                <li>Registros de eventos com rastreabilidade de ActorUserId.</li>
              </ul>
            </div>
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 5: INTEGRIDADE TÉCNICA */}
      {activeTab === "integridade" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Monitoramento de Idempotência e Migrações de Dados"
            subtitle="Garantia de processamento único e histórico de execuções seguras de migração."
          >
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Chaves Idempotentes Registradas</span>
                <p className="text-3xl font-extrabold text-foreground mt-2">{integrity?.totalIdempotency ?? 0}</p>
                <span className="text-xs text-muted-foreground">Prevenção ativa contra duplo processamento</span>
              </div>
              <div className="p-4 rounded-xl border border-border/60 bg-card/50">
                <span className="text-xs text-muted-foreground uppercase font-semibold">Falhas / Conflitos</span>
                <p className="text-3xl font-extrabold text-rose-600 dark:text-rose-400 mt-2">
                  {integrity?.idempotencyFailures ?? 0}
                </p>
                <span className="text-xs text-muted-foreground">Tentativas rejeitadas ou duplicadas</span>
              </div>
            </div>

            {integrity && integrity.recentMigrations.length > 0 && (
              <div className="mt-4 space-y-2">
                <span className="text-xs font-semibold text-foreground">Últimos Eventos de Migração Registrados:</span>
                <div className="divide-y divide-border/40 rounded-lg border border-border/60 overflow-hidden">
                  {integrity.recentMigrations.map((m, idx) => (
                    <div key={idx} className="p-2.5 flex justify-between items-center text-xs">
                      <div>
                        <span className="font-semibold text-foreground">{m.eventName}</span>
                        <p className="text-[11px] text-muted-foreground">{m.description}</p>
                      </div>
                      <span className="font-mono text-muted-foreground text-[10px]">
                        {new Date(m.performedAt).toLocaleDateString("pt-BR")}
                      </span>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </AnalyticsPanel>
        </div>
      )}

      {/* VIEW 6: EXCEÇÕES DE GOVERNANÇA */}
      {activeTab === "excecoes" && (
        <div className="space-y-6">
          <AnalyticsPanel
            title="Radar de Incidentes e Exceções de Governança"
            subtitle="Consolidação determinística de inconsistências operacionais com cross-navigation para regularização."
          >
            {exceptions.length > 0 ? (
              <div className="space-y-3">
                {exceptions.map((ex, idx) => (
                  <div
                    key={idx}
                    className="p-3 rounded-lg border border-border/60 bg-card/50 flex items-center justify-between gap-4 hover:bg-muted/30 transition-colors"
                  >
                    <div className="space-y-0.5">
                      <div className="flex items-center gap-2">
                        <Badge
                          variant={ex.severity === "Critical" ? "destructive" : ex.severity === "High" ? "destructive" : "secondary"}
                          className="text-[10px]"
                        >
                          {ex.severity}
                        </Badge>
                        <span className="text-xs font-bold text-foreground">{ex.category}</span>
                        <span className="text-xs text-muted-foreground">({ex.count} ocorrências)</span>
                      </div>
                      <p className="text-xs text-muted-foreground">{ex.description}</p>
                    </div>

                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => router.push(ex.route)}
                      className="text-xs gap-1 text-primary hover:text-primary"
                    >
                      <span>Investigar</span>
                      <ExternalLink className="w-3.5 h-3.5" />
                    </Button>
                  </div>
                ))}
              </div>
            ) : (
              <div className="text-center py-8 text-xs text-muted-foreground">
                Nenhuma exceção ou anomalia de governança detectada no sistema.
              </div>
            )}
          </AnalyticsPanel>
        </div>
      )}

      {/* Dialog Before x After de Auditoria */}
      <Dialog open={!!selectedAudit} onOpenChange={(open) => !open && setSelectedAudit(null)}>
        <DialogContent className="max-w-xl">
          <DialogHeader>
            <DialogTitle className="text-sm font-bold flex items-center gap-2">
              <FileSearch className="w-4 h-4 text-primary" />
              <span>Inspeção Estruturada de Alteração (Before × After)</span>
            </DialogTitle>
            <DialogDescription className="text-xs">
              Evento: <strong className="font-mono text-foreground">{selectedAudit?.action}</strong> | Usuário: <strong className="text-foreground">{selectedAudit?.actorName}</strong>
            </DialogDescription>
          </DialogHeader>

          {selectedAudit && (
            <div className="space-y-4 pt-2">
              <AuditDiffViewer beforeJson={selectedAudit.before} afterJson={selectedAudit.after} />
            </div>
          )}
        </DialogContent>
      </Dialog>
    </ReportingWorkspace>
  );
}

export default function GovernanceReportingPage() {
  return (
    <Suspense fallback={<GovernanceLoading />}>
      <GovernanceAnalyticsContent />
    </Suspense>
  );
}
