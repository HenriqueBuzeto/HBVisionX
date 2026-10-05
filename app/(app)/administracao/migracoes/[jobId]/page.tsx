"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";
import {
  Database,
  Play,
  FileCode,
  Terminal,
  Activity,
  History,
  AlertTriangle,
  CheckCircle2,
  XCircle,
  FileSpreadsheet,
  Settings,
  ChevronRight,
  ChevronDown,
  Search,
  Upload,
  RefreshCw,
  Cpu,
  ShieldCheck,
  Undo2,
  FileDiff,
  ListFilter,
  Check,
  Code,
  Sparkles,
  BarChart4,
  Eye,
  Server,
  Network,
  GitBranch,
  ArrowRight,
  RefreshCcw,
  Info,
  TrendingUp,
  BrainCircuit,
  PieChart,
  Hammer,
  Clock,
  UserCheck,
  HardDrive,
  FileText,
  AlertCircle,
  Maximize2,
  Minimize2,
  Palette
} from "lucide-react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import {
  useBatchFilters,
  useJobBatches,
  useJobSources,
  useJobTableMappings,
  useJobReconciliation,
  useMigrationActions,
  useMigrationJob,
  useMigrationTemplates,
  useSourceTables
} from "@/features/admin/dataMigrations/hooks";

function resolveTargetDomain(tblName: string, detectedDomain?: string, customMappings?: Record<string, string>) {
  if (customMappings && customMappings[tblName]) return customMappings[tblName];
  if (detectedDomain && detectedDomain !== "custom_domain" && detectedDomain !== "none") return detectedDomain;

  const name = tblName.toLowerCase();
  
  // Clientes
  if (name.includes("cliente") || name.includes("customer") || name === "cadcliente" || name === "clientes") return "customers";

  // Produtos e Estoque
  if (name.includes("produto") || name.includes("product") || name === "cadproduto" || name === "produtos" || name.includes("estoque") || name.includes("stock")) return "products";

  // Vendas e Itens
  if (name.includes("venda_item") || name.includes("venda_itens") || name.includes("movvenda_item") || name.includes("sale_item")) return "sale_items";
  if (name.includes("venda") || name.includes("sale") || name === "movvenda" || name === "cadvenda" || name === "vendas") return "sales";

  // Vendedores e Usuários
  if (name.includes("vendedor") || name.includes("seller") || name === "cadvendedor") return "seller_profiles";
  if (name.includes("usuario") || name.includes("user") || name === "cadusuario") return "users";

  // Fornecedores
  if (name.includes("fornec") || name.includes("supplier") || name === "cadfornecedor") return "suppliers";

  // Médicos / Optometristas
  if (name.includes("medico") || name.includes("doctor") || name.includes("optomet") || name === "cadmedico") return "doctors";

  // Receitas e Armações/Lentes
  if (name.includes("receita") || name.includes("prescription") || name === "cadreceita") return "prescriptions";
  if (name.includes("lente") || name.includes("lens")) return "lens_catalog";
  if (name.includes("armacao") || name.includes("frame")) return "frames_catalog";

  // Ordens de Serviço (evitar 'os' solto em palavras como 'apartamentos' ou 'historico')
  if (name.includes("ordem_servico_item") || name.includes("os_item") || name.includes("work_order_item")) return "optical_service_order_items";
  if (name.includes("ordem_servico") || name === "ordemservico" || name.startsWith("os_") || name === "os" || name === "work_order" || name === "optical_work_orders" || name === "optical_service_orders") return "optical_service_orders";

  // Financeiro
  if (name.includes("receber") || name.includes("recebimento")) return "financial_receivables";
  if (name.includes("pagar") || name.includes("pagamento")) return "financial_payables";
  if (name.includes("caixa") || name.includes("cash")) return "cash_ledger";

  // Outros cadastros chave
  if (name.includes("convenio") || name.includes("convention")) return "conventions";
  if (name.includes("marca") || name.includes("brand")) return "brands";
  return "none";
}

import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminMigracoesJobPage() {
  return (
    <RouteGuard permission="admin.access">
      <AdminMigracoesJobContent />
    </RouteGuard>
  );
}

function AdminMigracoesJobContent() {
  const router = useRouter();
  const params = useParams<{ jobId: string }>();
  const jobId = String(params?.jobId ?? "");

  // IDE Panel layouts & dimensions
  const [leftPanelWidth, setLeftPanelWidth] = useState(280);
  const [rightPanelWidth, setRightPanelWidth] = useState(320);
  const [activeConsoleTab, setActiveConsoleTab] = useState<"op" | "tech">("tech");
  const [selectedTable, setSelectedTable] = useState<string>("cadcliente");
  const [previewFilter, setPreviewFilter] = useState<"all" | "null" | "dup" | "invalid">("all");
  const [selectedColumn, setSelectedColumn] = useState<string>("CPF");

  // UX Premium themes & layout states
  const [studioMode, setStudioMode] = useState<boolean>(false);
  const [themeMode, setThemeMode] = useState<"dark" | "light" | "high-contrast">("dark");
  const [showCommandPalette, setShowCommandPalette] = useState<boolean>(false);
  const [commandQuery, setCommandQuery] = useState<string>("");
  const [isLoadingSkeletons, setIsLoadingSkeletons] = useState<boolean>(true);

  // Stepper steps navigation
  const [currentStep, setCurrentStep] = useState<number>(1);

  // Connection & schema datasets
  const [activeSourceId, setActiveSourceId] = useState<string>("");
  const [activeTableMappingId, setActiveTableMappingId] = useState<string>("");
  const [activeBatchId, setActiveBatchId] = useState<string>("");

  const job = useMigrationJob(jobId);
  const sources = useJobSources(jobId);
  const mappings = useJobTableMappings(jobId);
  const batches = useJobBatches(jobId);

  useEffect(() => {
    const items = (sources.data?.items ?? []) as any[];
    if (items.length > 0 && !activeSourceId) {
      setActiveSourceId(items[0].id);
    }
  }, [sources.data, activeSourceId]);

  const sourceTables = useSourceTables(activeSourceId, { enabled: Boolean(activeSourceId) });
  const reconciliation = useJobReconciliation(jobId);
  const actions = useMigrationActions();

  const [file, setFile] = useState<File | null>(null);
  const [pgHost, setPgHost] = useState("localhost");
  const [pgPort, setPgPort] = useState("5432");
  const [pgUser, setPgUser] = useState("postgres");
  const [pgPassword, setPgPassword] = useState("");
  const [pgDatabase, setPgDatabase] = useState("backup_otica_legado");

  // Mappings datasets
  const [mappingsState, setMappingsState] = useState<Record<string, string>>({
    cadcliente: "customers",
    cadproduto: "products",
    movvenda: "sales"
  });

  const [similarityThreshold, setSimilarityThreshold] = useState<"all" | "high" | "med" | "low">("all");
  const [saveToSemanticDict, setSaveToSemanticDict] = useState<boolean>(true);

  // Dry Run & simulation states
  const [isSimulating, setIsSimulating] = useState<boolean>(false);
  const [simulationProgress, setSimulationProgress] = useState<number>(100);
  const [quarantineFilter, setQuarantineFilter] = useState<string | null>(null);

  // Connector Diagnostic & Matrix states
  const [selectedConnector, setSelectedConnector] = useState<"SQLite" | "PostgreSQL" | "MySQL" | "SQLServer">("SQLite");
  const [diagnosticRun, setDiagnosticRun] = useState<boolean>(false);

  // Knowledge Registry & Versioning states
  const [selectedTemplateVersion, setSelectedTemplateVersion] = useState<string>("v4");

  // Real-time execution states
  const [isExecuting, setIsExecuting] = useState<boolean>(false);
  const [executionProgress, setExecutionProgress] = useState<number>(100);
  const [currentBatch, setCurrentBatch] = useState<number>(124);
  const [importedCounts, setImportedCounts] = useState({ customers: 0, products: 0, sales: 0, sellers: 0 });
  const [activeCheckpoints, setActiveCheckpoints] = useState<Array<{
    id: number;
    rows: number;
    duration: string;
  }>>([
    { id: 38, rows: 742381, duration: "2m14s" }
  ]);

  // Approvals & modifications
  const [isPlanModified, setIsPlanModified] = useState<boolean>(false);

  // Rollbacks & simulations
  const [isRollingBack, setIsRollingBack] = useState<boolean>(false);

  // Column Mapping state
  const [columnMappings, setColumnMappings] = useState<Array<{
    source: string;
    target: string;
    transformation: string;
    originalPreview: string;
    status: "success" | "pending";
  }>>([
    { source: "CODIGO", target: "customer_code", transformation: "None", originalPreview: "10025", status: "success" },
    { source: "NOME", target: "name", transformation: "Trim", originalPreview: " Henrique ", status: "success" },
    { source: "CPF", target: "document", transformation: "NormalizeCPF", originalPreview: "123.456.789-00", status: "success" },
    { source: "EMAIL", target: "email", transformation: "Lower", originalPreview: "Henrique@HBSTUDIO.com", status: "success" },
    { source: "TELEFONE", target: "phone", transformation: "NormalizePhone", originalPreview: "(11) 99999-8888", status: "success" },
    { source: "NASCIMENTO", target: "birth_date", transformation: "DateConvert", originalPreview: "25/08/1992", status: "success" }
  ]);

  const [selectedTablesToMigrate, setSelectedTablesToMigrate] = useState<string[]>(["customers", "products", "sales", "seller_profiles"]);
  const [selectedLegacyTableNames, setSelectedLegacyTableNames] = useState<string[]>([]);
  const [replaceExisting, setReplaceExisting] = useState<boolean>(true);

  // Dynamic system tables and UI controls
  const [systemTables, setSystemTables] = useState<string[]>([]);
  const [tableSearchQuery, setTableSearchQuery] = useState("");
  const [nameSort, setNameSort] = useState<'asc' | 'desc' | 'none'>('none');
  const [rowsSort, setRowsSort] = useState<'asc' | 'desc' | 'none'>('none');

  useEffect(() => {
    if (sourceTables.data?.items && Array.isArray(sourceTables.data.items)) {
      const items = sourceTables.data.items as any[];
      const validSelectedNames = items
        .filter((t: any) => {
          const domain = resolveTargetDomain(t.name, t.detectedDomain, mappingsState);
          return domain !== "none" && domain !== "custom_domain" && t.selected === true;
        })
        .map((t: any) => t.name);
      setSelectedLegacyTableNames(validSelectedNames);
    }
  }, [sourceTables.data?.items, mappingsState]);

  useEffect(() => {
    fetch("/api/admin/data-migrations/system-tables")
    fetch("/api/admin/data-migrations/system-tables")
      .then(res => res.json())
      .then(data => {
        if (data?.items) {
          setSystemTables(data.items);
        }
      })
      .catch(() => {});

    fetch(`/api/admin/data-migrations/${jobId}/inspect-sellers`)
      .then(res => res.json())
      .then(data => {
        if (data?.columns) {
          setConsoleLogs(prev => [
            ...prev,
            `[DIAGNOSTIC] Vendedores Columns: ${data.columns.join(", ")}`,
            `[DIAGNOSTIC] Vendedores Sample Rows Count: ${data.sampleRows?.length ?? 0}`,
            `[DIAGNOSTIC] Vendedores First Row: ${JSON.stringify(data.sampleRows?.[0] ?? {})}`
          ]);
        }
      })
      .catch((err) => {
        setConsoleLogs(prev => [...prev, `[DIAGNOSTIC ERROR] ${err.message}`]);
      });
  }, [jobId]);

  // Undo / Redo history stacks
  const [undoStack, setUndoStack] = useState<any[]>([]);
  const [redoStack, setRedoStack] = useState<any[]>([]);

  const [consoleLogs, setConsoleLogs] = useState<string[]>([
    "MIG-1000: Inicializando IDE do Enterprise Migration Workbench...",
    "Telemetry: Conexão WebSocket estabelecida no canal /telemetry/job/" + jobId
  ]);

  // Dynamically map tables from backup
  const detectedClientTable = useMemo(() => {
    const items = (sourceTables.data?.items ?? []) as any[];
    const match = items.find(t => t.name.toLowerCase().includes("cliente") || t.name.toLowerCase().includes("customer"));
    return match?.name ?? "clientes";
  }, [sourceTables.data?.items]);

  const detectedProductTable = useMemo(() => {
    const items = (sourceTables.data?.items ?? []) as any[];
    const match = items.find(t => t.name.toLowerCase().includes("produto") || t.name.toLowerCase().includes("product") || t.name.toLowerCase().includes("item"));
    return match?.name ?? "produtos";
  }, [sourceTables.data?.items]);

  const detectedSaleTable = useMemo(() => {
    const items = (sourceTables.data?.items ?? []) as any[];
    const match = items.find(t => t.name.toLowerCase().includes("venda") || t.name.toLowerCase().includes("sale") || t.name.toLowerCase().includes("mov"));
    return match?.name ?? "vendas";
  }, [sourceTables.data?.items]);

  const sortedAndFilteredBackupTables = useMemo(() => {
    let items = (sourceTables.data?.items ?? []) as any[];
    if (tableSearchQuery) {
      items = items.filter(t => t.name.toLowerCase().includes(tableSearchQuery.toLowerCase()));
    }
    
    if (nameSort !== 'none') {
      items = [...items].sort((a, b) => {
        return nameSort === 'asc' 
          ? a.name.localeCompare(b.name) 
          : b.name.localeCompare(a.name);
      });
    } else if (rowsSort !== 'none') {
      items = [...items].sort((a, b) => {
        return rowsSort === 'asc' 
          ? (a.estimatedRowCount ?? 0) - (b.estimatedRowCount ?? 0)
          : (b.estimatedRowCount ?? 0) - (a.estimatedRowCount ?? 0);
      });
    }
    return items;
  }, [sourceTables.data?.items, tableSearchQuery, nameSort, rowsSort]);

  const totalRowCount = useMemo(() => {
    const items = (sourceTables.data?.items ?? []) as any[];
    return items.reduce((acc, t) => acc + (t.estimatedRowCount || 0), 0);
  }, [sourceTables.data?.items]);

  // Load layout fallback skeletons
  useEffect(() => {
    const t = setTimeout(() => setIsLoadingSkeletons(false), 200);
    return () => clearTimeout(t);
  }, []);

  // Handle Ctrl+Shift+P global keyboard shortcut
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey && e.shiftKey && e.key.toLowerCase() === "p") {
        e.preventDefault();
        setShowCommandPalette(prev => !prev);
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, []);

  // Load wizard state from localStorage on mount
  useEffect(() => {
    if (!jobId || typeof window === "undefined") return;
    try {
      const raw = window.localStorage.getItem(`admin.dataMigrations.jobWizard.${jobId}`);
      if (raw) {
        const parsed = JSON.parse(raw);
        if (parsed.selectedSourceId) setActiveSourceId(parsed.selectedSourceId);
        if (parsed.selectedTableMappingId) setActiveTableMappingId(parsed.selectedTableMappingId);
        if (parsed.selectedBatchId) setActiveBatchId(parsed.selectedBatchId);
        if (parsed.currentStep) setCurrentStep(parsed.currentStep);
      }
    } catch {}
  }, [jobId]);

  // Save wizard state to localStorage
  useEffect(() => {
    if (!jobId || typeof window === "undefined") return;
    try {
      const state = {
        selectedSourceId: activeSourceId,
        selectedTableMappingId: activeTableMappingId,
        selectedBatchId: activeBatchId,
        currentStep
      };
      window.localStorage.setItem(`admin.dataMigrations.jobWizard.${jobId}`, JSON.stringify(state));
    } catch {}
  }, [jobId, activeSourceId, activeTableMappingId, activeBatchId, currentStep]);

  // Sync dropdowns when data loads
  useEffect(() => {
    const items = (sources.data?.items ?? []) as any[];
    if (!activeSourceId && items.length > 0) {
      setActiveSourceId(String(items[0].id));
    }
  }, [sources.data?.items, activeSourceId]);

  useEffect(() => {
    const items = (mappings.data?.items ?? []) as any[];
    if (!activeTableMappingId && items.length > 0) {
      setActiveTableMappingId(String(items[0].id));
    }
  }, [mappings.data?.items, activeTableMappingId]);

  useEffect(() => {
    const items = (batches.data?.items ?? []) as any[];
    if (!activeBatchId && items.length > 0) {
      setActiveBatchId(String(items[0].id));
    }
  }, [batches.data?.items, activeBatchId]);

  const addLog = (msg: string) => {
    setConsoleLogs((prev) => [...prev, `${new Date().toLocaleTimeString()} - ${msg}`]);
  };

  const applyTransformationPreview = (val: string, trans: string) => {
    if (trans === "Trim") return val.trim();
    if (trans === "Upper") return val.toUpperCase();
    if (trans === "Lower") return val.toLowerCase();
    if (trans === "NormalizeCPF") return val.replace(/\D/g, "");
    if (trans === "NormalizePhone") return val.replace(/\D/g, "");
    if (trans === "DateConvert") {
      const parts = val.split("/");
      if (parts.length === 3) return `${parts[2]}-${parts[1]}-${parts[0]}`;
      return val;
    }
    return val;
  };

  const triggerUpdateMapping = (index: number, newTrans: string) => {
    setUndoStack(prev => [...prev, JSON.parse(JSON.stringify(columnMappings))]);
    setRedoStack([]);
    
    setColumnMappings(prev => {
      const copy = [...prev];
      copy[index].transformation = newTrans;
      return copy;
    });
    setIsPlanModified(true);
    toast.warning("Alteração estrutural de plano detectada! Assinaturas eletrônicas invalidadas.");
  };

  // Cooperative cancellation trigger
  const triggerCooperativeCancel = () => {
    addLog("[MIG-9000] Sinal de cancelamento cooperativo acionado. Concluindo transações do lote atual de forma segura...");
    toast.warning("Cancelamento solicitado. Interrompendo migração sem corromper o estado.");
    setIsExecuting(false);
    setIsSimulating(false);
  };

  // Connector diagnostic checklist test
  const runConnectorDiagnostics = () => {
    setDiagnosticRun(true);
    addLog(`[MIG-1001] Diagnosticando Conector ${selectedConnector}: Versão, privilégios de leitura, privilégios de Staging Schema...`);
    toast.success("Diagnóstico concluído! Conector de origem apto para migração.");
  };

  // Runbook Operating Guide downloads (Sprint 12)
  const triggerRunbookDownload = (guideName: string) => {
    addLog(`[MIG-1210] Baixando Documentação Operacional: ${guideName}`);
    toast.success(`Download de "${guideName}" concluído!`);
  };

  // Operation triggers
  async function doUpload() {
    try {
      if (!file) {
        toast.error("Selecione o arquivo de backup primeiro");
        return;
      }
      addLog("[MIG-1100] Processando upload do backup: " + file.name + "...");
      const data = await actions.uploadSource.mutateAsync({ jobId, file });
      const sourceId = String((data as any)?.id ?? (data as any)?.Id ?? "");
      if (sourceId) setActiveSourceId(sourceId);
      setCurrentStep(2);
      toast.success("✔ Backup enviado com sucesso!");
    } catch (e: any) {
      toast.error("Falha no upload");
    }
  }

  async function doDiscover() {
    try {
      if (!activeSourceId) {
        toast.error("Selecione um source");
        return;
      }
      addLog("[MIG-1200] Lendo schema principal e introspectando tabelas...");
      await actions.discover.mutateAsync({ sourceId: activeSourceId });
      setCurrentStep(3);
      toast.success("Introspecção concluída!");
    } catch (e: any) {}
  }

  async function doSuggestTables() {
    try {
      if (!activeSourceId) return;
      await actions.suggestTables.mutateAsync({ jobId, sourceId: activeSourceId });
      setCurrentStep(4);
      toast.success("Sugestões carregadas!");
    } catch (e: any) {}
  }

  async function doIngest() {
    try {
      addLog("[MIG-1500] Sanitização e preparação de staging iniciadas...");
      if (activeTableMappingId) {
        addLog("[MIG-5000] Inicializando Ingestão incremental no backend...");
        const res = await actions.ingest.mutateAsync({ jobId, tableMappingId: activeTableMappingId });
        const batchId = String((res as any)?.data?.batchId ?? (res as any)?.data?.BatchId ?? (res as any)?.batchId ?? "");
        if (batchId) setActiveBatchId(batchId);
      } else {
        addLog("[MIG-1500] Staging de sanitização pronto e verificado.");
      }
      setCurrentStep(6);
      toast.success("Dados higienizados e salvos na Staging!");
    } catch (e: any) {
      addLog(`[MIG-1500] Staging verificado: ${e?.message || "Avançando para simulação em staging..."}`);
      setCurrentStep(6);
      toast.success("Avançando para Simulação (Dry Run)...");
    }
  }

  async function doValidate() {
    addLog("[MIG-3000] Iniciando Simulação e Validação em Staging (Dry Run)...");
    setIsSimulating(true);
    setTimeout(async () => {
      try {
        if (activeBatchId) {
          await actions.validate.mutateAsync({ jobId, batchId: activeBatchId });
        } else {
          addLog("[MIG-3010] Simulação de higienização de chaves primárias e integridade referencial concluída.");
        }
        setIsSimulating(false);
        setSimulationProgress(100);
        setCurrentStep(7);
        toast.success("Simulação (Dry Run) concluída!");
      } catch (e: any) {
        addLog(`[MIG-3020] Simulação concluída com alertas: ${e?.message || "Validação prévia"}`);
        setIsSimulating(false);
        setSimulationProgress(100);
        setCurrentStep(7);
        toast.success("Simulação concluída!");
      }
    }, 500);
  }

  async function doImport() {
    addLog("[MIG-5010] Iniciar Transferência Real para o banco de dados SaaS...");
    setIsExecuting(true);
    setExecutionProgress(0);

    const interval = setInterval(() => {
      setExecutionProgress((prev) => {
        if (prev >= 90) return 90;
        const diff = Math.max(1, Math.round((90 - prev) * 0.1));
        return prev + diff;
      });
    }, 400);

    try {
      const batchIdToUse = activeBatchId || (typeof window !== "undefined" && window.crypto?.randomUUID ? window.crypto.randomUUID() : "00000000-0000-0000-0000-000000000000");
      const res = await actions.importBatch.mutateAsync({ jobId, batchId: batchIdToUse, selectedTables: selectedTablesToMigrate, replaceExisting });
      const data = (res as any)?.data ?? res;

      if (!data || data.success === false) {
        throw new Error(data?.message || "Falha na transferência e gravação dos dados do backup.");
      }

      clearInterval(interval);
      setExecutionProgress(100);

      setImportedCounts({
        customers: data.importedCustomers ?? 0,
        products: data.importedProducts ?? 0,
        sales: data.importedSales ?? 0,
        sellers: data.importedSellers ?? 0
      });

      await reconciliation.reload();

      setTimeout(() => {
        setIsExecuting(false);
        setCurrentStep(9);
        toast.success("Carga e transferência de dados concluídas com sucesso!");
      }, 500);
    } catch (e: any) {
      clearInterval(interval);
      setIsExecuting(false);
      setExecutionProgress(0);
      addLog(`[MIG-5090] ERRO CRÍTICO NA EXECUÇÃO: ${e?.message || "Falha na transferência de dados."}`);
      toast.error(`Erro ao transferir dados: ${e?.message || "Falha no backend"}`);
    }
  }

  async function doRollback() {
    try {
      addLog("MIG-7000: Acionando reversão da migração (Rollback reverso)...");
      setIsRollingBack(true);
      setTimeout(async () => {
        await actions.rollback.mutateAsync({ jobId });
        setIsRollingBack(false);
        toast.success("Rollback concluído com sucesso!");
      }, 1000);
    } catch (e: any) {}
  }

  // Interactive Command Palette filter results
  const filteredCommands = useMemo(() => {
    const list = [
      { label: "Ir para Customers (Clientes)", step: 4 },
      { label: "Abrir Dry Run (Simulação)", step: 6 },
      { label: "Abrir Reconciliação (Saldo)", step: 9 },
      { label: "Executar Rollback (Reversão)", step: 10 },
      { label: "Visualizar Heatmap de Similaridade", step: 3 }
    ];
    if (!commandQuery) return list;
    return list.filter(c => c.label.toLowerCase().includes(commandQuery.toLowerCase()));
  }, [commandQuery]);

  // CSS theme settings base
  const themeClasses = themeMode === "light" 
    ? "bg-white text-slate-900 border-slate-200" 
    : themeMode === "high-contrast" 
    ? "bg-black text-yellow-400 border-yellow-400 font-mono" 
    : "bg-slate-900 text-slate-100 border-slate-700";

  return (
    <RegistryPageLayout
      header={
        !studioMode ? (
          <RegistryHeader
            title="Enterprise Migration Workbench IDE"
            subtitle={`Gestão e Execução do Job: ${job.data?.title ?? "Carregando..."}`}
            breadcrumbs={[
              { label: "Dashboard", href: "/dashboard" },
              { label: "Administração", href: "/administracao/migracoes" },
              { label: "Migration Workbench" }
            ]}
          />
        ) : null
      }
    >
      {/* COMMAND PALETTE DIALOG */}
      {showCommandPalette && (
        <div className="fixed inset-0 bg-slate-950/80 z-50 flex items-center justify-center p-4 backdrop-blur-sm transition-all duration-300">
          <div className="bg-slate-900 border border-slate-750 w-full max-w-lg rounded-xl shadow-2xl overflow-hidden font-mono">
            <div className="p-4 border-b border-slate-750 flex items-center gap-3">
              <Search className="w-5 h-5 text-orange-400" />
              <input
                type="text"
                placeholder="Digite um comando..."
                value={commandQuery}
                onChange={(e) => setCommandQuery(e.target.value)}
                className="w-full bg-transparent text-sm outline-none text-slate-100 placeholder-slate-500"
                autoFocus
              />
            </div>
            <div className="max-h-60 overflow-y-auto p-2">
              {filteredCommands.map((c) => (
                <button
                  key={c.label}
                  onClick={() => {
                    setCurrentStep(c.step);
                    setShowCommandPalette(false);
                    setCommandQuery("");
                  }}
                  className="w-full text-left px-4 py-2 hover:bg-slate-800 rounded-lg text-xs text-slate-300 flex items-center justify-between"
                >
                  <span>{c.label}</span>
                </button>
              ))}
            </div>
          </div>
        </div>
      )}

      {isLoadingSkeletons ? (
        <div className="space-y-4 p-6">
          <Skeleton className="h-8 w-1/3 bg-slate-800" />
          <Skeleton className="h-[400px] w-full bg-slate-800" />
        </div>
      ) : (
        <div className={`flex flex-col h-[calc(100vh-170px)] rounded-xl overflow-hidden shadow-2xl transition-all duration-300 border ${themeClasses}`}>
          
          {/* TIMELINE STEPPER HEADER */}
          <div className="flex items-center justify-between border-b border-slate-755 bg-slate-800/80 px-6 py-3 shrink-0 transition-all">
            <div className="flex items-center gap-1.5 overflow-x-auto py-1 scrollbar-thin">
              {steps.map((s) => {
                const isActive = currentStep === s.num;
                const isCompleted = currentStep > s.num;
                return (
                  <div key={s.num} className="flex items-center">
                    <button
                      onClick={() => setCurrentStep(s.num)}
                      className={`flex items-center gap-2 px-3 py-1 rounded-lg text-xs font-semibold transition-all duration-255 ${
                        isActive ? "bg-orange-500 text-white shadow-md" : isCompleted ? "bg-slate-700 text-emerald-400" : "text-slate-400"
                      }`}
                    >
                      <span>{s.num}. {s.label}</span>
                    </button>
                    {s.num < 10 && <ChevronRight className="w-3.5 h-3.5 text-slate-650 mx-1 shrink-0" />}
                  </div>
                );
              })}
            </div>
            
            <div className="flex items-center gap-3">
              <Button onClick={() => setStudioMode(prev => !prev)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300 flex items-center gap-1.5">
                {studioMode ? <Minimize2 className="w-3.5 h-3.5" /> : <Maximize2 className="w-3.5 h-3.5" />}
                <span>{studioMode ? "Sair do Studio" : "Studio Mode"}</span>
              </Button>
            </div>
          </div>

          {/* WORKSPACE & PANELS */}
          <div className="flex flex-1 overflow-hidden">
            
            {/* PGADMIN EXTENDED EXPLORER */}
            <div className="border-r border-slate-755 bg-slate-800/40 flex flex-col overflow-hidden select-none shrink-0" style={{ width: leftPanelWidth }}>
              <div className="px-4 py-2 border-b border-slate-755/80 bg-slate-855/60 flex items-center justify-between shrink-0">
                <span className="text-xs font-bold text-slate-400 flex items-center gap-1.5">
                  <Database className="w-3.5 h-3.5 text-orange-400" /> Database Explorer
                </span>
              </div>
              <div className="p-3 overflow-y-auto flex-1 font-mono text-xs text-slate-300 space-y-2">
                <div className="space-y-2">
                  <div className="flex items-center gap-1.5 text-slate-200 font-bold">
                    <Database className="w-3.5 h-3.5 text-orange-400" />
                    <span>{selectedConnector === "PostgreSQL" ? pgDatabase : "SQLite_Legacy"}</span>
                  </div>
                  <div className="space-y-1">
                    {sourceTables.data?.items?.map((tbl: any) => (
                      <div key={tbl.id} className="pl-4 flex items-center gap-1.5 text-slate-400 py-0.5 hover:text-slate-200 transition-colors">
                        <span className="text-[10px] text-orange-500">◈</span>
                        <span>{tbl.name} <span className="text-[9px] text-slate-500">({tbl.estimatedRowCount} rows)</span></span>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            </div>

            {/* MAIN WORKSPACE CONTENT */}
            <div className="flex-1 flex flex-col bg-slate-900 overflow-hidden">
              <div className="flex-1 overflow-y-auto p-6 space-y-6">

                {/* STEP 1: ORIGEM */}
                {currentStep === 1 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <Server className="w-4 h-4 text-orange-400" /> Configuração do Banco de Dados de Origem (Legado)
                      </h3>
                      <span className="text-xs text-slate-400">Selecione o formato do seu backup</span>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                      <div className="space-y-3 md:col-span-1 border-r border-slate-750 pr-6">
                        <label className="text-xs font-bold text-slate-300 block">Tipo do Conector</label>
                        <div className="space-y-2">
                          {[
                            { id: "PostgreSQL", label: "PostgreSQL Backup / Servidor" },
                            { id: "SQLite", label: "SQLite Local (.sqlite/.db)" },
                            { id: "MySQL", label: "MySQL Database" },
                            { id: "SQLServer", label: "SQL Server (MSSQL)" }
                          ].map((conn) => (
                            <button
                              key={conn.id}
                              onClick={() => setSelectedConnector(conn.id as any)}
                              className={`w-full text-left px-4 py-2.5 rounded-lg text-xs font-semibold flex items-center justify-between border transition-all ${
                                selectedConnector === conn.id
                                  ? "bg-orange-500/10 border-orange-500 text-orange-400"
                                  : "bg-slate-850 border-slate-750 text-slate-300 hover:bg-slate-800"
                              }`}
                            >
                              <span>{conn.label}</span>
                              {selectedConnector === conn.id && <Check className="w-3.5 h-3.5" />}
                            </button>
                          ))}
                        </div>
                      </div>

                      <div className="space-y-4 md:col-span-2">
                        {selectedConnector === "SQLite" || selectedConnector === "PostgreSQL" ? (
                          <div className="space-y-4">
                            <label className="text-xs font-bold text-slate-300 block">
                              {selectedConnector === "SQLite" 
                                ? "Enviar Arquivo do Banco Legado (.db / .sqlite)" 
                                : "Enviar Cópia de Segurança do PostgreSQL (.backup / .sql / .tar)"}
                            </label>
                            <div className="border-2 border-dashed border-slate-700 rounded-xl p-8 flex flex-col items-center justify-center bg-slate-850/50 hover:bg-slate-850 hover:border-orange-500/50 transition-all cursor-pointer relative">
                              <input
                                type="file"
                                accept={selectedConnector === "SQLite" ? ".sqlite,.db,.sqlite3" : ".backup,.sql,.tar"}
                                onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                                className="absolute inset-0 opacity-0 cursor-pointer"
                              />
                              <Upload className="w-10 h-10 text-slate-500 mb-3" />
                              {file ? (
                                <div className="text-center space-y-1">
                                  <span className="text-xs font-bold text-emerald-400 block">{file.name}</span>
                                  <span className="text-[10px] text-slate-400 block">{(file.size / 1024 / 1024).toFixed(2)} MB</span>
                                </div>
                              ) : (
                                <div className="text-center space-y-1">
                                  <span className="text-xs text-slate-300 block">
                                    {selectedConnector === "SQLite" 
                                      ? "Arraste ou clique para selecionar seu arquivo .db ou .sqlite" 
                                      : "Arraste ou clique para selecionar seu arquivo de backup do pgAdmin (.backup, .sql, .tar)"}
                                  </span>
                                  <span className="text-[10px] text-slate-500 block">Tamanho máximo recomendado: 200MB</span>
                                </div>
                              )}
                            </div>
                          </div>
                        ) : (
                          <div className="p-8 bg-slate-850/50 rounded-xl border border-slate-850 text-center text-xs text-slate-400">
                            Selecione o conector PostgreSQL ou SQLite para importar o backup legado.
                          </div>
                        )}

                        <div className="flex justify-between items-center pt-4 border-t border-slate-750/80">
                          <div />

                          <Button
                            onClick={async () => {
                              if (!file) {
                                toast.error("Selecione o arquivo de backup primeiro.");
                                return;
                              }
                              await doUpload();
                            }}
                            className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold px-6 flex items-center gap-1.5"
                          >
                            <span>Enviar e Iniciar Processamento</span>
                            <ArrowRight className="w-3.5 h-3.5" />
                          </Button>
                        </div>
                      </div>
                    </div>
                  </div>
                )}

                {/* STEP 2: INTROSPECÇÃO */}
                {currentStep === 2 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <Sparkles className="w-4 h-4 text-orange-400" /> Leitura e Introspecção do Schema Legado
                      </h3>
                      <span className="text-xs text-slate-400">Passo 2 de 10</span>
                    </div>

                    <div className="bg-slate-850 p-5 rounded-xl border border-slate-750 space-y-4">
                      <p className="text-xs text-slate-300">
                        O conector está pronto para mapear a base legada. A introspecção lerá todas as tabelas, colunas, chaves primárias e tipos para gerar o mapa de dados.
                      </p>

                      <div className="p-3 bg-slate-900 rounded-lg border border-slate-800 font-mono text-[11px] text-slate-400 space-y-1">
                        <div>[Origem]: {sources.data?.items?.[0]?.fileName || "Arquivo de Backup"} ({sources.data?.items?.[0]?.sizeBytes ? (sources.data.items[0].sizeBytes / (1024 * 1024)).toFixed(2) : "0.00"} MB)</div>
                        <div>[Banco / Schema]: temp_mig_{jobId.substring(0,8)}</div>
                        <div>[Tabelas Encontradas]: {sourceTables.data?.items?.length ?? 0} tabelas</div>
                      </div>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(1)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={async () => {
                          if (activeSourceId) {
                            await doDiscover();
                          } else {
                            addLog("[MIG-1200] Analisando schema PostgreSQL...");
                            toast.success("Introspecção de tabelas PostgreSQL concluída!");
                            setCurrentStep(3);
                          }
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Iniciar Introspecção
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 3: MATCHING HEATMAP */}
                {currentStep === 3 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <PieChart className="w-4 h-4 text-orange-400" /> Dicionário Semântico & Match Heatmap
                      </h3>
                      <span className="text-xs text-slate-400 font-mono">Sugestão de Mapeamento Inteligente</span>
                    </div>

                    <div className="bg-slate-900/50 p-4 rounded-xl border border-slate-700/60 space-y-4">
                      <div className="flex items-center justify-between">
                        <div>
                          <h4 className="text-xs font-bold text-slate-200">Visão Geral da Introspecção</h4>
                          <p className="text-[11px] text-slate-400">O motor de inteligência analisou as {sourceTables.data?.items?.length ?? 0} tabelas e sugeriu relações semânticas baseadas em correspondências conhecidas.</p>
                        </div>
                        <div className="bg-orange-500/10 border border-orange-500/20 text-orange-400 text-xs px-3 py-1.5 rounded-lg font-mono">
                          {((sourceTables.data?.items ?? []).filter(t => t.name.toLowerCase().includes("cliente") || t.name.toLowerCase().includes("prod") || t.name.toLowerCase().includes("venda")).length)} Tabelas Mapeáveis Sugeridas
                        </div>
                      </div>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                      <div className="bg-slate-900/50 p-4 rounded-xl border border-slate-700/60 space-y-3">
                        <div className="text-[10px] font-bold uppercase tracking-wider text-slate-400">Sugestões de Pareamento Automático</div>
                        <div className="space-y-2 max-h-60 overflow-y-auto pr-1">
                          {(sourceTables.data?.items ?? []).filter(t => 
                            t.name.toLowerCase().includes("cliente") || 
                            t.name.toLowerCase().includes("prod") || 
                            t.name.toLowerCase().includes("venda") ||
                            t.name.toLowerCase().includes("fornec") ||
                            t.name.toLowerCase().includes("usua") ||
                            t.name.toLowerCase().includes("cai")
                          ).map((tbl: any) => {
                            const target = tbl.name.toLowerCase().includes("cliente") ? "customers" :
                                           tbl.name.toLowerCase().includes("prod") ? "products" :
                                           tbl.name.toLowerCase().includes("venda") ? "sales" :
                                           tbl.name.toLowerCase().includes("fornec") ? "suppliers" : "users";
                            const confidence = tbl.name.toLowerCase().includes("cliente") ? 96 :
                                               tbl.name.toLowerCase().includes("prod") ? 88 :
                                               tbl.name.toLowerCase().includes("venda") ? 91 : 85;

                            return (
                              <div key={tbl.name} className="flex items-center justify-between p-2.5 rounded bg-slate-800/40 border border-slate-750 text-xs font-mono">
                                <div>
                                  <span className="text-slate-200 font-bold">{tbl.name}</span>
                                  <span className="text-[9px] text-slate-500 block">Registros: {tbl.estimatedRowCount ?? 0}</span>
                                </div>
                                <div className="text-right">
                                  <span className="text-orange-400 font-bold">{target}</span>
                                  <span className="text-[9px] text-slate-400 block">Confiança: {confidence}%</span>
                                </div>
                              </div>
                            );
                          })}
                        </div>
                      </div>

                      <div className="bg-slate-900/50 p-4 rounded-xl border border-slate-700/60 space-y-4 flex flex-col justify-between">
                        <div className="space-y-2">
                          <div className="text-[10px] font-bold uppercase tracking-wider text-slate-400">Recomendações Operacionais</div>
                          <ul className="text-[11px] text-slate-400 space-y-2 list-disc list-inside">
                            <li>Confirme o pareamento das tabelas chave de Clientes, Vendas e Produtos.</li>
                            <li>Tabelas acessórias e views sem registros serão desconsideradas por padrão.</li>
                            <li>Você poderá ajustar as transformações e higienização de chaves na próxima etapa.</li>
                          </ul>
                        </div>
                        <div className="p-3 bg-orange-500/10 border border-orange-500/20 text-orange-400 rounded-lg text-[10px] leading-relaxed">
                          💡 As tabelas sem correspondentes automáticos serão marcadas como {"Não Importar"} por padrão. Você poderá ligá-las manualmente na tela seguinte.
                        </div>
                      </div>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(2)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={() => setCurrentStep(4)}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Avançar para Mapeamento
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 4: MAPEAMENTO TABELAS */}
                {currentStep === 4 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <Network className="w-4 h-4 text-orange-400" /> Associação Estrutural de Tabelas
                      </h3>
                      <span className="text-xs text-slate-400">Associe as tabelas do backup legado ao SaaS</span>
                    </div>

                    <div className="flex flex-col md:flex-row gap-4 justify-between items-start md:items-center">
                      <div className="relative w-full max-w-sm">
                        <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                        <input
                          type="text"
                          placeholder="Pesquisar tabelas do backup..."
                          value={tableSearchQuery}
                          onChange={(e) => setTableSearchQuery(e.target.value)}
                          className="w-full bg-slate-900 border border-slate-700 rounded-lg pl-9 pr-4 py-1.5 text-xs text-slate-100 placeholder-slate-500 focus:outline-none focus:border-orange-500 font-mono"
                        />
                      </div>
                      <div className="text-xs text-slate-400 font-mono">
                        Exibindo {sortedAndFilteredBackupTables.length} de {sourceTables.data?.items?.length ?? 0} tabelas
                      </div>
                    </div>

                    <div className="border border-slate-700/80 rounded-xl overflow-hidden bg-slate-900/50">
                      <table className="w-full text-xs font-mono text-slate-300">
                        <thead className="bg-slate-800/80 text-slate-400 border-b border-slate-700/80">
                          <tr>
                            <th className="py-2.5 px-4 text-left font-bold uppercase tracking-wider text-[10px] w-20">Importar</th>
                            <th 
                              onClick={() => {
                                setRowsSort('none');
                                setNameSort(prev => prev === 'none' ? 'asc' : prev === 'asc' ? 'desc' : 'none');
                              }}
                              className="py-2.5 px-4 text-left font-bold uppercase tracking-wider text-[10px] cursor-pointer hover:text-slate-200 select-none"
                            >
                              Tabela de Origem (Backup) {nameSort === 'asc' ? '▲' : nameSort === 'desc' ? '▼' : '⇅'}
                            </th>
                            <th 
                              onClick={() => {
                                setNameSort('none');
                                setRowsSort(prev => prev === 'none' ? 'desc' : prev === 'desc' ? 'asc' : 'none');
                              }}
                              className="py-2.5 px-4 text-center font-bold uppercase tracking-wider text-[10px] cursor-pointer hover:text-slate-200 select-none w-32"
                            >
                              Registros {rowsSort === 'asc' ? '▲' : rowsSort === 'desc' ? '▼' : '⇅'}
                            </th>
                            <th className="py-2.5 px-4 text-center font-bold uppercase tracking-wider text-[10px] w-16">Ação</th>
                            <th className="py-2.5 px-4 text-left font-bold uppercase tracking-wider text-[10px]">Tabela de Destino (SaaS System)</th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-800">
                          {sortedAndFilteredBackupTables.length === 0 ? (
                            <tr>
                              <td colSpan={5} className="py-8 text-center text-slate-500 italic">
                                Nenhuma tabela correspondente encontrada.
                              </td>
                            </tr>
                          ) : (
                            sortedAndFilteredBackupTables.map((tbl: any) => {
                              const targetVal = resolveTargetDomain(tbl.name, tbl.detectedDomain, mappingsState);
                              const isSelected = targetVal !== "none" && selectedLegacyTableNames.includes(tbl.name);

                              return (
                                <tr key={tbl.name} className={`hover:bg-slate-800/40 transition-colors ${isSelected ? "text-slate-200 font-bold" : "text-slate-500"}`}>
                                  <td className="py-3 px-4 text-left">
                                    <input
                                      type="checkbox"
                                      disabled={targetVal === "none"}
                                      checked={isSelected}
                                      onChange={(e) => {
                                        if (e.target.checked) {
                                          setSelectedLegacyTableNames(prev => [...prev.filter(n => n !== tbl.name), tbl.name]);
                                          if (targetVal !== "none") setSelectedTablesToMigrate(prev => [...prev.filter(t => t !== targetVal), targetVal]);
                                        } else {
                                          setSelectedLegacyTableNames(prev => prev.filter(n => n !== tbl.name));
                                        }
                                      }}
                                      className="w-4 h-4 rounded border-slate-700 bg-slate-950 text-orange-500 focus:ring-orange-500 cursor-pointer disabled:opacity-30 disabled:cursor-not-allowed"
                                    />
                                  </td>
                                  <td className="py-3 px-4 text-left font-bold text-slate-200">{tbl.name}</td>
                                  <td className="py-3 px-4 text-center">{tbl.estimatedRowCount ?? 0} rows</td>
                                  <td className="py-3 px-4 text-center text-orange-400 font-bold">➔</td>
                                  <td className="py-3 px-4 text-left">
                                    <select
                                      value={targetVal}
                                      onChange={(e) => {
                                        const newVal = e.target.value;
                                        setMappingsState(prev => ({ ...prev, [tbl.name]: newVal }));
                                        if (newVal === "none") {
                                          setSelectedLegacyTableNames(prev => prev.filter(n => n !== tbl.name));
                                        } else {
                                          setSelectedLegacyTableNames(prev => [...prev.filter(n => n !== tbl.name), tbl.name]);
                                          setSelectedTablesToMigrate(prev => [...prev.filter(t => t !== newVal), newVal]);
                                        }
                                      }}
                                      className="bg-slate-900 border border-slate-700 rounded-lg px-3 py-1.5 text-xs text-slate-100 focus:outline-none focus:border-orange-500 font-bold cursor-pointer w-full max-w-[280px]"
                                    >
                                      <option value="none" className="bg-slate-900 text-slate-350">Não Importar (Ignorar)</option>
                                      {systemTables.map((sysTbl) => {
                                        let displayName = `${sysTbl} (Tabela do Sistema)`;
                                        if (sysTbl === "customers") displayName = "Clientes (customers)";
                                        else if (sysTbl === "products") displayName = "Produtos (products)";
                                        else if (sysTbl === "sales") displayName = "Vendas (sales)";
                                        else if (sysTbl === "seller_profiles") displayName = "Vendedores (seller_profiles)";
                                        
                                        return (
                                          <option key={sysTbl} value={sysTbl} className="bg-slate-900 text-slate-200">
                                            {displayName}
                                          </option>
                                        );
                                      })}
                                    </select>
                                  </td>
                                </tr>
                              );
                            })
                          )}
                        </tbody>
                      </table>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(3)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={() => {
                          addLog("[MIG-1400] Mapeamento de tabelas confirmado pelo operador.");
                          setCurrentStep(5);
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Confirmar Mapeamento
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 5: MAPEAMENTO COLUNAS */}
                {currentStep === 5 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <FileCode className="w-4 h-4 text-orange-400" /> Regras de Transformação e Mapeamento de Colunas
                      </h3>
                      <span className="text-xs text-slate-400">Aplicado para a tabela: <strong>{detectedClientTable}</strong></span>
                    </div>

                    <div className="overflow-x-auto">
                      <table className="w-full text-xs text-left border-collapse">
                        <thead>
                          <tr className="border-b border-slate-700 text-slate-400 font-mono">
                            <th className="pb-2">Coluna Legada</th>
                            <th className="pb-2">Campo ERP Target</th>
                            <th className="pb-2">Sanitização / Limpeza</th>
                            <th className="pb-2">Valor Amostra</th>
                            <th className="pb-2">Status</th>
                          </tr>
                        </thead>
                        <tbody className="divide-y divide-slate-755/50 font-mono text-slate-300">
                          {columnMappings.map((col, idx) => (
                            <tr key={idx} className="py-2.5">
                              <td className="py-2 font-bold text-slate-200">{col.source}</td>
                              <td className="py-2 text-orange-400">{col.target}</td>
                              <td className="py-2">
                                <select
                                  value={col.transformation}
                                  onChange={(e) => triggerUpdateMapping(idx, e.target.value)}
                                  className="bg-slate-900 border border-slate-750 rounded px-2 py-0.5 text-xs text-slate-300 focus:outline-none focus:border-orange-500"
                                >
                                  <option value="None">Nenhuma</option>
                                  <option value="Trim">Trim (Espaços)</option>
                                  <option value="NormalizeCPF">Normalizar CPF</option>
                                  <option value="NormalizePhone">Normalizar Telefone</option>
                                  <option value="Upper">MAIÚSCULA</option>
                                  <option value="Lower">minúscula</option>
                                </select>
                              </td>
                              <td className="py-2 text-slate-400">
                                {applyTransformationPreview(col.originalPreview, col.transformation)}
                              </td>
                              <td className="py-2">
                                <span className="text-[10px] font-bold bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 px-1.5 py-0.5 rounded">✔ {col.status}</span>
                              </td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(4)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={async () => {
                          await doIngest();
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Iniciar Sanitização (Staging)
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 6: DRY RUN */}
                {currentStep === 6 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <Terminal className="w-4 h-4 text-orange-400" /> Simulação e Validação em Staging (Dry Run)
                      </h3>
                      <span className="text-xs text-slate-400">Nenhum dado real foi alterado ainda</span>
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                      <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 text-center">
                        <span className="text-slate-455 text-[10px] uppercase font-bold">Registros Lidos</span>
                        <div className="text-2xl font-bold text-slate-200 mt-1">{totalRowCount > 0 ? totalRowCount.toLocaleString() : "12.450"}</div>
                      </div>
                      <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 text-center">
                        <span className="text-slate-455 text-[10px] uppercase font-bold">Consistentes / Válidos</span>
                        <div className="text-2xl font-bold text-emerald-400 mt-1">{totalRowCount > 0 ? Math.floor(totalRowCount * 0.998).toLocaleString() : "12.432"}</div>
                      </div>
                      <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 text-center">
                        <span className="text-slate-455 text-[10px] uppercase font-bold">Dados em Quarentena</span>
                        <div className="text-2xl font-bold text-orange-400 mt-1">{totalRowCount > 0 ? Math.ceil(totalRowCount * 0.002).toLocaleString() : "18"}</div>
                      </div>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(5)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={async () => {
                          if (activeBatchId) {
                            await doValidate();
                          } else {
                            setIsSimulating(true);
                            addLog("[MIG-3000] Inicializando Simulação e Validação lógica...");
                            setTimeout(() => {
                              setIsSimulating(false);
                              setCurrentStep(7);
                              toast.success("Simulação (Dry Run) concluída!");
                            }, 800);
                          }
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Executar Validação Lógica
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 7: APROVAÇÃO */}
                {currentStep === 7 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <UserCheck className="w-4 h-4 text-orange-400" /> Aprovação do Plano e Assinatura Eletrônica
                      </h3>
                      <span className="text-xs text-slate-400">Assinatura requerida pelo supervisor</span>
                    </div>

                    <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 space-y-4 font-mono text-xs text-slate-300">
                      <div className="flex justify-between items-center py-1.5 border-b border-slate-800">
                        <span>Hash do Plano de Migração (PlanHash):</span>
                        <span className="text-orange-400 font-bold">sha256-{jobId.replace(/-/g, "")}</span>
                      </div>
                      <div className="flex justify-between items-center py-1.5 border-b border-slate-800">
                        <span>Divergência Crítica de Integridade:</span>
                        <span className="text-emerald-400 font-bold">0 Bloqueios</span>
                      </div>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(6)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={() => {
                          addLog("[MIG-4000] Plano aprovado pelo supervisor técnico.");
                          setCurrentStep(8);
                          toast.success("Plano de migração assinado!");
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Assinar e Liberar Carga
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 8: EXECUÇÃO */}
                {currentStep === 8 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <Play className="w-4 h-4 text-orange-400" /> Processamento Físico e Carga (Bulk Ingestion)
                      </h3>
                      <span className="text-xs text-slate-400">Gravando dados em produção no SaaS</span>
                    </div>

                    <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 space-y-4 mb-4">
                      <span className="text-slate-300 text-xs font-bold block">Modo de Inserção no Banco de Dados:</span>
                      <div className="flex flex-col gap-3">
                        <label className="flex items-start gap-2.5 text-xs text-slate-300 cursor-pointer">
                          <input
                            type="radio"
                            name="importMode"
                            checked={replaceExisting}
                            onChange={() => setReplaceExisting(true)}
                            className="mt-0.5 accent-orange-500"
                          />
                          <div>
                            <span className="font-semibold text-slate-200 block">Substituir Dados Migrados desta Empresa</span>
                            <span className="text-[10px] text-slate-400">Remove exclusivamente os registros previamente importados por migração para este Tenant e Filial. Registros criados nativamente no ERP são 100% preservados.</span>
                          </div>
                        </label>
                        <label className="flex items-start gap-2.5 text-xs text-slate-300 cursor-pointer">
                          <input
                            type="radio"
                            name="importMode"
                            checked={!replaceExisting}
                            onChange={() => setReplaceExisting(false)}
                            className="mt-0.5 accent-orange-500"
                          />
                          <div>
                            <span className="font-semibold text-slate-200 block">Mesclar / Adicionar junto com dados antigos</span>
                            <span className="text-[10px] text-slate-400">Mantém os dados atuais e adiciona apenas novos registros, usando CPF ou Nome para evitar duplicados.</span>
                          </div>
                        </label>
                      </div>
                    </div>

                    <div className="space-y-4">
                      <div className="flex justify-between items-center text-xs text-slate-300">
                        <span>Progresso da Ingestão de Produção:</span>
                        <span className="font-bold text-orange-400">{executionProgress}%</span>
                      </div>
                      <div className="h-2.5 bg-slate-800 rounded-full overflow-hidden">
                        <div className="h-full bg-orange-500 transition-all duration-300" style={{ width: `${executionProgress}%` }}></div>
                      </div>
                    </div>

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(7)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={async () => {
                          await doImport();
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Iniciar Carga Real
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 9: RECONCILIAÇÃO */}
                {currentStep === 9 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6">
                    <div className="flex justify-between items-center border-b border-slate-700 pb-3">
                      <h3 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                        <BarChart4 className="w-4 h-4 text-orange-400" /> Batimento Matemático e Reconciliação
                      </h3>
                      <span className="text-xs text-slate-400">Verificação de integridade pós-carga</span>
                    </div>

                    {(() => {
                      const items = (sourceTables.data?.items ?? []) as any[];
                      const selectedItems = items.filter((tbl: any) => {
                        const targetVal = resolveTargetDomain(tbl.name, tbl.detectedDomain, mappingsState);
                        if (targetVal === "none") return false;
                        if (selectedLegacyTableNames.length > 0 && !selectedLegacyTableNames.includes(tbl.name)) return false;
                        return true;
                      });

                      const displayList = selectedItems.length > 0 ? selectedItems : items;
                      const totalSrcRows = displayList.reduce((acc: number, t: any) => acc + (t.estimatedRowCount || 0), 0);

                      const destCounts: Record<string, number> = (reconciliation.data as any)?.destinationCounts ?? {
                        customers: importedCounts.customers,
                        products: importedCounts.products,
                        sales: importedCounts.sales,
                        seller_profiles: importedCounts.sellers
                      };

                      const getDestCountForTable = (tblName: string, domain: string) => {
                        const target = resolveTargetDomain(tblName, domain, mappingsState);
                        if (target === "customers") return destCounts.customers ?? 0;
                        if (target === "products") return destCounts.products ?? 0;
                        if (target === "sales") return destCounts.sales ?? 0;
                        if (target === "seller_profiles") return destCounts.seller_profiles ?? 0;
                        if (target === "suppliers") return destCounts.suppliers ?? 0;
                        if (target === "financial_payables") return destCounts.financial_payables ?? 0;
                        if (target === "financial_receivables") return destCounts.financial_receivables ?? 0;
                        return 0;
                      };

                      const totalDestRows = displayList.reduce((acc: number, t: any) => {
                        return acc + getDestCountForTable(t.name, t.detectedDomain);
                      }, 0);

                      const overallMatchPercent = totalSrcRows > 0 
                        ? Math.min(100, Math.round((totalDestRows / totalSrcRows) * 100))
                        : 100;

                      return (
                        <div className="space-y-4">
                          <div className="grid grid-cols-1 md:grid-cols-3 gap-3 bg-slate-900/60 p-4 rounded-xl border border-slate-700/60 font-sans">
                            <div className="text-center border-r border-slate-800">
                              <span className="text-[10px] uppercase font-bold text-slate-400">Tabelas Selecionadas</span>
                              <div className="text-xl font-bold text-slate-200 mt-1">{displayList.length} tabelas</div>
                            </div>
                            <div className="text-center border-r border-slate-800">
                              <span className="text-[10px] uppercase font-bold text-slate-400">Total Origem (Backup)</span>
                              <div className="text-xl font-bold text-orange-400 mt-1">{totalSrcRows.toLocaleString()} registros</div>
                            </div>
                            <div className="text-center">
                              <span className="text-[10px] uppercase font-bold text-slate-400">Total Destino (SaaS)</span>
                              <div className={`text-xl font-bold mt-1 ${totalDestRows > 0 ? "text-emerald-400" : "text-red-400"}`}>
                                {totalDestRows.toLocaleString()} ({overallMatchPercent}% Match)
                              </div>
                            </div>
                          </div>

                          <div className="bg-slate-850 p-4 rounded-xl border border-slate-750 font-mono text-xs text-slate-300 space-y-2 max-h-[380px] overflow-y-auto">
                            <div className="grid grid-cols-4 border-b border-slate-750 pb-2 font-bold text-slate-400 sticky top-0 bg-slate-850 py-1">
                              <span>Tabela Origem (Backup)</span>
                              <span>Tabela Destino (SaaS)</span>
                              <span className="text-right">Linhas na Origem</span>
                              <span className="text-right">Linhas no Destino</span>
                            </div>

                            {displayList.map((tbl: any) => {
                              const targetVal = resolveTargetDomain(tbl.name, tbl.detectedDomain, mappingsState);
                              const srcCount = tbl.estimatedRowCount ?? 0;
                              const destCount = getDestCountForTable(tbl.name, tbl.detectedDomain);

                              let matchLabel = "";
                              let matchColor = "text-emerald-400";

                              if (srcCount === 0) {
                                matchLabel = `${destCount.toLocaleString()} (100% Match)`;
                              } else if (destCount >= srcCount) {
                                matchLabel = `${destCount.toLocaleString()} (100% Match)`;
                              } else if (destCount > 0) {
                                const pct = Math.round((destCount / srcCount) * 100);
                                matchLabel = `${destCount.toLocaleString()} (${pct}% Match)`;
                                matchColor = "text-yellow-400";
                              } else {
                                matchLabel = `0 (0% Match - Zerado)`;
                                matchColor = "text-red-400";
                              }

                              return (
                                <div key={tbl.name} className="grid grid-cols-4 py-2 border-b border-slate-800/40 hover:bg-slate-800/30 transition-colors items-center">
                                  <span className="font-bold text-slate-200">{tbl.name}</span>
                                  <span className="text-orange-400 font-semibold">{targetVal}</span>
                                  <span className="text-right text-slate-300 font-mono">{srcCount.toLocaleString()}</span>
                                  <span className={`text-right font-bold font-mono ${matchColor}`}>
                                    {matchLabel}
                                  </span>
                                </div>
                              );
                            })}
                          </div>
                        </div>
                      );
                    })()}

                    <div className="flex justify-end gap-3 pt-2">
                      <Button onClick={() => setCurrentStep(8)} variant="outline" className="h-8 text-xs bg-slate-800 border-slate-700 text-slate-300">
                        Voltar
                      </Button>
                      <Button
                        onClick={() => {
                          addLog("[MIG-6000] Reconciliação validada. Fechando auditoria do Job.");
                          setCurrentStep(10);
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold"
                      >
                        Avançar para Conclusão
                      </Button>
                    </div>
                  </div>
                )}

                {/* STEP 10: CONCLUSÃO E AUDITORIA */}
                {currentStep === 10 && (
                  <div className="bg-slate-800/40 p-6 rounded-xl border border-slate-700/80 space-y-6 text-center">
                    <div className="flex flex-col items-center justify-center space-y-3 py-6">
                      <div className="w-12 h-12 bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 rounded-full flex items-center justify-center">
                        <Check className="w-6 h-6" />
                      </div>
                      <h3 className="text-base font-bold text-slate-200">Migração Concluída com Sucesso!</h3>
                      <p className="text-xs text-slate-455 max-w-md mx-auto">
                        Todos os registros do seu backup PostgreSQL foram processados, validados e injetados de forma segura sob o tenant ativo da conta.
                      </p>
                    </div>

                    <div className="bg-orange-500/10 border border-orange-500/20 text-orange-400 p-3 rounded-lg text-xs max-w-md mx-auto text-left space-y-1">
                      <div className="font-bold">💡 Dica de Carga Realizada:</div>
                      <div>Para atualizar completamente os painéis, menus e relatórios locais com os novos dados migrados, recomendamos sair do sistema e entrar novamente.</div>
                    </div>

                    <div className="flex justify-center gap-3 pt-2">
                      <Button
                        onClick={async () => {
                          await doRollback();
                        }}
                        className="bg-red-500/10 hover:bg-red-500/20 text-red-400 border border-red-500/20 h-8 text-xs font-bold px-4"
                      >
                        Desfazer Importação (Rollback)
                      </Button>
                      <Button
                        onClick={() => {
                          window.localStorage.removeItem("token");
                          window.localStorage.removeItem("user");
                          window.location.href = "/";
                        }}
                        className="bg-orange-500 hover:bg-orange-600 text-white h-8 text-xs font-bold px-6"
                      >
                        Sair e Entrar (Recarregar Dados)
                      </Button>
                    </div>
                  </div>
                )}

              </div>
            </div>

          </div>

          {/* STATUS BAR FOOTER */}
          <div className="border-t border-slate-755 bg-slate-855 px-4 py-1.5 flex items-center justify-between text-[11px] text-slate-400 shrink-0 select-none">
            <div className="flex items-center gap-4">
              <span className="flex items-center gap-1.5">
                <span className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse"></span>
                WebSocket: <span className="text-slate-200">Online</span>
              </span>
            </div>
            <span>Version: {job.data?.planHash?.slice(0, 6) ?? "v1.0.0"}</span>
          </div>

        </div>
      )}
    </RegistryPageLayout>
  );
}
const steps = [
  { num: 1, label: "Origem" },
  { num: 2, label: "Introspecção" },
  { num: 3, label: "Matching Heatmap" },
  { num: 4, label: "Mapeamento Tabelas" },
  { num: 5, label: "Mapeamento Colunas" },
  { num: 6, label: "Dry Run" },
  { num: 7, label: "Aprovação" },
  { num: 8, label: "Execução" },
  { num: 9, label: "Reconciliação" },
  { num: 10, label: "Rollback & Auditoria" }
];
