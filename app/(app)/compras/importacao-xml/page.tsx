"use client";

import { useEffect, useState, useMemo, useRef } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Badge } from "@/components/ui/badge";
import { Progress } from "@/components/ui/progress";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import { 
  UploadCloud, 
  AlertCircle, 
  FileText, 
  CheckCircle2, 
  Loader2, 
  Search, 
  Check, 
  X, 
  ShieldAlert, 
  ArrowRight,
  TrendingDown,
  Info
} from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type XmlInvoice = {
  id: string;
  accessKey: string;
  invoiceNumber: string;
  series: string;
  model: string;
  issueDate: string;
  operationDate?: string;
  issuerCnpj: string;
  issuerName: string;
  recipientCnpj: string;
  recipientName: string;
  status: string;
  totalProducts: number;
  freightAmount: number;
  insuranceAmount: number;
  discountAmount: number;
  otherExpensesAmount: number;
  totalTaxes: number;
  invoiceTotal: number;
  importedAt: string;
  supplierId?: string;
  supplierCandidateId?: string;
  purchaseOrderId?: string;
  version: number;
  supplierCandidate?: {
    id: string;
    cnpj: string;
    name: string;
    stateRegistration?: string;
    address?: string;
    status: string;
  };
  items: XmlInvoiceItem[];
  divergences: XmlDivergence[];
  events: XmlEvent[];
};

type XmlInvoiceItem = {
  id: string;
  itemIndex: number;
  productCode: string;
  productDescription: string;
  gtin?: string;
  ncm?: string;
  cfop?: string;
  unit: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
  mappingStatus: "MAPPED" | "SUGGESTED" | "UNMAPPED";
  mappedProductId?: string;
  mappedProductVariantId?: string;
  conversionFactor: number;
};

type XmlDivergence = {
  id: string;
  divergenceType: string;
  severity: "CRITICAL" | "WARNING" | "INFO";
  description: string;
  status: "PENDING" | "RESOLVED";
  resolutionType?: string;
  resolvedAt?: string;
};

type XmlEvent = {
  id: string;
  eventType: string;
  message: string;
  timestamp: string;
};

type Branch = {
  id: string;
  name: string;
};

type PurchaseOrder = {
  id: string;
  number: string;
  supplierName: string;
  totalAmount: number;
};

type RegistryProduct = {
  id: string;
  data: {
    nome: string;
    variacoes?: { id: string; nome: string }[];
  };
};

export default function ImportacaoXmlPage() {
  const [loading, setLoading] = useState(false);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [invoices, setInvoices] = useState<XmlInvoice[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  
  // Upload and job polling states
  const [uploading, setUploading] = useState(false);
  const [jobId, setJobId] = useState<string | null>(null);
  const [jobStatus, setJobStatus] = useState<string | null>(null);
  const [jobFailureMessage, setJobFailureMessage] = useState<string | null>(null);
  const [jobFailureCode, setJobFailureCode] = useState<string | null>(null);
  const [pollingDelay, setPollingDelay] = useState(1500);
  const uploadIdempotencyKeyRef = useRef<string>("");
  const abortControllerRef = useRef<AbortController | null>(null);

  // Drawer / Selection states
  const [selectedInvoiceId, setSelectedInvoiceId] = useState<string | null>(null);
  const [selectedInvoice, setSelectedInvoice] = useState<XmlInvoice | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [actionLoading, setActionLoading] = useState(false);

  // Search product states for mapping
  const [productQuery, setProductQuery] = useState("");
  const [searchedProducts, setSearchedProducts] = useState<RegistryProduct[]>([]);
  const [selectedProductForMap, setSelectedProductForMap] = useState<string>("");
  const [conversionFactor, setConversionFactor] = useState<number>(1);

  // Link Purchase Order states
  const [purchaseOrders, setPurchaseOrders] = useState<PurchaseOrder[]>([]);
  const [selectedPoId, setSelectedPoId] = useState<string>("");

  // Divergence override reason state
  const [overrideReason, setOverrideReason] = useState("");

  // Load initial configurations
  useEffect(() => {
    async function loadBranches() {
      try {
        const res = await fetch("/api/settings/branches");
        if (res.ok) {
          const data = await res.json();
          const items = data?.items ?? data ?? [];
          setBranches(items);
          if (items.length > 0) {
            setSelectedBranchId(items[0].id);
          }
        }
      } catch (err) {
        console.error("Erro ao carregar filiais", err);
      }
    }
    loadBranches();
  }, []);

  // Fetch list of invoices when filters change
  const loadInvoices = async () => {
    setLoading(true);
    try {
      const query = new URLSearchParams();
      if (statusFilter !== "ALL") query.set("status", statusFilter);
      if (searchTerm) query.set("search", searchTerm);
      query.set("page", page.toString());
      query.set("pageSize", "10");

      const res = await fetch(`/api/supplier-invoices?${query.toString()}`);
      if (res.ok) {
        const data = await res.json();
        setInvoices(data.items || []);
        setTotalCount(data.totalCount || 0);
      } else {
        toast.error("Erro ao carregar Notas Fiscais.");
      }
    } catch (err) {
      toast.error("Erro de conexão ao carregar Notas Fiscais.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadInvoices();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [statusFilter, searchTerm, page]);

  // Load specific invoice details when opened
  const loadInvoiceDetails = async (id: string) => {
    try {
      const res = await fetch(`/api/supplier-invoices/${id}`);
      if (res.ok) {
        const data = await res.json();
        setSelectedInvoice(data);
        if (data.purchaseOrderId) {
          setSelectedPoId(data.purchaseOrderId);
        }
      }
    } catch (err) {
      toast.error("Erro ao obter detalhes atualizados da Nota Fiscal.");
    }
  };

  useEffect(() => {
    if (selectedInvoiceId && isDrawerOpen) {
      loadInvoiceDetails(selectedInvoiceId);
    }
  }, [selectedInvoiceId, isDrawerOpen]);

  // Load purchase orders for linking
  useEffect(() => {
    async function loadPOs() {
      try {
        const res = await fetch("/api/purchase-orders?status=Approved");
        if (res.ok) {
          const data = await res.json();
          setPurchaseOrders(data.items || []);
        }
      } catch (err) {
        console.error("Erro ao carregar pedidos de compra", err);
      }
    }
    if (isDrawerOpen) {
      loadPOs();
    }
  }, [isDrawerOpen]);

  // Search products inside the catalog
  useEffect(() => {
    async function searchProducts() {
      if (!productQuery.trim()) {
        setSearchedProducts([]);
        return;
      }
      try {
        const res = await fetch(`/api/cadastros/produtos?q=${encodeURIComponent(productQuery)}`);
        if (res.ok) {
          const data = await res.json();
          setSearchedProducts(data.items || []);
        }
      } catch (err) {
        console.error("Erro ao pesquisar produtos", err);
      }
    }
    const timer = setTimeout(searchProducts, 400);
    return () => clearTimeout(timer);
  }, [productQuery]);

  // Clean abort controller on unmount
  useEffect(() => {
    return () => {
      if (abortControllerRef.current) {
        abortControllerRef.current.abort();
      }
    };
  }, []);

  // Poll Import Job Status with Exponential Backoff
  const pollJobStatus = async (id: string) => {
    if (abortControllerRef.current) abortControllerRef.current.abort();
    abortControllerRef.current = new AbortController();
    const signal = abortControllerRef.current.signal;

    let currentDelay = 1500;
    const maxDelay = 10000;

    const executePoll = async () => {
      if (signal.aborted) return;
      try {
        const res = await fetch(`/api/supplier-invoices/jobs/${id}`, { signal });
        if (!res.ok) return;
        const job = await res.json();

        setJobStatus(job.status);
        if (job.status === "COMPLETED") {
          toast.success("XML processado com sucesso!");
          setUploading(false);
          setJobId(null);
          loadInvoices();
          if (job.supplierInvoiceId) {
            setSelectedInvoiceId(job.supplierInvoiceId);
            setIsDrawerOpen(true);
          }
        } else if (job.status === "FAILED") {
          setJobFailureMessage(job.failureMessage || "Erro desconhecido.");
          setJobFailureCode(job.failureCode || "PROCESSING_FAILED");
          toast.error("O processamento da Nota Fiscal falhou.");
        } else {
          // Double delay with backoff
          currentDelay = Math.min(currentDelay * 1.5, maxDelay);
          setPollingDelay(currentDelay);
          setTimeout(executePoll, currentDelay);
        }
      } catch (err: any) {
        if (err.name !== "AbortError") {
          console.error("Erro no polling", err);
          setTimeout(executePoll, 5000);
        }
      }
    };

    setTimeout(executePoll, currentDelay);
  };

  // Drag and Drop & Upload Handler
  const handleFileUpload = async (event: React.ChangeEvent<HTMLInputElement> | any) => {
    const files = event.target?.files || event.dataTransfer?.files;
    if (!files || files.length === 0) return;

    const file = files[0];
    if (!file.name.endsWith(".xml")) {
      toast.error("Arquivo inválido. Por favor envie um arquivo com extensão .xml.");
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      toast.error("Arquivo muito grande. O limite máximo de tamanho de XML é de 5MB.");
      return;
    }

    setUploading(true);
    setJobId(null);
    setJobStatus("UPLOADING");
    setJobFailureMessage(null);
    setJobFailureCode(null);

    // Generate unique idempotency key once per conscious file upload action
    uploadIdempotencyKeyRef.current = `idemp-xml-${file.name}-${file.size}-${Date.now()}`;

    const formData = new FormData();
    formData.append("file", file);

    try {
      const res = await fetch(`/api/supplier-invoices/import?branchId=${selectedBranchId}`, {
        method: "POST",
        headers: {
          "X-Idempotency-Key": uploadIdempotencyKeyRef.current
        },
        body: formData
      });

      const data = await res.json();

      if (res.status === 409) {
        // XML duplicate detected
        toast.info("Nota Fiscal já importada anteriormente.");
        setUploading(false);
        setJobStatus(null);
        if (data.supplierInvoiceId) {
          setSelectedInvoiceId(data.supplierInvoiceId);
          setIsDrawerOpen(true);
        }
        return;
      }

      if (!res.ok) {
        throw new Error(data.error || "Falha no envio do XML.");
      }

      if (data.jobId) {
        setJobId(data.jobId);
        setJobStatus("QUEUED");
        pollJobStatus(data.jobId);
      }
    } catch (err: any) {
      toast.error(err.message || "Erro interno de envio.");
      setUploading(false);
      setJobStatus(null);
    }
  };

  // Retry Failed Job (if recoverable)
  const handleRetryJob = async () => {
    if (!jobId) return;
    setUploading(true);
    setJobFailureMessage(null);
    setJobFailureCode(null);
    setJobStatus("QUEUED");

    try {
      const res = await fetch(`/api/supplier-invoices/jobs/${jobId}/retry`, {
        method: "POST"
      });
      if (res.ok) {
        pollJobStatus(jobId);
      } else {
        toast.error("Falha ao tentar re-enfileirar o job.");
        setUploading(false);
        setJobStatus("FAILED");
      }
    } catch (err) {
      toast.error("Erro de conexão ao tentar novamente.");
      setUploading(false);
      setJobStatus("FAILED");
    }
  };

  // Approve Supplier Candidate
  const handleApproveSupplierCandidate = async (candidateId: string) => {
    setActionLoading(true);
    try {
      const res = await fetch(`/api/supplier-invoices/candidates/${candidateId}/approve`, {
        method: "POST"
      });
      const data = await res.json();
      if (res.ok) {
        toast.success("Fornecedor homologado com sucesso!");
        if (selectedInvoiceId) loadInvoiceDetails(selectedInvoiceId);
        loadInvoices();
      } else {
        toast.error(data.error || "Erro ao aprovar fornecedor.");
      }
    } catch (err) {
      toast.error("Falha de conexão com o servidor.");
    } finally {
      setActionLoading(false);
    }
  };

  // Reject Supplier Candidate
  const handleRejectSupplierCandidate = async (candidateId: string) => {
    setActionLoading(true);
    try {
      const res = await fetch(`/api/supplier-invoices/candidates/${candidateId}/reject`, {
        method: "POST"
      });
      const data = await res.json();
      if (res.ok) {
        toast.info("Fornecedor candidato rejeitado.");
        setIsDrawerOpen(false);
        loadInvoices();
      } else {
        toast.error(data.error || "Erro ao rejeitar fornecedor.");
      }
    } catch (err) {
      toast.error("Falha de conexão com o servidor.");
    } finally {
      setActionLoading(false);
    }
  };

  // Submit Product Item Mapping
  const handleSaveItemMapping = async (itemId: string) => {
    if (!selectedProductForMap) {
      toast.error("Selecione um produto correspondente no catálogo.");
      return;
    }

    setActionLoading(true);
    try {
      const res = await fetch(`/api/supplier-invoices/${selectedInvoiceId}/items/${itemId}/map`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          productId: selectedProductForMap,
          conversionFactor: conversionFactor
        })
      });

      const data = await res.json();
      if (res.ok) {
        toast.success("Item mapeado com sucesso.");
        setSelectedProductForMap("");
        setProductQuery("");
        if (selectedInvoiceId) loadInvoiceDetails(selectedInvoiceId);
      } else {
        toast.error(data.error || "Falha ao salvar mapeamento.");
      }
    } catch (err) {
      toast.error("Erro de conexão ao salvar mapeamento.");
    } finally {
      setActionLoading(false);
    }
  };

  // Link Purchase Order and Run Divergences
  const handleRunDivergences = async () => {
    if (!selectedPoId || !selectedInvoiceId) return;
    setActionLoading(true);
    try {
      const res = await fetch(`/api/supplier-invoices/${selectedInvoiceId}/run-divergences?purchaseOrderId=${selectedPoId}`, {
        method: "POST"
      });
      const data = await res.json();
      if (res.ok) {
        toast.success("Motor de divergências executado!");
        loadInvoiceDetails(selectedInvoiceId);
      } else {
        toast.error(data.error || "Erro ao rodar divergências.");
      }
    } catch (err) {
      toast.error("Erro de conexão ao rodar divergências.");
    } finally {
      setActionLoading(false);
    }
  };

  // Resolve Divergence
  const handleResolveDivergence = async (divId: string, isOverride: boolean) => {
    if (isOverride && !overrideReason.trim()) {
      toast.error("Para aceitar a divergência (Override), digite um motivo justificado.");
      return;
    }

    setActionLoading(true);
    try {
      const res = await fetch(`/api/supplier-invoices/${selectedInvoiceId}/divergences/${divId}/resolve`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          resolutionType: isOverride ? "OVERRIDE_APPROVED" : "CORRECTED",
          reason: isOverride ? overrideReason : "Correção manual confirmada."
        })
      });

      const data = await res.json();
      if (res.ok) {
        toast.success(isOverride ? "Divergência aceita temporariamente." : "Divergência marcada como corrigida.");
        setOverrideReason("");
        if (selectedInvoiceId) loadInvoiceDetails(selectedInvoiceId);
      } else {
        toast.error(data.error || "Falha ao resolver divergência.");
      }
    } catch (err) {
      toast.error("Erro de conexão ao resolver divergência.");
    } finally {
      setActionLoading(false);
    }
  };

  // Prepare Receipt Draft and Redirect
  const handlePrepareReceipt = async () => {
    if (!selectedInvoiceId) return;
    setActionLoading(true);

    try {
      const res = await fetch(`/api/supplier-invoices/${selectedInvoiceId}/prepare-receipt`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(null) // integral count by default
      });

      const data = await res.json();
      if (res.ok && data.receiptId) {
        toast.success("Rascunho de recebimento gerado com sucesso!", {
          description: "Nenhum saldo físico ou contas a pagar foram gerados ainda. Redirecionando..."
        });
        setIsDrawerOpen(false);
        // Canonical Tela 2 Redirect Route
        window.location.href = `/compras/recebimentos/${data.receiptId}`;
      } else {
        toast.error(data.error || "Falha ao preparar recebimento.");
      }
    } catch (err) {
      toast.error("Erro de conexão ao preparar recebimento.");
    } finally {
      setActionLoading(false);
    }
  };

  // Check if job is retryable
  const isJobRetryable = useMemo(() => {
    if (!jobFailureCode) return false;
    const nonRetryableCodes = [
      "XML_SIGNATURE_INVALID",
      "XML_PARSING_FATAL",
      "XML_RECIPIENT_CNPJ_MISMATCH",
      "XML_KEY_INVALID"
    ];
    return !nonRetryableCodes.includes(jobFailureCode);
  }, [jobFailureCode]);

  const columns: PurchaseColumnDef<XmlInvoice>[] = [
    {
      id: "chave",
      header: "Chave NF-e",
      cell: (row) => <span className="font-mono text-muted-foreground text-[11px]">{row.accessKey.slice(0, 20)}...</span>
    },
    {
      id: "numero",
      header: "Número",
      cell: (row) => <span className="font-semibold">{row.invoiceNumber} / {row.series}</span>
    },
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => <span className="font-bold">{row.issuerName || row.supplierCandidate?.name}</span>,
      enableSorting: true,
      sortingKey: "issuerName"
    },
    {
      id: "valor",
      header: "Valor Total",
      cell: (row) => <span className="font-bold text-foreground">{formatBRL(row.invoiceTotal * 100)}</span>,
      enableSorting: true,
      sortingKey: "invoiceTotal"
    },
    {
      id: "dataEmissao",
      header: "Emissão",
      cell: (row) => <span>{new Date(row.issueDate).toLocaleDateString("pt-BR")}</span>
    },
    {
      id: "status",
      header: "Situação",
      cell: (row) => {
        const labels: Record<string, { text: string; className: string }> = {
          SUPPLIER_REVIEW_REQUIRED: { text: "Homologar Fornecedor", className: "bg-purple-500/10 text-purple-500 border border-purple-500/20" },
          PENDING_MAPPING: { text: "Mapear Produtos", className: "bg-amber-500/10 text-amber-500 border border-amber-500/20" },
          DIVERGENT: { text: "Divergente", className: "bg-rose-500/10 text-rose-500 border border-rose-500/20" },
          READY: { text: "Pronta p/ Receber", className: "bg-emerald-500/10 text-emerald-500 border border-emerald-500/20" },
          RECEIPT_PREPARED: { text: "Rascunho Criado", className: "bg-blue-500/10 text-blue-500 border border-blue-500/20" }
        };
        const st = labels[row.status] || { text: row.status, className: "bg-gray-500/10 text-gray-500 border border-gray-500/20" };
        return <span className={cn("px-2 py-0.5 rounded-full text-[10px] font-bold uppercase", st.className)}>{st.text}</span>;
      }
    }
  ];

  return (
    <PurchasePageLayout isLoading={loading}>
      <PurchasePageHeader
        title="Importação de XML (NF-e)"
        description="Processamento seguro de notas fiscais de entrada com homologação de fornecedores e divergências fiscais."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Importação XML" }
        ]}
      />

      {/* Select branch context */}
      <div className="flex flex-wrap items-center gap-4 bg-muted/20 border border-border p-4 rounded-xl shadow-xs">
        <span className="text-xs font-semibold text-muted-foreground uppercase tracking-wide">Contexto da Filial:</span>
        <Select value={selectedBranchId} onValueChange={setSelectedBranchId}>
          <SelectTrigger className="w-56 h-8 text-xs bg-card">
            <SelectValue placeholder="Selecione a Filial" />
          </SelectTrigger>
          <SelectContent>
            {branches.map(b => (
              <SelectItem key={b.id} value={b.id}>{b.name}</SelectItem>
            ))}
          </SelectContent>
        </Select>
      </div>

      {/* File Dropzone & Job Polling UI */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <div className="md:col-span-2 rounded-2xl border border-dashed border-border/80 bg-card p-8 text-center space-y-4 shadow-xs hover:border-primary/50 transition-colors relative overflow-hidden group">
          <input
            type="file"
            id="xml-file-picker"
            className="absolute inset-0 opacity-0 cursor-pointer"
            accept=".xml"
            disabled={uploading}
            onChange={handleFileUpload}
          />
          <UploadCloud className="h-10 w-10 text-muted-foreground/60 mx-auto group-hover:scale-105 transition-transform" />
          <div>
            <span className="font-bold text-sm block text-foreground">Arraste e solte o XML da NF-e</span>
            <p className="text-[11px] text-muted-foreground mt-1 max-w-md mx-auto">
              Faça upload do arquivo XML da nota fiscal emitida pelo fornecedor. Realizamos trilateral checks concorrentes e auto-match de itens.
            </p>
          </div>
          <Button size="sm" className="rounded-full font-semibold px-5 relative pointer-events-none">
            Selecionar XML
          </Button>
        </div>

        {/* Polling/Progress indicator */}
        <div className="rounded-2xl border border-border/80 bg-card p-6 flex flex-col justify-center space-y-4 shadow-xs">
          <div className="font-bold text-xs uppercase text-muted-foreground tracking-wider flex items-center gap-1.5">
            <Info className="h-3.5 w-3.5" /> Situação da Fila de Importação
          </div>

          {uploading ? (
            <div className="space-y-3">
              <div className="flex items-center justify-between text-xs font-semibold">
                <span className="flex items-center gap-1.5 text-primary">
                  <Loader2 className="h-3.5 w-3.5 animate-spin" /> 
                  {jobStatus === "UPLOADING" ? "Enviando XML..." : jobStatus === "QUEUED" ? "Na Fila..." : "Processando..."}
                </span>
                <span className="text-muted-foreground text-[10px]">Backoff: {pollingDelay}ms</span>
              </div>
              <Progress value={jobStatus === "PROCESSING" ? 65 : jobStatus === "UPLOADING" ? 25 : 10} className="h-1.5" />
            </div>
          ) : jobFailureMessage ? (
            <div className="space-y-3">
              <div className="flex items-start gap-2 bg-rose-500/10 text-rose-500 p-3 rounded-lg border border-rose-500/20 text-xs">
                <AlertCircle className="h-4 w-4 shrink-0 mt-0.5" />
                <div>
                  <span className="font-bold block uppercase tracking-wide text-[10px]">Causa: {jobFailureCode}</span>
                  <p className="text-[11px] leading-relaxed mt-0.5">{jobFailureMessage}</p>
                </div>
              </div>
              {isJobRetryable && (
                <Button size="xs" onClick={handleRetryJob} className="w-full bg-rose-500 hover:bg-rose-600 text-white font-bold rounded-full py-1">
                  Tentar novamente
                </Button>
              )}
            </div>
          ) : (
            <div className="text-center py-6">
              <CheckCircle2 className="h-8 w-8 text-emerald-500/80 mx-auto" />
              <p className="text-[11px] text-muted-foreground mt-2">Sem arquivos na fila de processamento no momento.</p>
            </div>
          )}
        </div>
      </div>

      {/* Filter Tabs */}
      <div className="flex items-center justify-between gap-4 mt-6">
        <Tabs value={statusFilter} onValueChange={setStatusFilter} className="w-auto">
          <TabsList className="bg-muted/30 border border-border rounded-lg p-0.5">
            <TabsTrigger value="ALL" className="text-xs px-3">Todos</TabsTrigger>
            <TabsTrigger value="SUPPLIER_REVIEW_REQUIRED" className="text-xs px-3">Homologar Fornecedor</TabsTrigger>
            <TabsTrigger value="PENDING_MAPPING" className="text-xs px-3">Mapeamento</TabsTrigger>
            <TabsTrigger value="DIVERGENT" className="text-xs px-3">Divergências</TabsTrigger>
            <TabsTrigger value="READY" className="text-xs px-3">Prontos</TabsTrigger>
          </TabsList>
        </Tabs>

        <div className="relative w-64">
          <Search className="absolute left-2.5 top-2.5 h-3.5 w-3.5 text-muted-foreground/60" />
          <Input
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Pesquisar chave, número..."
            className="pl-8 h-8.5 text-xs bg-card"
          />
        </div>
      </div>

      <PurchaseDataTable
        columns={columns}
        data={invoices}
        onRowClick={(row: XmlInvoice) => {
          setSelectedInvoiceId(row.id);
          setSelectedInvoice(row);
          setIsDrawerOpen(true);
        }}
      />

      {/* Detail Drawer */}
      {selectedInvoice && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Nota Fiscal #${selectedInvoice.invoiceNumber} (Série ${selectedInvoice.series})`}
          description={`Chave: ${selectedInvoice.accessKey}`}
          footer={
            selectedInvoice.status === "READY" ? (
              <Button
                onClick={handlePrepareReceipt}
                disabled={actionLoading}
                className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white font-semibold text-xs px-5 flex items-center gap-1.5"
              >
                {actionLoading ? <Loader2 className="h-3.5 w-3.5 animate-spin" /> : <ArrowRight className="h-3.5 w-3.5" />}
                Gerar Rascunho de Recebimento
              </Button>
            ) : null
          }
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-4">
                    <div className="rounded-xl border border-border bg-card p-4 space-y-2">
                      <span className="font-bold text-[10px] uppercase text-muted-foreground block tracking-wider">Dados da Emissão</span>
                      <div className="space-y-1 mt-2">
                        <div><strong className="text-muted-foreground">Emitente:</strong> {selectedInvoice.issuerName}</div>
                        <div><strong className="text-muted-foreground">CNPJ:</strong> {selectedInvoice.issuerCnpj}</div>
                        <div><strong className="text-muted-foreground">Natureza Operação:</strong> {selectedInvoice.model}</div>
                        <div><strong className="text-muted-foreground">Faturamento em:</strong> {new Date(selectedInvoice.issueDate).toLocaleDateString("pt-BR")}</div>
                      </div>
                    </div>

                    <div className="rounded-xl border border-border bg-card p-4 space-y-2">
                      <span className="font-bold text-[10px] uppercase text-muted-foreground block tracking-wider">Totais Fiscais</span>
                      <div className="space-y-1 mt-2">
                        <div className="flex justify-between"><span>Produtos:</span> <span className="font-semibold">{formatBRL(selectedInvoice.totalProducts * 100)}</span></div>
                        <div className="flex justify-between"><span>Frete / Seguros:</span> <span className="font-semibold">{formatBRL((selectedInvoice.freightAmount + selectedInvoice.insuranceAmount) * 100)}</span></div>
                        <div className="flex justify-between"><span>Desconto:</span> <span className="text-emerald-500 font-semibold">-{formatBRL(selectedInvoice.discountAmount * 100)}</span></div>
                        <div className="flex justify-between"><span>Tributos:</span> <span className="font-semibold">{formatBRL(selectedInvoice.totalTaxes * 100)}</span></div>
                        <div className="border-t border-border/80 pt-1 flex justify-between font-bold text-foreground">
                          <span>Total Geral:</span> <span>{formatBRL(selectedInvoice.invoiceTotal * 100)}</span>
                        </div>
                      </div>
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "fornecedor",
              label: "Fornecedor",
              content: (
                <div className="space-y-4 text-xs">
                  {selectedInvoice.status === "SUPPLIER_REVIEW_REQUIRED" && selectedInvoice.supplierCandidate ? (
                    <div className="rounded-xl border border-purple-500/20 bg-purple-500/5 p-5 space-y-4">
                      <div className="flex gap-2 text-purple-500 items-start">
                        <ShieldAlert className="h-5 w-5 shrink-0" />
                        <div>
                          <strong className="block text-sm">Fornecedor não homologado no sistema</strong>
                          <span className="text-[11px] text-muted-foreground leading-relaxed mt-0.5">
                            O CNPJ emitente desta nota fiscal ({selectedInvoice.issuerCnpj}) não corresponde a nenhum fornecedor cadastrado. O pipeline gerou um candidato provisório para revisão manual.
                          </span>
                        </div>
                      </div>

                      <div className="grid grid-cols-2 gap-4 pt-2 border-t border-purple-500/10">
                        <div>
                          <span className="text-muted-foreground block text-[10px] uppercase">Razão Social Candidato</span>
                          <span className="font-bold text-foreground">{selectedInvoice.supplierCandidate.name}</span>
                        </div>
                        <div>
                          <span className="text-muted-foreground block text-[10px] uppercase">CNPJ Candidato</span>
                          <span className="font-bold text-foreground">{selectedInvoice.supplierCandidate.cnpj}</span>
                        </div>
                        <div className="col-span-2">
                          <span className="text-muted-foreground block text-[10px] uppercase">Endereço Fiscal</span>
                          <span className="text-foreground">{selectedInvoice.supplierCandidate.address || "Não informado"}</span>
                        </div>
                      </div>

                      <div className="flex gap-3 pt-2 justify-end">
                        <Button size="xs" variant="outline" onClick={() => handleRejectSupplierCandidate(selectedInvoice.supplierCandidate!.id)} disabled={actionLoading} className="rounded-full text-rose-500 border-rose-500/30 hover:bg-rose-500/10">
                          Rejeitar e Bloquear Importação
                        </Button>
                        <Button size="xs" onClick={() => handleApproveSupplierCandidate(selectedInvoice.supplierCandidate!.id)} disabled={actionLoading} className="rounded-full bg-purple-500 hover:bg-purple-600 text-white font-bold">
                          Aprovar & Homologar Fornecedor
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <div className="p-4 bg-muted/10 rounded-xl border border-border text-center py-8">
                      <Check className="h-8 w-8 text-emerald-500 mx-auto" />
                      <p className="font-semibold text-xs text-foreground mt-2">Emitente já homologado</p>
                      <p className="text-[11px] text-muted-foreground mt-1">Este fornecedor está ativo e devidamente cadastrado no catálogo.</p>
                    </div>
                  )}
                </div>
              )
            },
            {
              value: "mapping",
              label: "Mapeamento de Itens",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="rounded-xl border border-border bg-card p-4 space-y-3">
                    <div className="font-bold text-[10px] uppercase tracking-wider text-muted-foreground">Itens do XML</div>
                    <div className="divide-y divide-border/60 space-y-3">
                      {selectedInvoice.items?.map((item, idx) => (
                        <div key={item.id} className="pt-3 first:pt-0 space-y-2">
                          <div className="flex items-start justify-between">
                            <div>
                              <span className="text-muted-foreground font-mono text-[9px]">#{item.itemIndex}</span>
                              <strong className="block text-foreground mt-0.5">{item.productDescription}</strong>
                              <span className="text-[10px] text-muted-foreground block">Código: {item.productCode} | Quantidade: {item.quantity} {item.unit} | Preço: {formatBRL(item.unitPrice * 100)}</span>
                            </div>
                            <Badge className={cn(
                              "text-[9px] uppercase font-bold",
                              item.mappingStatus === "MAPPED" ? "bg-emerald-500/10 text-emerald-500 border border-emerald-500/20" :
                              item.mappingStatus === "SUGGESTED" ? "bg-amber-500/10 text-amber-500 border border-amber-500/20" :
                              "bg-rose-500/10 text-rose-500 border border-rose-500/20"
                            )}>
                              {item.mappingStatus === "MAPPED" ? "Mapeado" : item.mappingStatus === "SUGGESTED" ? "Sugerido" : "Não Mapeado"}
                            </Badge>
                          </div>

                          {item.mappingStatus !== "MAPPED" && (
                            <div className="bg-muted/10 p-3 rounded-lg border border-border/80 space-y-2 mt-2">
                              <span className="font-semibold block text-[10px]">Mapear ao catálogo interno:</span>
                              <div className="grid grid-cols-3 gap-2">
                                <div className="col-span-2 relative">
                                  <Input
                                    value={productQuery}
                                    onChange={(e) => setProductQuery(e.target.value)}
                                    placeholder="Pesquisar produto no catálogo..."
                                    className="h-8 text-xs pl-8 bg-card"
                                  />
                                  <Search className="absolute left-2.5 top-2.5 h-3 w-3 text-muted-foreground" />
                                </div>
                                <div>
                                  <Input
                                    type="number"
                                    value={conversionFactor}
                                    onChange={(e) => setConversionFactor(parseFloat(e.target.value) || 1)}
                                    placeholder="Fator conv."
                                    className="h-8 text-xs bg-card"
                                  />
                                </div>
                              </div>

                              {searchedProducts.length > 0 && (
                                <div className="bg-card border border-border rounded-lg max-h-24 overflow-y-auto p-1 divide-y divide-border/40">
                                  {searchedProducts.map(p => (
                                    <div 
                                      key={p.id} 
                                      onClick={() => {
                                        setSelectedProductForMap(p.id);
                                        setProductQuery(p.data.nome);
                                        setSearchedProducts([]);
                                      }}
                                      className={cn("p-1.5 hover:bg-muted/50 cursor-pointer text-[10px]", selectedProductForMap === p.id && "bg-primary/10")}
                                    >
                                      {p.data.nome}
                                    </div>
                                  ))}
                                </div>
                              )}

                              <div className="flex justify-end pt-1">
                                <Button size="xs" onClick={() => handleSaveItemMapping(item.id)} disabled={actionLoading} className="rounded-full bg-primary text-white font-bold h-7 px-3">
                                  Aprovar Mapeamento
                                </Button>
                              </div>
                            </div>
                          )}
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "divergences",
              label: "Divergências",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="rounded-xl border border-border bg-card p-4 space-y-4">
                    <span className="font-bold text-[10px] uppercase text-muted-foreground block tracking-wider">Comparação de Pedidos</span>
                    
                    <div className="flex gap-2">
                      <Select value={selectedPoId} onValueChange={setSelectedPoId}>
                        <SelectTrigger className="w-full h-8 text-xs bg-card">
                          <SelectValue placeholder="Selecione o Pedido de Compra Aprovado" />
                        </SelectTrigger>
                        <SelectContent>
                          {purchaseOrders.map(po => (
                            <SelectItem key={po.id} value={po.id}>
                              PO #{po.number} ({po.supplierName}) - {formatBRL(po.totalAmount * 100)}
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                      
                      <Button size="xs" onClick={handleRunDivergences} disabled={actionLoading || !selectedPoId} className="h-8 rounded-lg bg-primary font-bold">
                        Executar Validação
                      </Button>
                    </div>

                    <div className="divide-y divide-border/60 space-y-3 pt-2">
                      {selectedInvoice.divergences?.length > 0 ? (
                        selectedInvoice.divergences.map((div) => (
                          <div key={div.id} className="pt-3 first:pt-0 space-y-2">
                            <div className="flex items-start justify-between gap-4">
                              <div>
                                <Badge className={cn(
                                  "text-[8px] font-bold uppercase py-0.5",
                                  div.severity === "CRITICAL" ? "bg-rose-500/10 text-rose-500 border border-rose-500/20" : "bg-amber-500/10 text-amber-500 border border-amber-500/20"
                                )}>
                                  {div.severity}
                                </Badge>
                                <p className="font-bold text-foreground mt-1 leading-relaxed">{div.description}</p>
                              </div>
                              {div.status === "PENDING" && (
                                <div className="space-y-2">
                                  <Textarea
                                    value={overrideReason}
                                    onChange={(e) => setOverrideReason(e.target.value)}
                                    placeholder="Justificativa do override fiscal..."
                                    className="w-48 text-[9px] min-h-12 bg-card p-1"
                                  />
                                  <div className="flex gap-1.5 justify-end">
                                    <Button size="xs" variant="outline" onClick={() => handleResolveDivergence(div.id, false)} disabled={actionLoading} className="h-6 text-[9px] rounded-full">
                                      Corrigir
                                    </Button>
                                    <Button size="xs" onClick={() => handleResolveDivergence(div.id, true)} disabled={actionLoading} className="h-6 text-[9px] bg-rose-500 hover:bg-rose-600 text-white rounded-full">
                                      Autorizar Override
                                    </Button>
                                  </div>
                                </div>
                              )}
                            </div>
                          </div>
                        ))
                      ) : (
                        <div className="text-center py-6 text-muted-foreground text-[11px]">
                          Sem divergências ou inconsistências fiscais pendentes para esta nota fiscal.
                        </div>
                      )}
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "auditoria",
              label: "Histórico de Eventos",
              content: (
                <div className="space-y-4 text-xs leading-relaxed">
                  <div className="rounded-xl border border-border bg-card p-4 space-y-3">
                    <div className="divide-y divide-border/60">
                      {selectedInvoice.events?.length > 0 ? (
                        selectedInvoice.events.map((evt) => (
                          <div key={evt.id} className="py-2.5 first:pt-0 last:pb-0 flex items-start justify-between text-[11px]">
                            <div>
                              <strong className="text-foreground block">{evt.eventType}</strong>
                              <span className="text-muted-foreground mt-0.5 block">{evt.message}</span>
                            </div>
                            <span className="text-[10px] text-muted-foreground">{new Date(evt.timestamp).toLocaleString("pt-BR")}</span>
                          </div>
                        ))
                      ) : (
                        <div className="text-center py-6 text-muted-foreground">Nenhum evento registrado no log de auditoria.</div>
                      )}
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}
    </PurchasePageLayout>
  );
}
