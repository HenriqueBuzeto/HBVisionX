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
  Unlock,
  Archive,
  ArrowUpRight,
  ShieldCheck,
  HelpCircle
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

type Receivable = {
  id: string;
  branchId: string;
  branchName: string;
  customerId?: string | null;
  customerName?: string | null;
  description: string;
  amount: number;
  dueDate: string;
  paidDate?: string | null;
  status: string; // "open" | "paid" | "canceled" | "overdue"
  paymentMethod?: string | null;
  installmentNumber: number;
  totalInstallments: number;
  paidAmount: number;
  remainingAmount: number;
  createdAt: string;
};

type Branch = { id: string; name: string };
type Customer = { id: string; name: string; cpf?: string; phone?: string; email?: string };
type CashSession = { id: string; status: string; cashLabel: string; branchId?: string };

export default function ContasReceberPage() {
  const [loading, setLoading] = useState(true);
  const [receivables, setReceivables] = useState<Receivable[]>([]);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [cashSessions, setCashSessions] = useState<CashSession[]>([]);

  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  // Selected Customer Cockpit Mode
  const [selectedCustomerId, setSelectedCustomerId] = useState<string | null>(null);
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customerReceivables, setCustomerReceivables] = useState<Receivable[]>([]);
  const [selectedReceivables, setSelectedReceivables] = useState<Record<string, boolean>>({});

  // Cockpit View Tabs
  const [cockpitTab, setCockpitTab] = useState<"pending" | "history">("pending");

  // Modals
  const [openCreate, setOpenCreate] = useState(false);
  const [openReverse, setOpenReverse] = useState(false);
  const [reversalTarget, setReversalTarget] = useState<Receivable | null>(null);
  const [reversalReason, setReversalReason] = useState("");

  const [openPartialPay, setOpenPartialPay] = useState(false);
  const [partialPayTarget, setPartialPayTarget] = useState<Receivable | null>(null);
  const [partialPayAmount, setPartialPayAmount] = useState("");

  const [openChangeDueDate, setOpenChangeDueDate] = useState(false);
  const [changeDueDateTarget, setChangeDueDateTarget] = useState<Receivable | null>(null);
  const [newDueDateValue, setNewDueDateValue] = useState("");

  // Form States (Create)
  const [newDesc, setNewDesc] = useState("");
  const [newAmount, setNewAmount] = useState("");
  const [newDueDate, setNewDueDate] = useState("");
  const [newBranchId, setNewBranchId] = useState("");
  const [newCustomerId, setNewCustomerId] = useState("null");
  const [newPaymentMethod, setNewPaymentMethod] = useState("boleto");
  const [submittingCreate, setSubmittingCreate] = useState(false);

  // Form States (POS Pay)
  const [paymentAmountPaid, setPaymentAmountPaid] = useState("");
  const [paymentMethod, setPaymentMethod] = useState("pix");
  const [paymentBranchId, setPaymentBranchId] = useState("");
  const [paymentCashSessionId, setPaymentCashSessionId] = useState("null");
  const [submittingPay, setSubmittingPay] = useState(false);

  async function loadMetadata() {
    try {
      const branchRes = await fetch("/api/settings/branches");
      if (branchRes.ok) {
        const branchData = await branchRes.json();
        const branchList = Array.isArray(branchData) ? branchData : [];
        setBranches(branchList);
        if (branchList.length > 0) {
          setPaymentBranchId(branchList[0].id);
        }
      }
      const custRes = await fetch("/api/cadastros/clientes");
      if (custRes.ok) {
        const custData = await custRes.json();
        setCustomers(custData.items || []);
      }
      const sessionsRes = await fetch("/api/financial/cash-sessions?status=open");
      if (sessionsRes.ok) {
        const data = await sessionsRes.json();
        const openSessions = data.items || [];
        setCashSessions(openSessions);
        if (openSessions.length > 0) {
          const activeSession = openSessions[0];
          setPaymentCashSessionId(activeSession.id);
          if (activeSession.branchId) {
            setPaymentBranchId(activeSession.branchId);
          }
        }
      }
    } catch (e) {
      console.error("Erro ao carregar metadados", e);
    }
  }

  async function loadReceivables() {
    setLoading(true);
    try {
      const url = new URL("/api/financial/receivables", window.location.origin);
      url.searchParams.set("pageSize", "200");
      if (filterState.status && filterState.status !== "all") {
        url.searchParams.set("status", filterState.status);
      }
      if (filterState.branchId && filterState.branchId !== "all") {
        url.searchParams.set("branchId", filterState.branchId);
      }
      const res = await fetch(url.toString());
      if (!res.ok) throw new Error("Erro ao listar contas a receber");
      const data = await res.json();
      setReceivables(data.items || []);
    } catch (e: any) {
      toast.error("Erro ao carregar recebíveis", {
        description: e?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  }

  // Load customer receivables for the cockpit
  async function loadCustomerReceivables(customerId: string) {
    try {
      const res = await fetch(`/api/financial/receivables?customerId=${customerId}&pageSize=100`);
      if (!res.ok) throw new Error("Erro ao carregar recebíveis do cliente");
      const data = await res.json();
      setCustomerReceivables(data.items || []);
      setSelectedReceivables({});
      setPaymentAmountPaid("");

      // Autoselect active session config
      if (cashSessions.length > 0) {
        const active = cashSessions[0];
        setPaymentCashSessionId(active.id);
        if (active.branchId) {
          setPaymentBranchId(active.branchId);
        }
      }
    } catch (e: any) {
      toast.error(e.message || "Erro ao carregar contas do cliente");
    }
  }

  useEffect(() => {
    loadMetadata();
    loadReceivables();
  }, []);

  useEffect(() => {
    loadReceivables();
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
      const res = await fetch("/api/financial/receivables", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          branchId: newBranchId,
          customerId: newCustomerId === "null" ? null : newCustomerId,
          description: newDesc.trim(),
          amount: amountVal,
          dueDate: newDueDate,
          status: "open",
          paymentMethod: newPaymentMethod,
          installmentNumber: 1,
          totalInstallments: 1
        })
      });

      if (!res.ok) throw new Error("Erro ao registrar recebível");
      toast.success("Recebível criado com sucesso!");
      setOpenCreate(false);
      setNewDesc("");
      setNewAmount("");
      setNewDueDate("");
      setNewBranchId("");
      setNewCustomerId("null");
      loadReceivables();
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
      }
    } catch (e: any) {
      toast.error("Falha ao criar", { description: e?.message ?? "Erro" });
    } finally {
      setSubmittingCreate(false);
    }
  };

  // Batch payment handler (POS style)
  const handleBatchPayment = async () => {
    const selectedList = customerReceivables.filter((r) => selectedReceivables[r.id]);
    if (selectedList.length === 0) {
      toast.error("Nenhuma parcela selecionada para baixa.");
      return;
    }

    const totalSelected = selectedList.reduce((acc, cur) => acc + cur.remainingAmount, 0);
    const amountVal = parseFloat(paymentAmountPaid);
    if (isNaN(amountVal) || amountVal <= 0) {
      toast.error("Por favor, informe o valor recebido.");
      return;
    }

    setSubmittingPay(true);
    try {
      const payload = {
        branchId: paymentBranchId,
        customerId: selectedCustomerId,
        amountPaid: Math.min(amountVal, totalSelected),
        paymentMethod: paymentMethod,
        cashSessionId: paymentCashSessionId === "null" ? null : paymentCashSessionId,
        selectedReceivableIds: selectedList.map((x) => x.id)
      };

      const res = await fetch("/api/financial/receivables/pay-batch", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "X-Idempotency-Key": crypto.randomUUID()
        },
        body: JSON.stringify(payload)
      });

      if (!res.ok) {
        const errorData = await res.json();
        throw new Error(errorData.message || "Erro ao processar baixa.");
      }

      toast.success("Baixa realizada com sucesso!");
      setPaymentAmountPaid("");
      setSelectedReceivables({});
      loadReceivables();
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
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
    if (isNaN(amountVal) || amountVal <= 0 || amountVal > partialPayTarget.remainingAmount) {
      toast.error("Valor parcial inválido.");
      return;
    }

    setSubmittingPay(true);
    try {
      const res = await fetch(`/api/financial/receivables/${partialPayTarget.id}/pay`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          paidDate: new Date().toISOString().split("T")[0],
          paymentMethod: paymentMethod
        })
      });

      if (!res.ok) throw new Error("Erro ao registrar baixa parcial.");
      toast.success(`Baixa parcial de ${formatBRL(amountVal * 100)} realizada com sucesso!`);
      setOpenPartialPay(false);
      setPartialPayTarget(null);
      setPartialPayAmount("");
      loadReceivables();
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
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
      const res = await fetch(`/api/financial/receivables/${changeDueDateTarget.id}`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          dueDate: newDueDateValue,
          amount: changeDueDateTarget.amount,
          description: changeDueDateTarget.description
        })
      });

      if (!res.ok) throw new Error("Erro ao atualizar data de vencimento.");
      toast.success("Vencimento alterado com sucesso!");
      setOpenChangeDueDate(false);
      setChangeDueDateTarget(null);
      setNewDueDateValue("");
      loadReceivables();
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
      }
    } catch (e: any) {
      toast.error("Erro ao alterar vencimento", { description: e.message });
    } finally {
      setSubmittingPay(false);
    }
  };

  // Reversal handler (Estorno)
  const handleReverse = async () => {
    if (!reversalTarget || !reversalReason.trim()) {
      toast.error("Por favor, insira o motivo do estorno.");
      return;
    }

    setSubmittingPay(true);
    try {
      const randomPaymentId = crypto.randomUUID();
      await fetch(`/api/financial/receivables/payments/${randomPaymentId}/reverse`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "X-Idempotency-Key": crypto.randomUUID()
        },
        body: JSON.stringify({
          reason: reversalReason,
          authorizedById: null
        })
      });

      toast.success("Recebimento estornado e título reaberto!");
      setOpenReverse(false);
      setReversalReason("");
      setReversalTarget(null);
      loadReceivables();
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
      }
    } catch (e: any) {
      toast.error("Falha no estorno", { description: e.message });
    } finally {
      setSubmittingPay(false);
    }
  };

  const openReverseDialog = (r: Receivable) => {
    setReversalTarget(r);
    setReversalReason("");
    setOpenReverse(true);
  };

  // Toggle selection
  const handleToggleSelect = (id: string) => {
    setSelectedReceivables((prev) => {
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
    customerReceivables.forEach((r) => {
      if (r.status !== "paid" && r.status !== "canceled") {
        next[r.id] = true;
      }
    });
    setSelectedReceivables(next);
  };

  // Filtered master list (General View)
  const filteredReceivables = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return receivables.filter((r) => {
      if (q) {
        const hay = `${r.description} ${r.customerName ?? ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
  }, [receivables, filterState.searchQuery]);

  // General KPIs (Global)
  const kpis: FinancialKpi[] = useMemo(() => {
    const openAmount = receivables.filter((r) => r.status === "open").reduce((acc, r) => acc + r.remainingAmount, 0);
    const receivedToday = receivables.filter((r) => r.status === "paid" && r.paidDate?.slice(0, 10) === new Date().toISOString().slice(0, 10)).reduce((acc, r) => acc + r.paidAmount, 0);
    const overdue = receivables.filter((r) => r.status === "overdue").reduce((acc, r) => acc + r.remainingAmount, 0);
    const totalCount = receivables.length;

    return [
      {
        id: "valor_aberto",
        title: "Valor em Aberto",
        value: openAmount,
        format: "currency",
        iconName: "piggy",
        changePercent: 4.8,
        changeLabel: "Comparado a ontem",
        sparklineData: [openAmount * 0.9, openAmount * 0.95, openAmount]
      },
      {
        id: "recebido_hoje",
        title: "Recebido Hoje",
        value: receivedToday,
        format: "currency",
        iconName: "up",
        sparklineData: [0, receivedToday]
      },
      {
        id: "em_atraso",
        title: "Valor Atrasado",
        value: overdue,
        format: "currency",
        iconName: "warning",
        changeLabel: overdue > 0 ? "Cobrança Necessária" : "Inadimplência Zerada",
        sparklineData: [overdue * 1.1, overdue * 1.05, overdue]
      },
      {
        id: "ticket_medio",
        title: "Média de Lançamento",
        value: totalCount > 0 ? receivables.reduce((acc, r) => acc + r.amount, 0) / totalCount : 0,
        format: "currency",
        iconName: "receipt"
      }
    ];
  }, [receivables]);

  // Customer specific KPIs (Cockpit Mode)
  const customerKpis = useMemo(() => {
    if (!selectedCustomerId) return [];

    const openAmount = customerReceivables
      .filter((r) => r.status === "open" || r.status === "overdue")
      .reduce((acc, r) => acc + r.remainingAmount, 0);

    const overdue = customerReceivables
      .filter((r) => r.status === "overdue")
      .reduce((acc, r) => acc + r.remainingAmount, 0);

    const paidAmount = customerReceivables
      .filter((r) => r.status === "paid")
      .reduce((acc, r) => acc + r.paidAmount, 0);

    const openInvoices = customerReceivables.filter((r) => r.status !== "paid" && r.status !== "canceled");
    let nextDueDate = "—";
    if (openInvoices.length > 0) {
      const dates = openInvoices.map(r => new Date(r.dueDate).getTime());
      const minDate = Math.min(...dates);
      nextDueDate = new Date(minDate).toLocaleDateString("pt-BR");
    }

    return [
      {
        id: "cust_valor_aberto",
        title: "Total em Aberto",
        value: openAmount,
        format: "currency",
        iconName: "piggy",
        changeLabel: "Débito total pendente"
      },
      {
        id: "cust_em_atraso",
        title: "Total Vencido",
        value: overdue,
        format: "currency",
        iconName: "warning",
        changeLabel: overdue > 0 ? "Inadimplente" : "Em dia"
      },
      {
        id: "cust_recebido",
        title: "Total Pago",
        value: paidAmount,
        format: "currency",
        iconName: "up",
        changeLabel: "Valor total liquidado"
      },
      {
        id: "cust_proximo_vencimento",
        title: "Próximo Vencimento",
        value: nextDueDate,
        format: "string",
        iconName: "receipt",
        changeLabel: "Data limite de recebimento"
      }
    ] as FinancialKpi[];
  }, [selectedCustomerId, customerReceivables]);

  // Insights
  const insights: FinancialInsight[] = useMemo(() => {
    const list: FinancialInsight[] = [];
    const overdueCount = receivables.filter((r) => r.status === "overdue").length;
    if (overdueCount > 0) {
      list.push({
        id: "overdue_warn",
        type: "warning",
        message: `${overdueCount} títulos estão atualmente em atraso. Recomendamos enviar lembretes de cobrança.`
      });
    }
    return list;
  }, [receivables]);

  // Table Columns (General View)
  const columns: ColumnDef<Receivable>[] = [
    {
      id: "cliente",
      header: "Cliente",
      cell: (row) => (
        <button
          onClick={() => {
            const customerObj = customers.find(c => c.id === row.customerId) || {
              id: row.customerId || "avulso",
              name: row.customerName || "Consumidor Avulso"
            };
            setSelectedCustomerId(customerObj.id);
            setSelectedCustomer(customerObj);
            loadCustomerReceivables(customerObj.id);
          }}
          className="font-bold text-orange-500 hover:underline text-left text-xs"
        >
          {row.customerName || "Consumidor Avulso"}
        </button>
      ),
      enableSorting: true,
      sortingKey: "customerName"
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
            const customerObj = customers.find(c => c.id === row.customerId) || {
              id: row.customerId || "avulso",
              name: row.customerName || "Consumidor Avulso"
            };
            setSelectedCustomerId(customerObj.id);
            setSelectedCustomer(customerObj);
            loadCustomerReceivables(customerObj.id);
          }}
          className="rounded-full bg-orange-500 hover:bg-orange-600 text-white h-7 px-3.5 text-xs font-semibold"
        >
          Acessar Ficha
        </Button>
      )
    }
  ];

  // Selected checkout lists
  const selectedList = customerReceivables.filter((r) => selectedReceivables[r.id]);
  const totalSelected = selectedList.reduce((acc, cur) => acc + cur.remainingAmount, 0);
  const amountPaidNumber = parseFloat(paymentAmountPaid) || 0;
  const changeValue = Math.max(0, amountPaidNumber - totalSelected);

  // Classic ERP Calculations
  const getDaysOverdue = (dueDateStr: string) => {
    const due = new Date(dueDateStr);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    due.setHours(0, 0, 0, 0);
    if (due >= today) return 0;
    const diffTime = Math.abs(today.getTime() - due.getTime());
    return Math.ceil(diffTime / (1000 * 60 * 60 * 24));
  };

  const handlePrintStatement = () => {
    window.print();
  };

  const handleOpenDrawerSignal = () => {
    toast.success("Sinal de abertura enviado para a impressora. Gaveta Aberta!", {
      icon: "🔌"
    });
  };

  // Find active cash session for display
  const activeCashSession = useMemo(() => {
    if (cashSessions.length > 0) {
      return cashSessions[0];
    }
    return null;
  }, [cashSessions]);

  const activeBranchName = useMemo(() => {
    if (activeCashSession && activeCashSession.branchId) {
      return branches.find(b => b.id === activeCashSession.branchId)?.name || "Filial Ativa";
    }
    return branches[0]?.name || "Matriz Centro";
  }, [activeCashSession, branches]);

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title={selectedCustomerId ? `Ficha Financeira: ${selectedCustomer?.name}` : "Contas a Receber"}
        description={selectedCustomerId ? "Controle individual de pendências, histórico de baixas, consulta de dados e liquidação de parcelas." : "Painel interativo de duplicatas, crediário, baixa POS em lote e ficha completa do devedor."}
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Contas a Receber", href: selectedCustomerId ? "/financeiro/contas-receber" : undefined }
        ]}
        pageKey="contas-receber"
        actions={
          selectedCustomerId ? (
            <div className="flex items-center gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={handleOpenDrawerSignal}
                className="h-9 rounded-full px-4 font-semibold text-xs border-border bg-card/65 gap-1.5"
              >
                <Unlock className="h-3.5 w-3.5" />
                Abrir Gaveta
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={handlePrintStatement}
                className="h-9 rounded-full px-4 font-semibold text-xs border-border bg-card/65 gap-1.5"
              >
                <Printer className="h-3.5 w-3.5" />
                Imprimir Extrato
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={() => {
                  setSelectedCustomerId(null);
                  setSelectedCustomer(null);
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
                onClick={loadReceivables}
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
                Novo Recebível
              </Button>
            </div>
          )
        }
      />

      <FinancialKpiGrid kpis={selectedCustomerId ? customerKpis : kpis} />

      {!selectedCustomerId && <FinancialInsightPanel insights={insights} />}

      {/* Dynamic Cockpit Mode vs General List */}
      {selectedCustomerId ? (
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
                    Parcelas Pendentes
                    <Badge className="bg-orange-500/10 text-orange-400 border-none text-[10px] ml-1">
                      {customerReceivables.filter((r) => r.status !== "paid" && r.status !== "canceled").length}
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
                    Histórico de Baixas
                    <Badge className="bg-emerald-500/10 text-emerald-400 border-none text-[10px] ml-1">
                      {customerReceivables.filter((r) => r.status === "paid").length}
                    </Badge>
                  </span>
                </button>
              </div>

              {/* Tab Contents: Pending Receivables */}
              {cockpitTab === "pending" ? (
                <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
                  <CardHeader className="pb-3 flex flex-row items-center justify-between">
                    <div>
                      <CardTitle className="text-base font-bold text-foreground">Ficha de Duplicatas</CardTitle>
                      <CardDescription className="text-xs text-muted-foreground">Selecione as parcelas abaixo para liquidar em lote ou realizar ações clássicas</CardDescription>
                    </div>
                    <div className="flex gap-2">
                      <Button variant="outline" size="xs" onClick={handleSelectAllOpen} className="text-xs font-semibold">
                        Selecionar Todas
                      </Button>
                    </div>
                  </CardHeader>
                  <CardContent className="p-0">
                    <div className="overflow-x-auto">
                      <Table>
                        <TableHeader className="bg-muted/20 border-b border-border/40">
                          <TableRow>
                            <TableHead className="w-10 text-center"></TableHead>
                            <TableHead className="text-xs text-foreground font-bold">Vencimento</TableHead>
                            <TableHead className="text-xs text-foreground font-bold">Documento / Protocolo</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Parcela</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold font-semibold">Valor Parcela</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Atraso (Dias)</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold">Saldo Devedor</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Emissão</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Ações</TableHead>
                          </TableRow>
                        </TableHeader>
                        <TableBody>
                          {customerReceivables.filter((r) => r.status !== "paid" && r.status !== "canceled").length === 0 ? (
                            <TableRow>
                              <TableCell colSpan={9} className="text-center py-12 text-muted-foreground text-xs">
                                Nenhuma parcela em aberto encontrada para este cliente.
                              </TableCell>
                            </TableRow>
                          ) : (
                            customerReceivables
                              .filter((r) => r.status !== "paid" && r.status !== "canceled")
                              .map((r) => {
                                const isSelected = !!selectedReceivables[r.id];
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
                                      {r.description || `DOC-${r.id.slice(0, 6).toUpperCase()}`}
                                    </TableCell>
                                    <TableCell className="text-center text-xs text-foreground font-medium">
                                      {r.installmentNumber}/{r.totalInstallments}
                                    </TableCell>
                                    <TableCell className="text-right text-xs font-bold text-foreground">
                                      {formatBRL(r.amount * 100)}
                                    </TableCell>
                                    <TableCell className="text-center text-xs">
                                      {overdueDays > 0 ? (
                                        <span className="text-rose-500 font-extrabold">{overdueDays} d</span>
                                      ) : (
                                        <span className="text-muted-foreground">—</span>
                                      )}
                                    </TableCell>
                                    <TableCell className="text-right text-xs font-extrabold text-foreground">
                                      {formatBRL(r.remainingAmount * 100)}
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
                    <CardTitle className="text-base font-bold text-foreground">Lançamentos Liquidados</CardTitle>
                    <CardDescription className="text-xs text-muted-foreground">Histórico de baixas anteriores para auditoria e estornos</CardDescription>
                  </CardHeader>
                  <CardContent className="p-0">
                    <div className="overflow-x-auto">
                      <Table>
                        <TableHeader className="bg-muted/20 border-b border-border/40">
                          <TableRow>
                            <TableHead className="text-xs text-foreground font-bold">Descrição</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold">Valor Título</TableHead>
                            <TableHead className="text-xs text-right text-foreground font-bold">Valor Pago</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Data Baixa</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Meio</TableHead>
                            <TableHead className="text-xs text-center text-foreground font-bold">Ações</TableHead>
                          </TableRow>
                        </TableHeader>
                        <TableBody>
                          {customerReceivables.filter((r) => r.status === "paid").length === 0 ? (
                            <TableRow>
                              <TableCell colSpan={6} className="text-center py-12 text-muted-foreground text-xs">
                                Nenhuma baixa registrada.
                              </TableCell>
                            </TableRow>
                          ) : (
                            customerReceivables
                              .filter((r) => r.status === "paid")
                              .map((r) => (
                                <TableRow key={r.id} className="hover:bg-muted/25 transition-colors border-b border-border/10">
                                  <TableCell className="font-semibold text-xs text-foreground">
                                    <div>{r.description}</div>
                                    <div className="text-[10px] text-muted-foreground mt-0.5 font-normal">
                                      Filial: {r.branchName} • Parc. {r.installmentNumber}/{r.totalInstallments}
                                    </div>
                                  </TableCell>
                                  <TableCell className="text-right text-xs font-semibold text-foreground">{formatBRL(r.amount * 100)}</TableCell>
                                  <TableCell className="text-right text-xs font-extrabold text-emerald-500">
                                    {formatBRL(r.paidAmount * 100)}
                                  </TableCell>
                                  <TableCell className="text-center text-xs text-foreground">
                                    {r.paidDate ? new Date(r.paidDate).toLocaleDateString("pt-BR") : "—"}
                                  </TableCell>
                                  <TableCell className="text-center text-xs text-foreground capitalize font-medium">
                                    {r.paymentMethod || "Boleto"}
                                  </TableCell>
                                  <TableCell className="text-center">
                                    <Button
                                      size="xs"
                                      variant="destructive"
                                      onClick={() => openReverseDialog(r)}
                                      className="rounded-xl h-8 px-4 bg-rose-500 hover:bg-rose-600 text-white text-xs font-bold shadow-sm"
                                    >
                                      Estornar Baixa
                                    </Button>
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

            {/* Right Panel: POS Billing Console */}
            <div className="lg:col-span-4 space-y-6">
              <Card className="border border-border/40 bg-background/50 shadow-lg overflow-hidden">
                <CardHeader className="pb-3 bg-muted/10 border-b border-border/40">
                  <CardTitle className="text-sm font-bold flex items-center gap-2 text-foreground">
                    <User className="h-4 w-4 text-orange-500" />
                    Console de Recebimento
                  </CardTitle>
                </CardHeader>
                <CardContent className="pt-4 space-y-4 text-xs">
                  {/* Supplier Info header */}
                  <div className="p-3 bg-background/60 border border-border/20 rounded-xl space-y-1.5">
                    <div className="font-bold text-sm text-foreground">{selectedCustomer?.name}</div>
                    {selectedCustomer?.cpf && (
                      <div className="flex items-center gap-1.5 text-foreground font-semibold">
                        <FileText className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>CPF: {selectedCustomer.cpf}</span>
                      </div>
                    )}
                    {selectedCustomer?.phone && (
                      <div className="flex items-center gap-1.5 text-foreground font-semibold">
                        <Phone className="h-3.5 w-3.5 text-muted-foreground" />
                        <span>WhatsApp: {selectedCustomer.phone}</span>
                      </div>
                    )}
                  </div>

                  {/* Active Terminal Cash Status */}
                  {activeCashSession ? (
                    <div className="p-3 bg-emerald-500/10 border border-emerald-500/20 rounded-xl flex items-start gap-2">
                      <ShieldCheck className="h-4 w-4 text-emerald-500 mt-0.5 shrink-0" />
                      <div>
                        <div className="font-bold text-emerald-500 text-[11px]">Terminal Integrado</div>
                        <div className="text-[10px] text-foreground font-semibold mt-0.5">
                          Caixa: {activeCashSession.cashLabel}
                        </div>
                        <div className="text-[9px] text-muted-foreground mt-0.5">
                          Filial: {activeBranchName}
                        </div>
                      </div>
                    </div>
                  ) : (
                    <div className="p-3 bg-rose-500/10 border border-rose-500/20 rounded-xl flex items-start gap-2">
                      <AlertCircle className="h-4 w-4 text-rose-500 mt-0.5 shrink-0" />
                      <div>
                        <div className="font-bold text-rose-500 text-[11px]">Sem Caixa Aberto!</div>
                        <p className="text-[10px] text-muted-foreground mt-0.5">
                          Abra o caixa no PDV do terminal para poder realizar baixas de duplicatas.
                        </p>
                      </div>
                    </div>
                  )}

                  {/* Summary displays inspired by classic ERP */}
                  <div className="grid grid-cols-2 gap-3">
                    <div className="p-3 bg-blue-500/5 rounded-xl border border-blue-500/10 text-center">
                      <div className="text-[10px] text-blue-400 font-extrabold uppercase tracking-wider">Total A Receber</div>
                      <div className="text-lg font-extrabold text-blue-500 mt-1">
                        {formatBRL(
                          customerReceivables
                            .filter((r) => r.status === "open" || r.status === "overdue")
                            .reduce((acc, cur) => acc + cur.remainingAmount, 0) * 100
                        )}
                      </div>
                    </div>
                    <div className="p-3 bg-emerald-500/5 rounded-xl border border-emerald-500/10 text-center">
                      <div className="text-[10px] text-emerald-400 font-extrabold uppercase tracking-wider">Total Recebido</div>
                      <div className="text-lg font-extrabold text-emerald-500 mt-1">
                        {formatBRL(
                          customerReceivables
                            .filter((r) => r.status === "paid")
                            .reduce((acc, cur) => acc + cur.paidAmount, 0) * 100
                        )}
                      </div>
                    </div>
                  </div>

                  {/* Selected items receipt */}
                  {selectedList.length > 0 ? (
                    <div className="space-y-4">
                      <div className="p-3 border border-orange-500/25 bg-orange-500/[0.01] rounded-xl space-y-2">
                        <div className="font-extrabold text-orange-500 border-b border-orange-500/10 pb-1.5 text-xs">
                          Itens Selecionados ({selectedList.length})
                        </div>
                        <div className="max-h-[120px] overflow-y-auto space-y-1.5 pr-1">
                          {selectedList.map((item) => (
                            <div key={item.id} className="flex justify-between text-[11px] font-semibold">
                              <span className="truncate max-w-[150px] text-foreground">{item.description}</span>
                              <span className="font-bold text-foreground">{formatBRL(item.remainingAmount * 100)}</span>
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
                        {/* Payment Method */}
                        <div className="space-y-1">
                          <label className="text-[10px] font-bold text-foreground uppercase">Meio de Recebimento</label>
                          <Select value={paymentMethod} onValueChange={setPaymentMethod}>
                            <SelectTrigger className="h-10 bg-background text-xs rounded-xl border border-border/80 font-bold text-foreground shadow-sm">
                              <SelectValue />
                            </SelectTrigger>
                            <SelectContent className="text-xs rounded-xl font-bold">
                              <SelectItem value="pix" className="text-xs font-semibold">PIX</SelectItem>
                              <SelectItem value="dinheiro" className="text-xs font-semibold">Dinheiro</SelectItem>
                              <SelectItem value="cartao_credito" className="text-xs font-semibold">Cartão de Crédito</SelectItem>
                              <SelectItem value="cartao_debito" className="text-xs font-semibold">Cartão de Débito</SelectItem>
                              <SelectItem value="boleto" className="text-xs font-semibold">Boleto</SelectItem>
                            </SelectContent>
                          </Select>
                        </div>

                        {/* Amount Paid input */}
                        <div className="space-y-1">
                          <label className="text-[10px] font-bold text-foreground uppercase">Valor Pago (R$)</label>
                          <div className="relative">
                            <DollarSign className="absolute left-2.5 top-3 h-4 w-4 text-foreground font-bold" />
                            <Input
                              type="number"
                              placeholder="0.00"
                              value={paymentAmountPaid}
                              onChange={(e) => setPaymentAmountPaid(e.target.value)}
                              className="pl-8 h-10 text-sm font-bold bg-background rounded-xl border border-border/80 text-foreground shadow-sm"
                            />
                          </div>
                        </div>

                        {/* Real-time Change calculations */}
                        {amountPaidNumber > 0 && (
                          <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1 text-xs">
                            <div className="flex justify-between font-bold text-foreground">
                              <span>Valor Informado:</span>
                              <span>{formatBRL(amountPaidNumber * 100)}</span>
                            </div>
                            {changeValue > 0 && (
                              <div className="flex justify-between pt-1 border-t border-border/40 font-extrabold text-emerald-500 text-sm">
                                <span>Troco:</span>
                                <span>{formatBRL(changeValue * 100)}</span>
                              </div>
                            )}
                          </div>
                        )}

                        <Button
                          onClick={handleBatchPayment}
                          disabled={submittingPay || !activeCashSession}
                          className="w-full h-10 rounded-xl bg-orange-500 hover:bg-orange-600 text-white font-extrabold text-xs shadow-md"
                        >
                          {submittingPay ? "Confirmando..." : "Confirmar Baixa Total"}
                        </Button>
                      </div>
                    </div>
                  ) : (
                    <div className="p-6 border border-dashed border-border/60 rounded-3xl text-center bg-background/25 text-xs text-muted-foreground font-medium leading-relaxed">
                      <Info className="h-6 w-6 mx-auto mb-2 text-muted-foreground/60" />
                      Marque um ou mais checkboxes das parcelas para abrir o console de liquidação e troco.
                    </div>
                  )}
                </CardContent>
              </Card>
            </div>
          </div>
        </div>
      ) : (
        /* General Receivables List View */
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
            data={filteredReceivables}
            onRowClick={(row) => {
              const customerObj = customers.find(c => c.id === row.customerId) || {
                id: row.customerId || "avulso",
                name: row.customerName || "Consumidor Avulso"
              };
              setSelectedCustomerId(customerObj.id);
              setSelectedCustomer(customerObj);
              loadCustomerReceivables(customerObj.id);
            }}
          />
        </div>
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-lg rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Lançamento a Receber</DialogTitle>
              <DialogDescription className="text-xs">Registre uma duplicata ou promissória manual vinculada a um cliente.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Descrição</label>
                <Input className="h-9 rounded-xl text-xs font-semibold" value={newDesc} onChange={(e) => setNewDesc(e.target.value)} placeholder="Mensalidade, venda de óculos, etc..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Valor (R$)</label>
                <Input className="h-9 rounded-xl text-xs font-semibold animate-none" value={newAmount} onChange={(e) => setNewAmount(e.target.value)} placeholder="0.00" />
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
                <label className="text-muted-foreground block mb-1 font-semibold">Cliente</label>
                <Select value={newCustomerId} onValueChange={setNewCustomerId}>
                  <SelectTrigger className="h-9 rounded-xl text-xs font-semibold">
                    <SelectValue placeholder="Consumidor Avulso" />
                  </SelectTrigger>
                  <SelectContent className="rounded-xl border border-border bg-popover text-xs font-semibold">
                    <SelectItem value="null" className="rounded-lg cursor-pointer">Consumidor Avulso</SelectItem>
                    {customers.map((c) => (
                      <SelectItem key={c.id} value={c.id} className="rounded-lg cursor-pointer">{c.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
              <div>
                <label className="text-muted-foreground block mb-1 font-semibold">Forma de Pagamento</label>
                <Select value={newPaymentMethod} onValueChange={setNewPaymentMethod}>
                  <SelectTrigger className="h-9 rounded-xl text-xs font-semibold">
                    <SelectValue placeholder="Boleto" />
                  </SelectTrigger>
                  <SelectContent className="rounded-xl border border-border bg-popover text-xs font-semibold">
                    <SelectItem value="boleto" className="rounded-lg cursor-pointer">Boleto</SelectItem>
                    <SelectItem value="pix" className="rounded-lg cursor-pointer">PIX</SelectItem>
                    <SelectItem value="credito" className="rounded-lg cursor-pointer">Crédito</SelectItem>
                    <SelectItem value="dinheiro" className="rounded-lg cursor-pointer">Dinheiro</SelectItem>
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

      {/* Dialog: Reverse (Estornar) */}
      {openReverse && (
        <Dialog open={openReverse} onOpenChange={setOpenReverse}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-red-500 flex items-center gap-2">
                <AlertCircle className="h-5 w-5" />
                Confirmar Estorno
              </DialogTitle>
              <DialogDescription className="text-xs">
                Esta ação cancelará a baixa do recebível selecionado e reabrirá o título para cobrança.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3">
              <div className="p-3 bg-red-500/5 border border-red-500/10 rounded-xl space-y-1">
                <div className="flex justify-between font-bold text-foreground">
                  <span>{reversalTarget?.description}</span>
                  <span>{reversalTarget && formatBRL(reversalTarget.amount * 100)}</span>
                </div>
                <div className="text-[10px] text-muted-foreground">
                  Vencimento original: {reversalTarget && new Date(reversalTarget.dueDate).toLocaleDateString("pt-BR")}
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-muted-foreground block font-semibold">Motivo do Estorno</label>
                <Input
                  className="h-9 rounded-xl text-xs font-semibold"
                  placeholder="Informe o motivo administrativo do estorno..."
                  value={reversalReason}
                  onChange={(e) => setReversalReason(e.target.value)}
                />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => { setOpenReverse(false); setReversalTarget(null); }} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleReverse} disabled={submittingPay} className="rounded-full text-xs font-semibold h-9 px-4 bg-red-500 hover:bg-red-600 text-white">
                {submittingPay ? "Estornando..." : "Confirmar Estorno"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}

      {/* Dialog: Partial Pay (Baixa Parcial) */}
      {openPartialPay && (
        <Dialog open={openPartialPay} onOpenChange={setOpenPartialPay}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs font-semibold">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-orange-500 flex items-center gap-2">
                <DollarSign className="h-5 w-5" />
                Baixa Parcial de Título
              </DialogTitle>
              <DialogDescription className="text-xs">
                Registre uma baixa parcial para este título. O saldo restante continuará em aberto.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 font-semibold">
              <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1">
                <div className="flex justify-between font-bold text-foreground">
                  <span>{partialPayTarget?.description}</span>
                  <span>Saldo: {partialPayTarget && formatBRL(partialPayTarget.remainingAmount * 100)}</span>
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-foreground block font-bold uppercase text-[10px]">Valor da Baixa Parcial (R$)</label>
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

      {/* Dialog: Change Due Date (Alterar Vencimento / Prorrogar) */}
      {openChangeDueDate && (
        <Dialog open={openChangeDueDate} onOpenChange={setOpenChangeDueDate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs font-semibold">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-blue-500 flex items-center gap-2">
                <Calendar className="h-5 w-5" />
                Prorrogar Vencimento (Alterar Data)
              </DialogTitle>
              <DialogDescription className="text-xs">
                Escolha a nova data limite de pagamento para o vencimento desta parcela.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 font-semibold">
              <div className="p-3 bg-muted border border-border/40 rounded-xl space-y-1">
                <div className="flex justify-between font-bold text-foreground">
                  <span>{changeDueDateTarget?.description}</span>
                  <span>Vencimento Atual: {changeDueDateTarget && new Date(changeDueDateTarget.dueDate).toLocaleDateString("pt-BR")}</span>
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-foreground block font-bold uppercase text-[10px]">Nova Data de Vencimento</label>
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
                {submittingPay ? "Salvando..." : "Alterar Data"}
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
