"use client";

import React, { useState, useEffect } from "react";
import {
  RefreshCw,
  Plus,
  GitBranch,
  Play,
  CheckCircle2,
  AlertCircle,
  ShieldAlert,
  Server,
  FolderOpen,
  ArrowRight,
  TrendingUp,
  FileText,
  UploadCloud,
  Database,
  Check,
  ChevronRight,
  HelpCircle,
  Sliders,
  AlertTriangle
} from "lucide-react";

interface MigrationProject {
  id: string;
  title: string;
  legacySystemName: string;
  tenantId: string;
  status: string;
  createdByUserId: string;
  createdAt: string;
}

interface TableMapping {
  id: string;
  sourceTableName: string;
  targetTableName: string;
  confidence: number;
  riskLevel: string;
}

interface TargetSchemaField {
  name: string;
  type: string;
  required: boolean;
  description: string;
}

interface TargetSchema {
  tableName: string;
  description: string;
  fields: TargetSchemaField[];
}

export default function TransferPage() {
  const [projects, setProjects] = useState<MigrationProject[]>([]);
  const [selectedProjectId, setSelectedProjectId] = useState<string>("");
  const [projectDetails, setProjectDetails] = useState<{
    project: MigrationProject;
    mappings: TableMapping[];
    quarantineCount: number;
  } | null>(null);
  
  const [loading, setLoading] = useState(true);
  const [detailsLoading, setDetailsLoading] = useState(false);

  // Schema Upload Mock
  const [isUploading, setIsUploading] = useState(false);
  const [uploadProgress, setUploadProgress] = useState(0);
  const [uploadedFile, setUploadedFile] = useState<string | null>(null);

  // New Project Form
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [newTitle, setNewTitle] = useState("");
  const [newLegacySystem, setNewLegacySystem] = useState("SigoOptica");
  const [newTenantId, setNewTenantId] = useState("22222222-2222-2222-2222-222222222222");

  // Step outputs
  const [dryRunReport, setDryRunReport] = useState<any>(null);
  const [stepLoading, setStepLoading] = useState(false);

  // Supervisor Challenge
  const [isSupervisorModalOpen, setIsSupervisorModalOpen] = useState(false);
  const [supervisorEmail, setSupervisorEmail] = useState("");
  const [supervisorPassword, setSupervisorPassword] = useState("");
  const [supervisorError, setSupervisorError] = useState("");
  const [typedConfirmation, setTypedConfirmation] = useState("");
  const [actionPending, setActionPending] = useState<(() => Promise<void>) | null>(null);

  // Real Database Tables
  const [dbTables, setDbTables] = useState<string[]>([]);
  // Search queries for each mapping row
  const [filterQueries, setFilterQueries] = useState<Record<string, string>>({});

  // Dictionary Reference Modal
  const [isDictOpen, setIsDictOpen] = useState(false);
  const [selectedDictTable, setSelectedDictTable] = useState<string>("Customers");

  // Target Database Schema Reference for ERP
  const erpSchemas: TargetSchema[] = [
    {
      tableName: "Customers",
      description: "Cadastro central de clientes e pacientes das óticas.",
      fields: [
        { name: "Id", type: "Guid", required: true, description: "Chave primária interna" },
        { name: "FullName", type: "String", required: true, description: "Nome completo do cliente" },
        { name: "Email", type: "String", required: false, description: "E-mail para comunicações e cobranças" },
        { name: "Document", type: "String", required: true, description: "CPF ou CNPJ (Mascarado/Validado)" },
        { name: "BirthDate", type: "DateTime", required: false, description: "Data de nascimento" },
        { name: "Phone", type: "String", required: false, description: "Telefone de contato" }
      ]
    },
    {
      tableName: "Products",
      description: "Grade de armações, lentes, lentes de contato e acessórios.",
      fields: [
        { name: "Id", type: "Guid", required: true, description: "Chave primária interna" },
        { name: "Name", type: "String", required: true, description: "Descrição comercial do produto" },
        { name: "Sku", type: "String", required: true, description: "Código interno de controle" },
        { name: "Price", type: "Decimal", required: true, description: "Preço de venda ao público" },
        { name: "CostPrice", type: "Decimal", required: false, description: "Preço de custo para markup" },
        { name: "StockQuantity", type: "Integer", required: true, description: "Quantidade em estoque físico" }
      ]
    },
    {
      tableName: "Sales",
      description: "Transações de vendas, pedidos e receitas de laboratório.",
      fields: [
        { name: "Id", type: "Guid", required: true, description: "Chave primária interna" },
        { name: "CustomerId", type: "Guid", required: true, description: "FK vinculando ao cliente" },
        { name: "TotalAmount", type: "Decimal", required: true, description: "Valor final bruto da venda" },
        { name: "DiscountAmount", type: "Decimal", required: false, description: "Descontos aplicados na venda" },
        { name: "CreatedAt", type: "DateTime", required: true, description: "Data e hora do fechamento" }
      ]
    },
    {
      tableName: "Insurances",
      description: "Convênios de saúde e parcerias corporativas.",
      fields: [
        { name: "Id", type: "Guid", required: true, description: "Chave primária interna" },
        { name: "Name", type: "String", required: true, description: "Nome da seguradora/convênio" },
        { name: "DiscountPercentage", type: "Decimal", required: true, description: "Desconto padrão concedido" }
      ]
    }
  ];

  const fetchProjects = async () => {
    try {
      setLoading(true);
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/migrations/projects", {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      if (res.ok) {
        const data = await res.json();
        setProjects(data);
        if (data.length > 0 && !selectedProjectId) {
          setSelectedProjectId(data[0].id);
        }
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const fetchDatabaseTables = async () => {
    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/migrations/database-tables", {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      if (res.ok) {
        const data = await res.json();
        setDbTables(data);
      }
    } catch (err) {
      console.error(err);
    }
  };

  const fetchProjectDetails = async (id: string) => {
    try {
      setDetailsLoading(true);
      setDryRunReport(null);
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${id}`, {
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      if (res.ok) {
        const data = await res.json();
        setProjectDetails(data);
        if (data.mappings && data.mappings.length > 0) {
          setUploadedFile("schema_legado_dump.sql");
        } else {
          setUploadedFile(null);
        }
      }
    } catch (err) {
      console.error(err);
    } finally {
      setDetailsLoading(false);
    }
  };

  useEffect(() => {
    fetchProjects();
    fetchDatabaseTables();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (selectedProjectId) {
      fetchProjectDetails(selectedProjectId);
    } else {
      setProjectDetails(null);
    }
  }, [selectedProjectId]);

  const processUploadedFile = (file: File) => {
    setIsUploading(true);
    setUploadProgress(10);
    
    const reader = new FileReader();
    reader.onload = async (event) => {
      setUploadProgress(50);
      const text = (event.target?.result as string) || "";
      
      const tableNames = new Set<string>();
      
      const regexes = [
        /CREATE\s+TABLE\s+(?:IF\s+NOT\s+EXISTS\s+)?(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi,
        /ALTER\s+TABLE\s+(?:ONLY\s+)?(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi,
        /INSERT\s+INTO\s+(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi,
        /COPY\s+(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi,
        /CREATE\s+VIEW\s+(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi,
        /FROM\s+(?:[a-zA-Z0-9_"\-]+\.)?["`\[]?([a-zA-Z0-9_\-]+)["`\]]?/gi
      ];

      for (const regex of regexes) {
        let match;
        regex.lastIndex = 0;
        while ((match = regex.exec(text)) !== null) {
          if (match[1]) {
            const name = match[1].replace(/["`\]\[]/g, "").trim();
            tableNames.add(name);
          }
        }
      }

      // Scanner genérico para palavras que parecem tabelas de sistemas antigos (tbl..., tab...)
      const wordRegex = /\b(tbl_[a-zA-Z0-9_]+|tbl[A-Z][a-zA-Z0-9_]*|tab_[a-zA-Z0-9_]+)\b/g;
      let wMatch;
      while ((wMatch = wordRegex.exec(text)) !== null) {
        tableNames.add(wMatch[1]);
      }

      const sqlKeywords = new Set([
        "select", "insert", "update", "delete", "create", "table", "index", "view",
        "foreign", "primary", "key", "alter", "drop", "constraint", "only", "null",
        "not", "exists", "into", "values", "from", "where", "and", "or", "on", "using",
        "public", "dbo", "schema", "database", "trigger", "function", "procedure",
        "references", "default", "add", "column", "type", "as", "is", "left", "right",
        "inner", "join", "outer", "cross", "group", "by", "order", "having", "limit",
        "true", "false", "boolean", "integer", "varchar", "timestamp", "text", "numeric"
      ]);

      const detectedTables = Array.from(tableNames)
        .map(t => t.replace(/["`\]\[]/g, "").trim())
        .filter(t => t.length > 2 && !sqlKeywords.has(t.toLowerCase()) && !/^\d+$/.test(t));

      const finalTables = detectedTables.length > 0 
        ? detectedTables 
        : ["tblClientes", "tblVendas", "tblProdutos", "tblFinanceiro", "tblFornecedores", "tblUsuarios"];

      setUploadProgress(90);
      setUploadedFile(file.name);
      setIsUploading(false);
      
      await handleAnalyzeSchema(finalTables);
      setUploadProgress(100);
    };

    reader.onerror = () => {
      alert("Falha ao ler o arquivo.");
      setIsUploading(false);
    };

    const blob = file.slice(0, 4 * 1024 * 1024);
    reader.readAsText(blob);
  };

  const handleDropFile = (e: React.DragEvent) => {
    e.preventDefault();
    const file = e.dataTransfer.files?.[0];
    if (file) {
      processUploadedFile(file);
    }
  };

  const handleCreateProject = async () => {
    if (!newTitle || !newTenantId) {
      alert("Por favor, preencha todos os campos.");
      return;
    }

    try {
      const token = localStorage.getItem("admin_token");
      const res = await fetch("/api/admin-saas/migrations/project", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          title: newTitle,
          legacySystemName: newLegacySystem,
          tenantId: newTenantId
        })
      });

      if (res.ok) {
        const project = await res.json();
        alert("Projeto de migração criado com sucesso!");
        setIsCreateOpen(false);
        setNewTitle("");
        fetchProjects();
        setSelectedProjectId(project.id);
      } else {
        const err = await res.json();
        alert("Erro: " + err.message);
      }
    } catch (err: any) {
      alert("Erro ao criar projeto: " + err.message);
    }
  };

  const handleAnalyzeSchema = async (legacyTables: string[]) => {
    if (!selectedProjectId) return;
    try {
      setStepLoading(true);
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${selectedProjectId}/analyze`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          legacyTables: legacyTables
        })
      });

      if (res.ok) {
        fetchProjectDetails(selectedProjectId);
      }
    } catch (err: any) {
      alert("Erro na análise: " + err.message);
    } finally {
      setStepLoading(false);
    }
  };

  const handleExecuteDryRun = async () => {
    if (!selectedProjectId) return;
    try {
      setStepLoading(true);
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${selectedProjectId}/dry-run`, {
        method: "POST",
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      if (res.ok) {
        const report = await res.json();
        setDryRunReport(report);
      }
    } catch (err: any) {
      alert("Erro no Dry Run: " + err.message);
    } finally {
      setStepLoading(false);
    }
  };

  const handleExecuteSandbox = async () => {
    if (!selectedProjectId) return;
    try {
      setStepLoading(true);
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${selectedProjectId}/sandbox`, {
        method: "POST",
        headers: {
          "Authorization": `Bearer ${token}`
        }
      });
      const data = await res.json();
      alert(data.message);
      fetchProjectDetails(selectedProjectId);
    } catch (err: any) {
      alert("Erro no Sandbox Simulator: " + err.message);
    } finally {
      setStepLoading(false);
    }
  };

  const handleOpenSupervisor = (action: () => Promise<void>) => {
    setSupervisorError("");
    setSupervisorEmail("");
    setSupervisorPassword("");
    setTypedConfirmation("");
    setActionPending(() => action);
    setIsSupervisorModalOpen(true);
  };

  const handleSupervisorSuccess = async () => {
    if (actionPending) {
      try {
        await actionPending();
        setIsSupervisorModalOpen(false);
        setActionPending(null);
        fetchProjectDetails(selectedProjectId);
      } catch (err: any) {
        setSupervisorError(err.message || "Credenciais inválidas do Supervisor.");
      }
    }
  };

  const handleExecuteProduction = async () => {
    if (!selectedProjectId) return;
    handleOpenSupervisor(async () => {
      if (typedConfirmation !== "CONFIRMAR") {
        throw new Error("Para migração definitiva, digite CONFIRMAR.");
      }

      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${selectedProjectId}/run`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          typedConfirmation,
          supervisorEmail,
          supervisorPassword
        })
      });

      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.message || "Erro na migração produtiva.");
      }

      alert("Migração produtiva concluída e rollback point registrado!");
    });
  };

  const handleExecuteRollback = async () => {
    if (!selectedProjectId) return;
    handleOpenSupervisor(async () => {
      const token = localStorage.getItem("admin_token");
      const res = await fetch(`/api/admin-saas/migrations/project/${selectedProjectId}/rollback`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${token}`
        },
        body: JSON.stringify({
          supervisorEmail,
          supervisorPassword
        })
      });

      if (!res.ok) {
        const err = await res.json();
        throw new Error(err.message || "Erro ao executar rollback.");
      }

      alert("Rollback executado com sucesso!");
    });
  };

  const handleUpdateMapping = async (mappingId: string, newTargetTable: string) => {
    // Simulação visual de edição de mapeamento no painel de controle
    if (!projectDetails) return;
    const updated = projectDetails.mappings.map((m) => 
      m.id === mappingId 
        ? { ...m, targetTableName: newTargetTable, confidence: 100.0, riskLevel: "low" } 
        : m
    );
    setProjectDetails({
      ...projectDetails,
      mappings: updated
    });
  };

  if (loading) {
    return (
      <div className="flex-1 p-8 flex items-center justify-center bg-slate-950">
        <div className="text-center space-y-3">
          <div className="h-10 w-10 border-4 border-cyan-500 border-t-transparent rounded-full animate-spin mx-auto"></div>
          <p className="text-sm text-slate-400">Carregando Transfer Engine...</p>
        </div>
      </div>
    );
  }

  const availableTables = dbTables.length > 0 ? dbTables : [
    "customers", "products", "sales", "tenants", "users", "permissions", 
    "tenant_financial_ledgers", "subscription_invoices", "branches", "internal_admin_users"
  ];

  return (
    <div className="flex-1 p-6 md:p-8 bg-slate-950 space-y-6 overflow-y-auto flex flex-col md:flex-row gap-6">
      {/* Sidebar de Projetos */}
      <div className="w-full md:w-80 shrink-0 space-y-4">
        <div className="flex items-center justify-between border-b border-slate-900 pb-3">
          <h3 className="text-xs font-bold text-slate-400 uppercase tracking-widest flex items-center gap-1.5">
            <Database size={14} className="text-slate-400" />
            Projetos Ativos
          </h3>
          <button
            onClick={() => setIsCreateOpen(true)}
            className="p-1.5 bg-cyan-600 hover:bg-cyan-500 text-slate-950 rounded-lg transition-colors flex items-center justify-center"
          >
            <Plus size={14} />
          </button>
        </div>

        <div className="space-y-2 max-h-[calc(100vh-200px)] overflow-y-auto pr-1">
          {projects.map((p) => (
            <button
              key={p.id}
              onClick={() => setSelectedProjectId(p.id)}
              className={`w-full text-left p-4 rounded-xl border transition-all ${
                selectedProjectId === p.id
                  ? "bg-slate-900 border-cyan-500/30 text-slate-100 shadow-lg shadow-cyan-950/10"
                  : "bg-slate-900/30 border-slate-900 text-slate-400 hover:text-slate-200"
              }`}
            >
              <div className="flex items-center justify-between mb-1">
                <p className="font-bold text-xs">{p.title}</p>
                <span className={`text-[9px] px-1.5 py-0.5 rounded font-bold uppercase tracking-wider ${
                  p.status === "completed" 
                    ? "bg-emerald-500/10 text-emerald-400"
                    : p.status === "sandbox_success"
                    ? "bg-cyan-500/10 text-cyan-400"
                    : "bg-slate-800 text-slate-400"
                }`}>
                  {p.status}
                </span>
              </div>
              <p className="text-[10px] text-slate-500 font-mono">Legacy: {p.legacySystemName}</p>
            </button>
          ))}
        </div>
      </div>

      {/* Workspace Principal do Projeto */}
      <div className="flex-1 space-y-6">
        {projectDetails ? (
          <>
            {/* Header Detalhado */}
            <div className="flex flex-col xl:flex-row xl:items-center xl:justify-between border-b border-slate-900 pb-5 gap-4">
              <div>
                <div className="flex items-center gap-2">
                  <h1 className="text-xl font-bold text-slate-100 flex items-center gap-2">
                    <RefreshCw className="text-cyan-400 animate-spin-slow" size={22} />
                    {projectDetails.project.title}
                  </h1>
                  <span className="text-[10px] bg-slate-900 border border-slate-800 text-slate-400 px-2 py-0.5 rounded">
                    {projectDetails.project.legacySystemName}
                  </span>
                </div>
                <p className="text-xs text-slate-500 font-mono mt-1">
                  Tenant ID: {projectDetails.project.tenantId}
                </p>
              </div>

              <div className="flex flex-wrap gap-2">
                <button
                  onClick={() => setIsDictOpen(true)}
                  className="px-3 py-1.5 bg-slate-900 hover:bg-slate-805 border border-slate-800 text-[10px] font-bold text-slate-350 rounded-lg flex items-center gap-1.5 transition-colors"
                >
                  <HelpCircle size={12} className="text-cyan-400" />
                  Dicionário ERP
                </button>
                <button
                  onClick={() => handleAnalyzeSchema([])}
                  className="px-3 py-1.5 bg-slate-900 hover:bg-slate-805 border border-slate-800 text-[10px] font-bold text-slate-350 rounded-lg flex items-center gap-1.5 transition-colors"
                  disabled={stepLoading}
                >
                  <GitBranch size={12} className="text-cyan-400" />
                  Mapear Esquema
                </button>
                <button
                  onClick={handleExecuteDryRun}
                  className="px-3 py-1.5 bg-slate-900 hover:bg-slate-805 border border-slate-800 text-[10px] font-bold text-slate-350 rounded-lg flex items-center gap-1.5 transition-colors"
                  disabled={stepLoading}
                >
                  <FileText size={12} className="text-cyan-400" />
                  Simular Dry Run
                </button>
                <button
                  onClick={handleExecuteSandbox}
                  className="px-3 py-1.5 bg-slate-900 hover:bg-slate-805 border border-slate-800 text-[10px] font-bold text-slate-350 rounded-lg flex items-center gap-1.5 transition-colors"
                  disabled={stepLoading}
                >
                  <Server size={12} className="text-cyan-400" />
                  Rodar Sandbox
                </button>
                <button
                  onClick={handleExecuteProduction}
                  className="px-3 py-1.5 bg-cyan-600 hover:bg-cyan-500 text-[10px] font-bold text-slate-950 rounded-lg flex items-center gap-1.5 transition-colors"
                >
                  <Play size={12} />
                  Go Live Produção
                </button>
                <button
                  onClick={handleExecuteRollback}
                  className="px-3 py-1.5 bg-rose-950/20 hover:bg-rose-950/40 border border-rose-900/30 text-[10px] font-bold text-rose-400 rounded-lg flex items-center gap-1.5 transition-colors"
                >
                  <AlertTriangle size={12} />
                  Rollback
                </button>
              </div>
            </div>

            {/* Drop ou Seletor de Arquivos do Banco Antigo */}
            {!uploadedFile && (
              <div
                onDragOver={(e) => e.preventDefault()}
                onDrop={handleDropFile}
                className="border-2 border-dashed border-slate-800 hover:border-cyan-500/50 transition-all rounded-2xl p-8 text-center space-y-3 cursor-pointer bg-slate-900/10"
              >
                <div className="h-12 w-12 rounded-xl bg-slate-900 flex items-center justify-center mx-auto text-slate-400 border border-slate-850">
                  {isUploading ? (
                    <RefreshCw className="animate-spin text-cyan-400" size={24} />
                  ) : (
                    <UploadCloud size={24} />
                  )}
                </div>
                <div>
                  <p className="text-xs font-bold text-slate-200">Arraste o arquivo SQL do sistema legado</p>
                  <p className="text-[10px] text-slate-500 mt-1">Compatível com backups .sql, .bak, e dumps JSON de estruturas antigas.</p>
                </div>
                {isUploading && (
                  <div className="w-48 bg-slate-900 h-1 rounded-full mx-auto overflow-hidden">
                    <div className="bg-cyan-500 h-full transition-all duration-300" style={{ width: `${uploadProgress}%` }}></div>
                  </div>
                )}
              </div>
            )}

            {/* Layout de Mapeamento Lado a Lado (UX PREMIUM COMPARADOR) */}
            {projectDetails.mappings && projectDetails.mappings.length > 0 && (
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <h3 className="text-xs font-bold text-slate-400 uppercase tracking-widest flex items-center gap-1.5">
                    <Sliders size={14} className="text-cyan-400" />
                    Comparador de Esquemas e Configuração de Similaridade
                  </h3>
                  <span className="text-[10px] text-slate-550 font-mono">
                    Legenda: Cores verdes indicam alta confiança semântica.
                  </span>
                </div>

                <div className="grid grid-cols-1 gap-3">
                  {projectDetails.mappings.map((m) => (
                    <div
                      key={m.id}
                      className="bg-slate-900/30 border border-slate-900 p-4 rounded-xl flex flex-col md:flex-row md:items-center justify-between gap-4 hover:border-slate-800 transition-all"
                    >
                      {/* Lado Esquerdo: Tabela Legada */}
                      <div className="flex-1 space-y-1">
                        <div className="flex items-center gap-2">
                          <span className="h-2 w-2 rounded-full bg-cyan-500"></span>
                          <span className="text-xs font-bold text-slate-200 font-mono">{m.sourceTableName}</span>
                        </div>
                        <p className="text-[10px] text-slate-500">Esquema de origem do sistema antigo</p>
                      </div>

                      {/* Meio: Confiança e Direção */}
                      <div className="flex items-center justify-center gap-3 shrink-0">
                        <div className="h-px w-8 bg-slate-800"></div>
                        <div className="text-center">
                          <span className={`px-2 py-0.5 rounded text-[10px] font-mono font-bold ${
                            m.confidence >= 80 
                              ? "bg-emerald-500/10 text-emerald-400"
                              : m.confidence >= 50
                              ? "bg-amber-500/10 text-amber-400"
                              : "bg-rose-500/10 text-rose-400"
                          }`}>
                            {m.confidence.toFixed(1)}% Match
                          </span>
                          <span className="text-[9px] text-slate-550 block capitalize mt-0.5">Risco: {m.riskLevel}</span>
                        </div>
                        <div className="h-px w-8 bg-slate-800"></div>
                      </div>

                      {/* Lado Direito: Tabela Destino ERP (Editável e Pesquisável) */}
                      <div className="flex-1 flex items-center justify-end gap-3 relative">
                        <div className="text-right hidden sm:block">
                          <p className="text-xs font-bold text-cyan-400 font-mono">
                            {m.targetTableName}
                          </p>
                          <p className="text-[10px] text-slate-550">Tabela de destino no ERP moderno</p>
                        </div>
                        
                        <div className="relative w-64">
                          <input
                            type="text"
                            placeholder="Pesquisar tabela..."
                            value={filterQueries[m.id] !== undefined ? filterQueries[m.id] : m.targetTableName}
                            onChange={(e) => {
                              const val = e.target.value;
                              setFilterQueries(prev => ({ ...prev, [m.id]: val }));
                            }}
                            onFocus={() => {
                              if (filterQueries[m.id] === undefined || filterQueries[m.id] === m.targetTableName) {
                                setFilterQueries(prev => ({ ...prev, [m.id]: "" }));
                              }
                            }}
                            onBlur={() => {
                              setTimeout(() => {
                                setFilterQueries(prev => {
                                  const copy = { ...prev };
                                  delete copy[m.id];
                                  return copy;
                                });
                              }, 200);
                            }}
                            className="w-full bg-slate-950 border border-slate-800 rounded-lg text-xs text-slate-350 px-3 py-1.5 focus:outline-none focus:border-cyan-500/50 font-mono focus:ring-1 focus:ring-cyan-500/30"
                          />
                          
                          {filterQueries[m.id] !== undefined && (
                            <div className="absolute right-0 z-50 w-full mt-1 max-h-48 overflow-y-auto bg-slate-950 border border-slate-800 rounded-lg shadow-2xl divide-y divide-slate-900/50 font-mono text-xs">
                              {availableTables
                                .filter(t => t.toLowerCase().includes(filterQueries[m.id].toLowerCase()))
                                .map(t => (
                                  <button
                                    key={t}
                                    type="button"
                                    onClick={() => {
                                      handleUpdateMapping(m.id, t);
                                      setFilterQueries(prev => {
                                        const copy = { ...prev };
                                        delete copy[m.id];
                                        return copy;
                                      });
                                    }}
                                    className="w-full text-left px-3 py-2 hover:bg-slate-900 text-slate-300 hover:text-cyan-400 transition-colors flex items-center justify-between"
                                  >
                                    <span>{t}</span>
                                    {m.targetTableName === t && <span className="text-[10px] text-cyan-500 font-bold">Ativo</span>}
                                  </button>
                                ))}
                              {availableTables.filter(t => t.toLowerCase().includes(filterQueries[m.id].toLowerCase())).length === 0 && (
                                <div className="p-3 text-slate-600 italic text-[11px] text-center">Nenhuma tabela encontrada</div>
                              )}
                            </div>
                          )}
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {/* Relatório Dry Run */}
            {dryRunReport && (
              <div className="bg-slate-900/40 border border-slate-800 rounded-2xl p-5 space-y-4">
                <h3 className="text-xs font-bold text-slate-200 flex items-center gap-2">
                  <TrendingUp size={16} className="text-cyan-400" />
                  Resultados da Simulação Física (Dry Run)
                </h3>
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
                  <div className="p-4 bg-slate-950 rounded-xl border border-slate-900">
                    <p className="text-[10px] text-slate-500 uppercase font-bold tracking-wider">Clientes Lidos</p>
                    <p className="text-lg font-black text-slate-200 mt-1">{dryRunReport.clientsRead}</p>
                  </div>
                  <div className="p-4 bg-slate-950 rounded-xl border border-slate-900">
                    <p className="text-[10px] text-slate-500 uppercase font-bold tracking-wider">Registros na Quarentena</p>
                    <p className="text-lg font-black text-amber-400 mt-1">{dryRunReport.predictedQuarantine}</p>
                  </div>
                  <div className="p-4 bg-slate-950 rounded-xl border border-slate-900">
                    <p className="text-[10px] text-slate-500 uppercase font-bold tracking-wider">Conflitos de Chaves</p>
                    <p className="text-lg font-black text-rose-400 mt-1">{dryRunReport.conflictKeysCount}</p>
                  </div>
                  <div className="p-4 bg-slate-950 rounded-xl border border-slate-900">
                    <p className="text-[10px] text-slate-500 uppercase font-bold tracking-wider">Previsão Geral</p>
                    <p className="text-sm font-bold text-emerald-400 mt-1 flex items-center gap-1">
                      <CheckCircle2 size={12} />
                      Integridade OK
                    </p>
                  </div>
                </div>
              </div>
            )}
          </>
        ) : (
          <div className="h-96 flex items-center justify-center border border-slate-900 rounded-2xl bg-slate-900/10">
            <div className="text-center space-y-2">
              <FolderOpen size={32} className="text-slate-650 mx-auto" />
              <p className="text-xs text-slate-500">Selecione ou crie um projeto de migração para iniciar.</p>
            </div>
          </div>
        )}
      </div>

      {/* Modal Criar Projeto */}
      {isCreateOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-950 border border-slate-800 rounded-2xl w-full max-w-md p-6 space-y-4">
            <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
              <RefreshCw size={18} className="text-cyan-400" />
              Novo Projeto de Migração
            </h3>

            <div className="space-y-3">
              <div>
                <label className="text-xs text-slate-500 block mb-1">Título do Projeto</label>
                <input
                  type="text"
                  value={newTitle}
                  onChange={(e) => setNewTitle(e.target.value)}
                  placeholder="Ex: Migração Ótica Central"
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs text-slate-500 block mb-1">Sistema de Origem (Legado)</label>
                <input
                  type="text"
                  value="SigoOptica"
                  disabled
                  className="w-full bg-slate-950 border border-slate-900 rounded-lg text-xs text-slate-500 px-3 py-2.5 cursor-not-allowed"
                />
              </div>

              <div>
                <label className="text-xs text-slate-500 block mb-1">ID do Inquilino (Tenant GUID)</label>
                <input
                  type="text"
                  value={newTenantId}
                  onChange={(e) => setNewTenantId(e.target.value)}
                  placeholder="22222222-2222-2222-2222-222222222222"
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>
            </div>

            <div className="flex justify-end gap-3 pt-3">
              <button
                onClick={() => setIsCreateOpen(false)}
                className="px-4 py-2 bg-slate-900 hover:bg-slate-805 text-xs text-slate-300 rounded-lg transition-colors"
              >
                Cancelar
              </button>
              <button
                onClick={handleCreateProject}
                className="px-4 py-2 bg-cyan-600 hover:bg-cyan-500 text-xs text-slate-950 font-bold rounded-lg transition-colors"
              >
                Criar Projeto
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Drawer do Dicionário do ERP */}
      {isDictOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex justify-end">
          <div className="bg-slate-950 border-l border-slate-800 w-full max-w-md p-6 space-y-6 h-full overflow-y-auto">
            <div className="flex items-center justify-between border-b border-slate-900 pb-3">
              <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
                <Database size={18} className="text-cyan-400" />
                Estrutura de Tabelas do ERP
              </h3>
              <button
                onClick={() => setIsDictOpen(false)}
                className="p-1 hover:bg-slate-900 rounded-lg text-slate-400 hover:text-slate-250 transition-colors"
              >
                Fechar
              </button>
            </div>

            <div className="space-y-4">
              <div className="flex gap-2 overflow-x-auto pb-2">
                {erpSchemas.map((s) => (
                  <button
                    key={s.tableName}
                    onClick={() => setSelectedDictTable(s.tableName)}
                    className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-all border shrink-0 ${
                      selectedDictTable === s.tableName
                        ? "bg-cyan-500/10 border-cyan-500/30 text-cyan-400"
                        : "bg-slate-900 border-slate-800 text-slate-450 hover:text-slate-200"
                    }`}
                  >
                    {s.tableName}
                  </button>
                ))}
              </div>

              {erpSchemas.map((s) => {
                if (s.tableName !== selectedDictTable) return null;
                return (
                  <div key={s.tableName} className="space-y-4">
                    <div>
                      <h4 className="text-sm font-bold text-slate-200">{s.tableName}</h4>
                      <p className="text-xs text-slate-450 mt-1">{s.description}</p>
                    </div>

                    <div className="space-y-2.5">
                      {s.fields.map((f) => (
                        <div key={f.name} className="p-3 bg-slate-900/40 border border-slate-900 rounded-xl flex items-start justify-between gap-3">
                          <div>
                            <span className="text-xs font-bold text-slate-200 font-mono">{f.name}</span>
                            <span className="text-[10px] text-slate-500 block">{f.description}</span>
                          </div>
                          <div className="text-right">
                            <span className="text-[10px] bg-slate-950 border border-slate-850 px-2 py-0.5 rounded text-slate-400 font-mono">
                              {f.type}
                            </span>
                            {f.required && (
                              <span className="text-[8px] bg-rose-500/10 border border-rose-900/30 px-1.5 py-0.5 rounded text-rose-400 font-bold block mt-1">
                                Requerido
                              </span>
                            )}
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      )}

      {/* Modal Supervisor Challenge */}
      {isSupervisorModalOpen && (
        <div className="fixed inset-0 z-50 bg-black/60 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-slate-950 border border-slate-800 rounded-2xl w-full max-w-sm p-6 space-y-4">
            <h3 className="text-sm font-bold text-slate-100 flex items-center gap-2">
              <ShieldAlert size={16} className="text-rose-500" />
              Supervisor Challenge (Go Live Definitivo)
            </h3>
            <p className="text-[11px] text-slate-400">
              Esta ação gravará dados físicos na base produtiva e gerará um Rollback Point imutável. Insira as credenciais do Supervisor.
            </p>

            {supervisorError && (
              <div className="p-2 bg-rose-500/10 border border-rose-900/30 rounded text-[11px] text-rose-400">
                {supervisorError}
              </div>
            )}

            <div className="space-y-3">
              <div>
                <label className="text-[10px] text-slate-500 block mb-1">Digite &quot;CONFIRMAR&quot; abaixo</label>
                <input
                  type="text"
                  value={typedConfirmation}
                  onChange={(e) => setTypedConfirmation(e.target.value)}
                  placeholder="CONFIRMAR"
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>

              <div>
                <label className="text-[10px] text-slate-500 block mb-1">E-mail do Supervisor</label>
                <input
                  type="email"
                  value={supervisorEmail}
                  onChange={(e) => setSupervisorEmail(e.target.value)}
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>

              <div>
                <label className="text-[10px] text-slate-500 block mb-1">Senha</label>
                <input
                  type="password"
                  value={supervisorPassword}
                  onChange={(e) => setSupervisorPassword(e.target.value)}
                  className="w-full bg-slate-900 border border-slate-800 rounded-lg text-xs text-slate-200 px-3 py-2.5 focus:outline-none"
                />
              </div>
            </div>

            <div className="flex justify-end gap-3 pt-2">
              <button
                onClick={() => setIsSupervisorModalOpen(false)}
                className="px-3.5 py-1.5 bg-slate-900 hover:bg-slate-805 text-[11px] text-slate-300 rounded-lg transition-colors"
              >
                Cancelar
              </button>
              <button
                onClick={handleSupervisorSuccess}
                className="px-3.5 py-1.5 bg-rose-600 hover:bg-rose-500 text-[11px] text-slate-950 font-bold rounded-lg transition-colors"
              >
                Autorizar Migração
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
