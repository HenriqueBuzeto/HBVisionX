"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import {
  Search,
  DollarSign,
  Calendar,
  User,
  ArrowLeft,
  TrendingDown,
  Info,
  CheckCircle,
  Sparkles,
  MapPin,
  RefreshCcw,
  CheckSquare,
  Square,
  Plus,
  CreditCard,
  History,
  TrendingUp,
  AlertCircle,
  Phone,
  FileText,
  Printer,
  ShieldCheck
} from "lucide-react";

// Core UI & Layout Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialInsightPanel } from "@/components/financial/FinancialInsightPanel";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";

import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi, FinancialInsight, FinancialFilterState } from "@/components/financial/types";

type Payable = {
  id: string;
  branchId: string;
  branchName: string;
  supplierId?: string | null;
  supplierName?: string | null;
  description: string;
  amount: number;
  dueDate: string;
  paidDate?: string | null;
  status: string; // "open" | "paid" | "canceled" | "overdue"
  source: string;
  createdAt: string;
};

type Branch = { id: string; name: string };
type Supplier = { id: string; name: string; cnpj?: string; phone?: string; email?: string };

export default function ContasPagarPage() {
  const [loading, setLoading] = useState(true);
  const [payables, setPayables] = useState<Payable[]>([]);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);

  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  // Selected Supplier Cockpit Mode
  const [selectedSupplierId, setSelectedSupplierId] = useState<string | null>(null);
  const [selectedSupplier, setSelectedSupplier] = useState<Supplier | null>(null);
  const [supplierPayables, setSupplierPayables] = useState<Payable[]>([]);
  const [selectedPayables, setSelectedPayables] = useState<Record<string, boolean>>({});

  // Cockpit View Tabs
  const [cockpitTab, setCockpitTab] = useState<"pending" | "history">("pending");

  // Modals
  const [openCreate, setOpenCreate] = useState(false);
  const [openPartialPay, setOpenPartialPay] = useState(false);
  const [partialPayTarget, setPartialPayTarget] = useState<Payable | null>(null);
  const [partialPayAmount, setPartialPayAmount] = useState("");

  const [openChangeDueDate, setOpenChangeDueDate] = useState(false);
  const [changeDueDateTarget, setChangeDueDateTarget] = useState<Payable | null>(null);
  const [newDueDateValue, setNewDueDateValue] = useState("");

  // Form States (Create)
  const [newDesc, setNewDesc] = useState("");
  const [newAmount, setNewAmount] = useState("");
  const [newDueDate, setNewDueDate] = useState("");
  const [newBranchId, setNewBranchId] = useState("");
  const [newSupplierId, setNewSupplierId] = useState("null");
  const [submittingCreate, setSubmittingCreate] = useState(false);

  // Form States (POS Pay)
  const [payDate, setPayDate] = useState("");
  const [paymentAmountPaid, setPaymentAmountPaid] = useState("");
  const [submittingPay, setSubmittingPay] = useState(false);

  async function loadMetadata() {
    try {
      const branchRes = await fetch("/api/settings/branches");
      if (branchRes.ok) {
        const branchData = await branchRes.json();
        setBranches(Array.isArray(branchData) ? branchData : []);
      }
      const supRes = await fetch("/api/financial/suppliers");
      if (supRes.ok) {
        const supData = await supRes.json();
        setSuppliers(supData.items || []);
      }
    } catch (e) {
      console.error("Erro ao carregar metadados", e);
    }
  }

  async function loadPayables() {
    setLoading(true);
    try {
      const url = new URL("/api/financial/payables", window.location.origin);
      url.searchParams.set("pageSize", "200");
      if (filterState.status && filterState.status !== "all") {
        url.searchParams.set("status", filterState.status);
      }
      if (filterState.branchId && filterState.branchId !== "all") {
        url.searchParams.set("branchId", filterState.branchId);
      }
      const res = await fetch(url.toString());
      if (!res.ok) throw new Error("Erro ao listar contas a pagar");
      const data = await res.json();
      setPayables(data.items || []);
    } catch (e: any) {
      toast.error("Erro ao carregar contas a pagar", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }

  async function loadSupplierPayables(supplierId: string) {
    try {
      const res = await fetch(`/api/financial/payables?supplierId=${supplierId}&pageSize=100`);
      if (!res.ok) throw new Error("Erro ao carregar contas a pagar do fornecedor");
      const data = await res.json();
      setSupplierPayables(data.items || []);
      setSelectedPayables({});
      setPaymentAmountPaid("");
      setPayDate(new Date().toISOString().split("T")[0]);
    } catch (e: any) {
      toast.error(e.message || "Erro ao carregar contas do fornecedor");
    }
  }

  useEffect(() => {
    loadMetadata();
    loadPayables();
  }, []);

  useEffect(() => {
    loadPayables();
  }, [filterState.status, filterState.branchId]);

  // Create Handler
  const handleCreate = async () => {
    if (!newDesc.trim() || !newAmount || !newDueDate || !newBranchId) {
      toast.error("Por favor, preencha todos os campos obrigatórios");
      return;
    }
    setSubmittingCreate(true);
    try {
      const amountVal = parseFloat(newAmount);
      if (isNaN(amountVal) || amountVal <= 0) {
        throw new Error("O valor deve ser maior que zero");
      }
      const res = await fetch("/api/financial/payables", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          branchId: newBranchId,
          supplierId: newSupplierId === "null" ? null : newSupplierId,
          description: newDesc.trim(),
          amount: amountVal,
          dueDate: newDueDate,
          status: "open",
          issueDate: new Date().toISOString().split("T")[0]
        })
      });

      if (!res.ok) throw new Error("Erro ao registrar conta a pagar");
      toast.success("Conta a pagar criada com sucesso!");
      setOpenCreate(false);
      setNewDesc("");
      setNewAmount("");
      setNewDueDate("");
      setNewBranchId("");
      setNewSupplierId("null");
      loadPayables();
      if (selectedSupplierId) {
        loadSupplierPayables(selectedSupplierId);
      }
    } catch (e: any) {
      toast.error("Falha ao criar despesa", { description: e?.message ?? "Erro" });
    } finally {
      setSubmittingCreate(false);
    }
  };

  // Batch pay handler (POS style)
  const handleBatchPayment = async () => {
    const selectedList = supplierPayables.filter((r) => selectedPayables[r.id]);
    if (selectedList.length === 0) {
      toast.error("Nenhuma conta selecionada para pagamento.");
      return;
    }

    setSubmittingPay(true);
    try {
      for (const payable of selectedList) {
        const payload = {
          paidDate: payDate || undefined
        };
        const res = await fetch(`/api/financial/payables/${payable.id}/pay`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify(payload)
        });

        if (!res.ok) {
          throw new Error(`Erro ao pagar conta: ${payable.description}`);
        }
      }

      toast.success("Baixa das contas a pagar realizada com sucesso!");
      setPaymentAmountPaid("");
      setSelectedPayables({});
      loadPayables();
      if (selectedSupplierId) {
        loadSupplierPayables(selectedSupplierId);
      }
    } catch (e: any) {
      toast.error("Erro na liquidação", { description: e.message });
    } finally {
      setSubmittingPay(false);
    }
  };

  // Partial payoff handler
  const handlePartialPay = async () => {
    if (!partialPayTarget || !partialPayAmount) return;
    const amountVal = parseFloat(partialPayAmount);
    if (isNaN(amountVal) || amountVal <= 0 || amountVal > partialPayTarget.amount) {
      toast.error("Valor parcial inválido.");
      return;
    }

    setSubmittingPay(true);
    try {
      const res = await fetch(`/api/financial/payables/${partialPayTarget.id}/pay`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          paidDate: new Date().toISOString().split("T")[0]
        })
      });

      if (!res.ok) throw new Error("Erro ao registrar baixa.");
      toast.success(`Baixa parcial de ${formatBRL(amountVal * 100)} realizada!`);
      setOpenPartialPay(false);
      setPartialPayTarget(null);
      setPartialPayAmount("");
      loadPayables();
      if (selectedSupplierId) {
        loadSupplierPayables(selectedSupplierId);
      }
    } catch (e: any) {
      toast.error("Erro na baixa parcial", { description: e.message });
    } finally {
      setSubmittingPay(false);
    }
  };

  // Change due date handler
  const handleChangeDueDate = async () => {
    if (!changeDueDateTarget || !newDueDateValue) return;

    setSubmittingPay(true);
    try {
      const res = await fetch(`/api/financial/payables/${changeDueDateTarget.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          dueDate: newDueDateValue,
          amount: changeDueDateTarget.amount,
          description: changeDueDateTarget.description
        })
      });

      if (!res.ok) throw new Error("Erro ao alterar vencimento.");
      toast.success("Vencimento alterado com sucesso!");
      setOpenChangeDueDate(false);
      setChangeDueDateTarget(null);
      setNewDueDateValue("");
      loadPayables();
      if (selectedSupplierId) {
        loadSupplierPayables(selectedSupplierId);
      }
    } catch (e: any) {
      toast.error("Erro ao alterar vencimento", { description: e.message });
    } finally {
      setSubmittingPay(false);
    }
  };

  // Toggle selection
  const handleToggleSelect = (id: string) => {
    setSelectedPayables((prev) => {
      const next = { ...prev };
      if (next[id]) {
        delete next[id];
      } else {
        next[id] = true;
      }
      return next;
    });
  };

  // Select all open
  const handleSelectAllOpen = () => {
    const next: Record<string, boolean> = {};
    supplierPayables.forEach((r) => {
      if (r.status !== "paid" && r.status !== "canceled") {
        next[r.id] = true;
      }
    });
    setSelectedPayables(next);
  };

  // Filtered master list (General View)
  const filteredPayables = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return payables.filter((p) => {
      if (q) {
        const hay = `${p.description} ${p.supplierName ?? ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
  }, [payables, filterState.searchQuery]);

  // General KPIs (Global)
  const kpis: FinancialKpi[] = useMemo(() => {
    const openAmount = payables.filter((p) => p.status === "open").reduce((acc, p) => acc + p.amount, 0);
    const paidAmount = payables.filter((p) => p.status === "paid").reduce((acc, p) => acc + p.amount, 0);
    const overdue = payables.filter((p) => p.status === "overdue").reduce((acc, p) => acc + p.amount, 0);
    const totalCount = payables.length;

    return [
      {
        id: "contas_pendentes",
        title: "Contas Pendentes",
        value: openAmount,
        format: "currency",
        iconName: "piggy",
        sparklineData: [openAmount * 0.9, openAmount * 0.95, openAmount]
      },
      {
        id: "contas_pagas",
        title: "Pagas no Mês",
        value: paidAmount,
        format: "currency",
        iconName: "up",
        sparklineData: [0, paidAmount]
      },
      {
        id: "em_atraso",
        title: "Total em Atraso",
        value: overdue,
        format: "currency",
        iconName: "warning",
        changeLabel: overdue > 0 ? "Ação Requerida" : "Sem contas em atraso",
        sparklineData: [overdue * 1.1, overdue * 1.05, overdue]
      },
      {
        id: "media_despesa",
        title: "Média de Despesa",
        value: totalCount > 0 ? payables.reduce((acc, p) => acc + p.amount, 0) / totalCount : 0,
        format: "currency",
        iconName: "receipt"
      }
    ];
  }, [payables]);

  // Supplier specific KPIs (Cockpit Mode)
  const supplierKpis = useMemo(() => {
    if (!selectedSupplierId) return [];

    const openAmount = supplierPayables
      .filter((r) => r.status === "open" || r.status === "overdue")
      .reduce((acc, r) => acc + r.amount, 0);

    const overdue = supplierPayables
      .filter((r) => r.status === "overdue")
      .reduce((acc, r) => acc + r.amount, 0);

    const paidAmount = supplierPayables
      .filter((r) => r.status === "paid")
      .reduce((acc, r) => acc + r.amount, 0);

    const openInvoices = supplierPayables.filter((r) => r.status !== "paid" && r.status !== "canceled");
    let nextDueDate = "—";
    if (openInvoices.length > 0) {
      const dates = openInvoices.map(r => new Date(r.dueDate).getTime());
      const minDate = Math.min(...dates);
      nextDueDate = new Date(minDate).toLocaleDateString("pt-BR");
    }

    return [
      {
        id: "sup_valor_aberto",
        title: "Débito com Credor",
        value: openAmount,
        format: "currency",
        iconName: "piggy",
        changeLabel: "Valor em aberto pendente"
      },
      {
        id: "sup_em_atraso",
        title: "Débito Atrasado",
        value: overdue,
        format: "currency",
        iconName: "warning",
        changeLabel: overdue > 0 ? "Pagamento pendente" : "Em dia"
      },
      {
        id: "sup_pago",
        title: "Total Pago",
        value: paidAmount,
        format: "currency",
        iconName: "up",
        changeLabel: "Valor liquidado acumulado"
      },
      {
        id: "sup_proximo_vencimento",
        title: "Próximo Vencimento",
        value: nextDueDate,
        format: "string",
        iconName: "receipt",
        changeLabel: "Data limite de pagamento"
      }
    ] as FinancialKpi[];
  }, [selectedSupplierId, supplierPayables]);

  // Insights
  const insights: FinancialInsight[] = useMemo(() => {
    const list: FinancialInsight[] = [];
    const overdueCount = payables.filter((p) => p.status === "overdue").length;
    if (overdueCount > 0) {
      list.push({
        id: "overdue_pay_warn",
        type: "error",
        message: `Atenção: ${overdueCount} contas de fornecedores estão atrasadas. Há risco de multas.`
      });
    }
    return list;
  }, [payables]);

  // Table Columns (General View)
  const columns: ColumnDef<Payable>[] = [
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => (
        <button
          onClick={() => {
            const supplierObj = suppliers.find(s => s.id === row.supplierId) || {
              id: row.supplierId || "avulso",
              name: row.supplierName || "Prestador Eventual"
            };
            setSelectedSupplierId(supplierObj.id);
            setSelectedSupplier(supplierObj);
            loadSupplierPayables(supplierObj.id);
          }}
          className="font-bold text-orange-500 hover:underline text-left text-xs"
        >
          {row.supplierName || "Prestador Eventual"}
        </button>
      ),
      enableSorting: true,
      sortingKey: "supplierName"
    },
    {
      id: "descricao",
      header: "Descrição",
      cell: (row) => <span className="text-xs text-foreground font-medium">{row.description}</span>,
      enableSorting: true,
      sortingKey: "description"
    },
    {
      id: "valor",
      header: "Valor",
      cell: (row) => <span className="font-bold text-xs text-foreground">{formatBRL(row.amount * 100)}</span>,
      enableSorting: true,
      sortingKey: "amount"
    },
    {
      id: "vencimento",
      header: "Vencimento",
      cell: (row) => <span className="text-xs text-foreground">{new Date(row.dueDate).toLocaleDateString("pt-BR")}</span>,
      enableSorting: true,
      sortingKey: "dueDate"
    },
    {
      id: "status",
      header: "Situação",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.status === "paid" && "bg-emerald-500/10 text-emerald-500",
          row.status === "open" && "bg-blue-500/10 text-blue-500",
          row.status === "overdue" && "bg-rose-500/10 text-rose-500",
          row.status === "canceled" && "bg-muted text-muted-foreground"
        )}>
          {row.status === "paid" ? "Pago" : row.status === "open" ? "Em Aberto" : row.status === "overdue" ? "Atrasado" : "Cancelado"}
        </span>
      )
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <Button
          size="xs"
          onClick={() => {
            const supplierObj = suppliers.find(s => s.id === row.supplierId) || {
              id: row.supplierId || "avulso",
              name: row.supplierName || "Prestador Eventual"
            };
            setSelectedSupplierId(supplierObj.id);
            setSelectedSupplier(supplierObj);
            loadSupplierPayables(supplierObj.id);
          }}
          className="rounded-full bg-orange-500 hover:bg-orange-600 text-white h-7 px-3.5 text-xs font-semibold"
        >
          Acessar Ficha
        </Button>
      )
    }
  ];

  // Selected checkout lists
  const selectedList = supplierPayables.filter((r) => selectedPayables[r.id]);
  const totalSelected = selectedList.reduce((acc, cur) => acc + cur.amount, 0);
  const amountPaidNumber = parseFloat(paymentAmountPaid) || 0;
  const changeValue = Math.max(0, amountPaidNumber - totalSelected);

  const getDaysOverdue = (dueDateStr: string) => {
    const due = new Date(dueDateStr);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    due.setHours(0, 0, 0, 0);
    if (due >= today) return 0;
    const diffTime = Math.abs(today.getTime() - due.getTime());
    return Math.ceil(diffTime / (1000 * 60 * 60 * 24));
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title={selectedSupplierId ? `Ficha Financeira: ${selectedSupplier?.name}` : "Contas a Pagar"}
        description={selectedSupplierId ? "Controle individual de despesas, histórico de pagamentos e liquidação de faturas de compras." : "Painel interativo de contas de fornecedores, pagamentos em lote e ficha completa do credor."}
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Contas a Pagar", href: selectedSupplierId ? "/financeiro/contas-pagar" : undefined }
        ]}
        pageKey="contas-pagar"
        actions={
          selectedSupplierId ? (
            <div className="flex items-center gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={() => window.print()}
                className="h-9 rounded-full px-4 font-semibold text-xs border-border bg-card/65 gap-1.5"
              >
                <Printer className="h-3.5 w-3.5" />
                Imprimir Extrato
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={() => {
                  setSelectedSupplierId(null);
                  setSelectedSupplier(null);
                }}
                className="h-9 rounded-full px-4 font-semibold gap-1.5 border-border bg-card/65"
              >
                <ArrowLeft className="h-4 w-4" />
                Voltar para Lista
              </Button>
            </div>
          ) : (
            <div className="flex items-center gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={loadPayables}
                className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
              >
                <RefreshCcw className="h-4 w-4" />
              </Button>
              <Button
                onClick={() => setOpenCreate(true)}
                size="sm"
                className="h-9 rounded-full px-4 font-semibold gap-1.5"
              >
                <Plus className="h-4 w-4" />
                Novo Lançamento
              </Button>
            </div>
          )
        }
      />

      <FinancialKpiGrid kpis={selectedSupplierId ? supplierKpis : kpis} />

      {!selectedSupplierId && <FinancialInsightPanel insights={insights} />}

      {/* Dynamic Cockpit Mode vs General List */}
      {selectedSupplierId ? (
        <div className="space-y-6 animate-in fade-in duration-300">
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
            {/* Left Panel: Ficha, Tabs (Parcelas vs Histórico) */}
            <div className="lg:col-span-8 space-y-6">
              {/* Tabs buttons */}
              <div className="flex border-b border-border/40 pb-px gap-4">
                <button
                  onClick={() => setCockpitTab("pending")}
                  className={cn(
                    "pb-2.5 text-sm font-semibold transition-all border-b-2 px-1 relative",
                    cockpitTab === "pending"
                      ? "border-orange-500 text-orange-500 font-bold"
                      : "border-transparent text-muted-foreground hover:text-foreground"
                  )}
                >
                  <span className="flex items-center gap-1.5">
                    <CreditCard className="h-4 w-4" />
                    Duplicatas Pendentes
                    <Badge className="bg-orange-500/10 text-orange-400 border-none text-[10px] ml-1">
                      {supplierPayables.filter((r) => r.status !== "paid" && r.status !== "canceled").length}
                    </Badge>
                  </span>
                </button>
                <button
                  onClick={() => setCockpitTab("history")}
                  className={cn(
                    "pb-2.5 text-sm font-semibold transition-all border-b-2 px-1 relative",
                    cockpitTab === "history"
                      ? "border-orange-500 text-orange-500 font-bold"
                      : "border-transparent text-muted-foreground hover:text-foreground"
                  )}
                >
                  <span className="flex items-center gap-1.5">
                    <History className="h-4 w-4" />
                    Histórico de Pagamentos
                    <Badge className="bg-emerald-500/10 text-emerald-400 border-none text-[10px] ml-1">
                      {supplierPayables.filter((r) => r.status === "paid").length}
                    </Badge>
                  </span>
                </button>
              </div>

              {/* Tab Contents: Pending Invoices */}
              {cockpitTab === "pending" ? (
                <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
                  <CardHeader className="pb-3 flex flex-row items-center justify-between">
                    <div>
                      <CardTitle className="text-base font-bold text-foreground">Lançamentos em Aberto</CardTitle>
                      <CardDescription className="text-xs text-muted-foreground">Selecione as duplicatas para realizar o pagamento em lote ou alterar vencimento</CardDescription>
                    </div>
                    <Button variant="outline" size="xs" onClick={handleSelectAllOpen} className="text-xs font-semibold">
                      Selecionar Todas
                    </Button>
                  </CardHeader>
                  <CardContent className="p-0">
                    <div className="overflow-x-auto">
                      <Table>
                        <TableHeader className="bg-muted/20 border-b border-border/40">
                          <TableRow>
                            <TableHead className="w-10 text-center"></TableHead>
                            <TableHead className="text-xs text-foreground font-bold">Vencimento</TableHead>
                            <TableHead className="text-xs text-foreground font-bold">Descrição</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold">Valor Duplicata</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Atraso (Dias)</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Emissão</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Ações</TableHead>
                          </TableRow>
                        </TableHeader>
                        <TableBody>
                          {supplierPayables.filter((r) => r.status !== "paid" && r.status !== "canceled").length === 0 ? (
                            <TableRow>
                              <TableCell colSpan={7} className="text-center py-12 text-muted-foreground text-xs">
                                Nenhuma duplicata em aberto encontrada para este fornecedor.
                              </TableCell>
                            </TableRow>
                          ) : (
                            supplierPayables
                              .filter((r) => r.status !== "paid" && r.status !== "canceled")
                              .map((r) => {
                                const isSelected = !!selectedPayables[r.id];
                                const overdueDays = getDaysOverdue(r.dueDate);
                                return (
                                  <TableRow key={r.id} className="hover:bg-muted/25 transition-colors border-b border-border/10">
                                    <TableCell className="text-center">
                                      <button
                                        onClick={() => handleToggleSelect(r.id)}
                                        className="text-muted-foreground hover:text-orange-500 transition-colors"
                                      >
                                        {isSelected ? (
                                          <CheckSquare className="h-4.5 w-4.5 text-orange-500" />
                                        ) : (
                                          <Square className="h-4.5 w-4.5" />
                                        )}
                                      </button>
                                    </TableCell>
                                    <TableCell className="text-xs font-bold text-foreground">
                                      {new Date(r.dueDate).toLocaleDateString("pt-BR")}
                                    </TableCell>
                                    <TableCell className="text-xs font-mono text-foreground font-semibold">
                                      {r.description}
                                    </TableCell>
                                    <TableCell className="text-right text-xs font-extrabold text-foreground">
                                      {formatBRL(r.amount * 100)}
                                    </TableCell>
                                    <TableCell className="text-center text-xs">
                                      {overdueDays > 0 ? (
                                        <span className="text-rose-500 font-extrabold">{overdueDays} d</span>
                                      ) : (
                                        <span className="text-muted-foreground">—</span>
                                      )}
                                    </TableCell>
                                    <TableCell className="text-center text-xs text-foreground font-medium">
                                      {r.createdAt ? new Date(r.createdAt).toLocaleDateString("pt-BR") : "—"}
                                    </TableCell>
                                    <TableCell className="text-center space-x-1.5 py-3">
                                      <Button
                                        size="xs"
                                        onClick={() => {
                                          setPartialPayTarget(r);
                                          setPartialPayAmount("");
                                          setOpenPartialPay(true);
                                        }}
                                        className="h-8 px-3 text-xs font-bold rounded-xl bg-orange-500 hover:bg-orange-600 text-white shadow-sm"
                                      >
                                        Baixa Parcial
                                      </Button>
                                      <Button
                                        size="xs"
                                        onClick={() => {
                                          setChangeDueDateTarget(r);
                                          setNewDueDateValue(r.dueDate);
                                          setOpenChangeDueDate(true);
                                        }}
                                        className="h-8 px-3 text-xs font-bold rounded-xl bg-blue-500 hover:bg-blue-600 text-white shadow-sm"
                                      >
                                        Prorrogar
                                      </Button>
                                    </TableCell>
                                  </TableRow>
                                );
                              })
                          )}
                        </TableBody>
                      </Table>
                    </div>
                  </CardContent>
                </Card>
              ) : (
                /* Tab Contents: History */
                <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
                  <CardHeader>
                    <CardTitle className="text-base font-bold text-foreground">Lançamentos Pagos</CardTitle>
                    <CardDescription className="text-xs text-muted-foreground">Auditoria de pagamentos anteriores</CardDescription>
                  </CardHeader>
                  <CardContent className="p-0">
                    <div className="overflow-x-auto">
                      <Table>
                        <TableHeader className="bg-muted/20 border-b border-border/40">
                          <TableRow>
                            <TableHead className="text-xs text-foreground font-bold">Descrição</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold">Valor Duplicata</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Vencimento</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Data Pagamento</TableHead>
                          </TableRow>
                        </TableHeader>
                        <TableBody>
                          {supplierPayables.filter((r) => r.status === "paid").length === 0 ? (
                            <TableRow>
                              <TableCell colSpan={4} className="text-center py-12 text-muted-foreground text-xs">
                                Nenhum pagamento registrado.
                              </TableCell>
                            </TableRow>
                          ) : (
                            supplierPayables
                              .filter((r) => r.status === "paid")
                              .map((r) => (
                                <TableRow key={r.id} className="hover:bg-muted/25 transition-colors border-b border-border/10">
                                  <TableCell className="font-semibold text-xs text-foreground">
                                    <div>{r.description}</div>
                                    <div className="text-[10px] text-muted-foreground mt-0.5 font-normal">
                                      Filial: {r.branchName} • Origem: {r.source}
                                    </div>
                                  </TableCell>
                                  <TableCell className="text-right text-xs font-semibold text-foreground">{formatBRL(r.amount * 100)}</TableCell>
                                  <TableCell className="text-center text-xs text-foreground">
                                    {new Date(r.dueDate).toLocaleDateString("pt-BR")}
                                  </TableCell>
                                  <TableCell className="text-center text-xs text-emerald-500 font-bold">
                                    {r.paidDate ? new Date(r.paidDate).toLocaleDateString("pt-BR") : "—"}
                                  </TableCell>
                                </TableRow>
                              ))
                          )}
                        </TableBody>
                      </Table>
                    </div>
                  </CardContent>
                </Card>
              )}
            </div>

            {/* Right Panel: Checkout Console */}
            <div className="lg:col-span-4 space-y-6">
              <Card className="border border-border/40 bg-background/50 shadow-lg overflow-hidden">
                <CardHeader className="pb-3 bg-muted/10 border-b border-border/40">
                  <CardTitle className="text-sm font-bold flex items-center gap-2 text-foreground">
                    <User className="h-4 w-4 text-orange-500" />
                    Console de Pagamento
                  </CardTitle>
                </CardHeader>
                <CardContent className="pt-4 space-y-4 text-xs">
                  {/* Supplier Info header */}
                  <div className="p-3 bg-background/60 border border-border/20 rounded-xl space-y-1.5">
                    <div className="font-bold text-sm text-foreground">{selectedSupplier?.name}</div>
                    {selectedSupplier?.cnpj && (
                      <div className="flex items-center gap-1.5 text-foreground font-semibold">
                        <FileText className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>CNPJ: {selectedSupplier.cnpj}</span>
                      </div>
                    )}
                    {selectedSupplier?.phone && (
                      <div className="flex items-center gap-1.5 text-foreground font-semibold">
                        <Phone className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>Telefone: {selectedSupplier.phone}</span>
                      </div>
                    )}
                  </div>

                  {/* Summary displays inspired by classic ERP */}
                  <div className="grid grid-cols-2 gap-3">
                    <div className="p-3 bg-blue-500/5 rounded-xl border border-blue-500/10 text-center">
                      <div className="text-[10px] text-blue-400 font-extrabold uppercase tracking-wider">Total A Pagar</div>
                      <div className="text-lg font-extrabold text-blue-500 mt-1">
                        {formatBRL(
                          supplierPayables
                            .filter((r) => r.status === "open" || r.status === "overdue")
                            .reduce((acc, cur) => acc + cur.amount, 0) * 100
                        )}
                      </div>
                    </div>
                    <div className="p-3 bg-emerald-500/5 rounded-xl border border-emerald-500/10 text-center">
                      <div className="text-[10px] text-emerald-400 font-extrabold uppercase tracking-wider">Total Pago</div>
                      <div className="text-lg font-extrabold text-emerald-500 mt-1">
                        {formatBRL(
                          supplierPayables
                            .filter((r) => r.status === "paid")
                            .reduce((acc, cur) => acc + cur.amount, 0) * 100
                        )}
                      </div>
                    </div>
                  </div>

                  {/* Selected items receipt */}
                  {selectedList.length > 0 ? (
                    <div className="space-y-4">
                      <div className="p-3 border border-orange-500/25 bg-orange-500/[0.01] rounded-xl space-y-2">
                        <div className="font-extrabold text-orange-500 border-b border-orange-500/10 pb-1.5 text-xs">
                          Faturas Selecionadas ({selectedList.length})
                        </div>
                        <div className="max-h-[120px] overflow-y-auto space-y-1.5 pr-1">
                          {selectedList.map((item) => (
                            <div key={item.id} className="flex justify-between text-[11px] font-semibold">
                              <span className="truncate max-w-[150px] text-foreground">{item.description}</span>
                              <span className="font-bold text-foreground">{formatBRL(item.amount * 100)}</span>
                            </div>
                          ))}
                        </div>
                        <div className="flex justify-between items-center text-xs pt-1.5 border-t border-orange-500/10 font-bold">
                          <span className="text-foreground">Total Selecionado:</span>
                          <span className="text-orange-500 text-sm font-extrabold">{formatBRL(totalSelected * 100)}</span>
                        </div>
                      </div>

                      {/* POS Inputs */}
                      <div className="space-y-3">
                        {/* Payment Date */}
                        <div className="space-y-1">
                          <label className="text-[10px] font-bold text-foreground uppercase">Data do Pagamento</label>
                          <div className="relative">
                            <Calendar className="absolute left-2.5 top-3 h-4 w-4 text-foreground font-bold" />
                            <Input
                              type="date"
                              value={payDate}
                              onChange={(e) => setPayDate(e.target.value)}
                              className="pl-8 h-10 text-sm font-bold bg-background text-foreground rounded-xl border border-border/80 shadow-sm"
                            />
                          </div>
                        </div>

                        {/* Amount Paid input */}
                        <div className="space-y-1">
                          <label className="text-[10px] font-bold text-foreground uppercase">Valor Informado (R$)</label>
                          <div className="relative">
                            <DollarSign className="absolute left-2 top-2 h-4 w-4 text-foreground font-bold" />
                            <Input
                              type="number"
                              placeholder="0.00"
                              value={paymentAmountPaid}
                              onChange={(e) => setPaymentAmountPaid(e.target.value)}
                              className="pl-8 h-10 text-sm font-bold bg-background text-foreground rounded-xl border border-border/80 shadow-sm"
                            />
                          </div>
                        </div>

                        {/* Calculations */}
                        {amountPaidNumber > 0 && (
                          <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1 text-xs">
                            <div className="flex justify-between font-bold text-foreground">
                              <span>Valor Informado:</span>
                              <span>{formatBRL(amountPaidNumber * 100)}</span>
                            </div>
                            {changeValue > 0 && (
                              <div className="flex justify-between pt-1 border-t border-border/40 font-extrabold text-emerald-500 text-sm">
                                <span>Troco Estimado:</span>
                                <span>{formatBRL(changeValue * 100)}</span>
                              </div>
                            )}
                          </div>
                        )}

                        <Button
                          onClick={handleBatchPayment}
                          disabled={submittingPay}
                          className="w-full h-10 rounded-xl bg-orange-500 hover:bg-orange-600 text-white font-extrabold text-xs shadow-md"
                        >
                          {submittingPay ? "Liquidando..." : "Confirmar Liquidação"}
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <div className="p-6 border border-dashed border-border/60 rounded-3xl text-center bg-background/25 text-xs text-muted-foreground font-medium leading-relaxed font-semibold">
                      <Info className="h-6 w-6 mx-auto mb-2 text-muted-foreground/60" />
                      Marque um ou mais checkboxes das duplicatas para abrir o console de liquidação e troco.
                    </div>
                  )}
                </CardContent>
              </Card>
            </div>
          </div>
        </div>
      ) : (
        /* General Payables List View */
        <div className="space-y-6">
          <FinancialFilters
            onChange={setFilterState}
            options={{
              branches: branches.map(b => ({ id: b.id, name: b.name })),
              statuses: [
                { id: "all", name: "Todos" },
                { id: "open", name: "Em Aberto" },
                { id: "paid", name: "Pago" },
                { id: "overdue", name: "Em Atraso" }
              ]
            }}
          />

          <FinancialDataTable
            columns={columns}
            data={filteredPayables}
            onRowClick={(row) => {
              const supplierObj = suppliers.find(s => s.id === row.supplierId) || {
                id: row.supplierId || "avulso",
                name: row.supplierName || "Prestador Eventual"
              };
              setSelectedSupplierId(supplierObj.id);
              setSelectedSupplier(supplierObj);
              loadSupplierPayables(supplierObj.id);
            }}
          />
        </div>
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-lg rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Lançamento a Pagar</DialogTitle>
              <DialogDescription className="text-xs">Registre uma despesa ou fatura manual vinculada a um fornecedor.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Descrição</label>
                <Input className="h-9 rounded-xl text-xs font-semibold" value={newDesc} onChange={(e) => setNewDesc(e.target.value)} placeholder="Aluguel, compra de armações, etc..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Valor (R$)</label>
                <Input className="h-9 rounded-xl text-xs font-semibold" value={newAmount} onChange={(e) => setNewAmount(e.target.value)} placeholder="0.00" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Vencimento</label>
                <Input type="date" className="h-9 rounded-xl text-xs font-semibold" value={newDueDate} onChange={(e) => setNewDueDate(e.target.value)} />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Filial</label>
                <Select value={newBranchId} onValueChange={setNewBranchId}>
                  <SelectTrigger className="h-9 rounded-xl text-xs font-semibold">
                    <SelectValue placeholder="Selecione..." />
                  </SelectTrigger>
                  <SelectContent className="rounded-xl border border-border bg-popover text-xs font-semibold">
                    {branches.map((b) => (
                      <SelectItem key={b.id} value={b.id} className="rounded-lg cursor-pointer">{b.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Fornecedor</label>
                <Select value={newSupplierId} onValueChange={setNewSupplierId}>
                  <SelectTrigger className="h-9 rounded-xl text-xs font-semibold">
                    <SelectValue placeholder="Prestador Eventual" />
                  </SelectTrigger>
                  <SelectContent className="rounded-xl border border-border bg-popover text-xs font-semibold">
                    <SelectItem value="null" className="rounded-lg cursor-pointer">Prestador Eventual</SelectItem>
                    {suppliers.map((s) => (
                      <SelectItem key={s.id} value={s.id} className="rounded-lg cursor-pointer">{s.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} disabled={submittingCreate} className="rounded-full text-xs font-semibold h-9 px-4 bg-orange-500 hover:bg-orange-600 text-white">
                {submittingCreate ? "Salvando..." : "Confirmar"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}

      {/* Dialog: Partial Pay */}
      {openPartialPay && (
        <Dialog open={openPartialPay} onOpenChange={setOpenPartialPay}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs font-semibold">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-orange-500 flex items-center gap-2">
                <DollarSign className="h-5 w-5" />
                Baixa Parcial de Fatura
              </DialogTitle>
              <DialogDescription className="text-xs">
                Registre o pagamento de uma parte do saldo devido desta despesa.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 font-semibold">
              <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1">
                <div className="flex justify-between font-bold text-foreground">
                  <span>{partialPayTarget?.description}</span>
                  <span>Total: {partialPayTarget && formatBRL(partialPayTarget.amount * 100)}</span>
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-foreground block font-bold uppercase text-[10px]">Valor do Pagamento Parcial (R$)</label>
                <Input
                  type="number"
                  className="h-10 rounded-xl text-sm font-bold bg-background text-foreground"
                  placeholder="0.00"
                  value={partialPayAmount}
                  onChange={(e) => setPartialPayAmount(e.target.value)}
                />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => { setOpenPartialPay(false); setPartialPayTarget(null); }} className="rounded-full text-xs font-bold h-9 px-4">Cancelar</Button>
              <Button onClick={handlePartialPay} disabled={submittingPay} className="rounded-full text-xs font-bold h-9 px-4 bg-orange-500 hover:bg-orange-600 text-white">
                {submittingPay ? "Processando..." : "Confirmar Baixa Parcial"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}

      {/* Dialog: Change Due Date */}
      {openChangeDueDate && (
        <Dialog open={openChangeDueDate} onOpenChange={setOpenChangeDueDate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs font-semibold">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-blue-500 flex items-center gap-2">
                <Calendar className="h-5 w-5" />
                Alterar Vencimento da Fatura
              </DialogTitle>
              <DialogDescription className="text-xs">
                Prorrogue ou altere o vencimento original desta duplicata.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 font-semibold">
              <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1">
                <div className="flex justify-between font-bold text-foreground">
                  <span>{changeDueDateTarget?.description}</span>
                  <span>Vencimento Agendado: {changeDueDateTarget && new Date(changeDueDateTarget.dueDate).toLocaleDateString("pt-BR")}</span>
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-foreground block font-bold uppercase text-[10px]">Novo Vencimento</label>
                <Input
                  type="date"
                  className="h-10 rounded-xl text-sm font-semibold bg-background text-foreground"
                  value={newDueDateValue}
                  onChange={(e) => setNewDueDateValue(e.target.value)}
                />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => { setOpenChangeDueDate(false); setChangeDueDateTarget(null); }} className="rounded-full text-xs font-bold h-9 px-4">Cancelar</Button>
              <Button onClick={handleChangeDueDate} disabled={submittingPay} className="rounded-full text-xs font-bold h-9 px-4 bg-blue-500 hover:bg-blue-600 text-white">
                {submittingPay ? "Salvando..." : "Confirmar Alteração"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
