"use client";

import { useEffect, useState, useCallback } from "react";
import Link from "next/link";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { toast } from "sonner";
import {
  Plus,
  RefreshCcw,
  DollarSign,
  Calendar,
  Filter,
  User,
  ExternalLink,
  RotateCcw,
  Ban,
  CheckCircle2,
  AlertTriangle,
  Clock,
  ChevronRight,
  Receipt,
  ShoppingBag,
  FileText,
  Building2,
  CreditCard
} from "lucide-react";

type PayableListItem = {
  id: string;
  branchId: string;
  branchName: string;
  supplierId?: string | null;
  supplierName?: string | null;
  purchaseId?: string | null;
  payableNumber: string;
  description: string;
  originalAmount: number;
  amount: number;
  effectiveAmount: number;
  paidAmount: number;
  remainingAmount: number;
  isOverdue: boolean;
  competenceDate?: string | null;
  issueDate?: string | null;
  dueDate: string;
  paidDate?: string | null;
  status: string; // "OPEN" | "PARTIALLY_PAID" | "PAID" | "CANCELED" | "OVERDUE"
  source: string;
  originType?: string | null;
  documentType?: string | null;
  documentNumber?: string | null;
  fiscalKey?: string | null;
  paymentMethod?: string | null;
  installmentNumber: number;
  totalInstallments: number;
  version: number;
  createdAt: string;
};

type PayablePaymentItem = {
  id: string;
  amount: number;
  discountAmount: number;
  interestAmount: number;
  penaltyAmount: number;
  paidAt: string;
  paymentMethod: string;
  cashAccountId?: string | null;
  userId: string;
  notes?: string | null;
};

type PayableReversalItem = {
  id: string;
  financialPayablePaymentId: string;
  revertedAmount: number;
  revertedAt: string;
  userId: string;
  reason: string;
};

type PayableDetail = PayableListItem & {
  supplierDocument?: string | null;
  purchaseReconciliationId?: string | null;
  payments: PayablePaymentItem[];
  reversals: PayableReversalItem[];
};

type SummaryData = {
  totalOpenAmount: number;
  openCount: number;
  partiallyPaidAmount: number;
  partiallyPaidCount: number;
  overdueAmount: number;
  overdueCount: number;
  dueTodayAmount: number;
  dueTodayCount: number;
  dueNext7DaysAmount: number;
  dueNext7DaysCount: number;
  paidMonthAmount: number;
  paidCount: number;
  totalAmount: number;
  totalCount: number;
};

type Branch = {
  id: string;
  name: string;
};

type Supplier = {
  id: string;
  name: string;
};

export default function PayablesPage() {
  const [loading, setLoading] = useState(true);
  const [loadingSummary, setLoadingSummary] = useState(true);
  const [payables, setPayables] = useState<PayableListItem[]>([]);
  const [summary, setSummary] = useState<SummaryData | null>(null);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);

  // Active Branch
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");

  // Filters
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [supplierFilter, setSupplierFilter] = useState<string>("all");
  const [queryText, setQueryText] = useState("");
  const [startDate, setStartDate] = useState("");
  const [endDate, setEndDate] = useState("");
  const [page, setPage] = useState(1);
  const [totalItems, setTotalItems] = useState(0);

  // Detail Modal
  const [openDetail, setOpenDetail] = useState(false);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [selectedDetail, setSelectedDetail] = useState<PayableDetail | null>(null);

  // Pay Modal (2 Steps with Cash Account Selection)
  const [openPayModal, setOpenPayModal] = useState(false);
  const [payStep, setPayStep] = useState<1 | 2>(1);
  const [payAmountInput, setPayAmountInput] = useState("");
  const [payInterestInput, setPayInterestInput] = useState("0");
  const [payPenaltyInput, setPayPenaltyInput] = useState("0");
  const [payDiscountInput, setPayDiscountInput] = useState("0");
  const [payMethodSelect, setPayMethodSelect] = useState("pix");
  const [payAccountSelect, setPayAccountSelect] = useState("caixa_operacional");
  const [payNotesInput, setPayNotesInput] = useState("");
  const [submittingPay, setSubmittingPay] = useState(false);

  // Reversal Modal
  const [openReversalModal, setOpenReversalModal] = useState(false);
  const [reversalReasonInput, setReversalReasonInput] = useState("");
  const [submittingReversal, setSubmittingReversal] = useState(false);

  // Create Manual Modal
  const [openCreateModal, setOpenCreateModal] = useState(false);
  const [newDesc, setNewDesc] = useState("");
  const [newAmount, setNewAmount] = useState("");
  const [newDueDate, setNewDueDate] = useState("");
  const [newSupplierId, setNewSupplierId] = useState("null");
  const [newDocumentType, setNewDocumentType] = useState("NF-e");
  const [newDocumentNumber, setNewDocumentNumber] = useState("");
  const [newPaymentMethod, setNewPaymentMethod] = useState("pix");
  const [submittingCreate, setSubmittingCreate] = useState(false);

  // Initial Metadata Load
  useEffect(() => {
    async function loadMetadata() {
      try {
        const bRes = await fetch("/api/settings/branches");
        if (bRes.ok) {
          const bData = await bRes.json();
          const list = Array.isArray(bData) ? bData : [];
          setBranches(list);
          if (list.length > 0) {
            setSelectedBranchId(list[0].id);
          }
        }

        const sRes = await fetch("/api/financial/suppliers");
        if (sRes.ok) {
          const sData = await sRes.json();
          setSuppliers(Array.isArray(sData) ? sData : sData?.items || []);
        }
      } catch (err) {
        console.error("Erro carregando metadados", err);
      }
    }
    loadMetadata();
  }, []);

  const fetchPayables = useCallback(async () => {
    if (!selectedBranchId) return;
    setLoading(true);
    try {
      const params = new URLSearchParams();
      params.set("page", page.toString());
      params.set("pageSize", "15");
      if (statusFilter !== "all") params.set("status", statusFilter);
      if (supplierFilter !== "all") params.set("supplierId", supplierFilter);
      if (queryText.trim()) params.set("search", queryText.trim());
      if (startDate) params.set("startDate", startDate);
      if (endDate) params.set("endDate", endDate);

      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables?${params.toString()}`);
      if (res.ok) {
        const data = await res.json();
        setPayables(data.items || []);
        setTotalItems(data.total || 0);
      } else {
        toast.error("Erro ao carregar lista de contas a pagar.");
      }
    } catch (err) {
      toast.error("Falha na requisição de contas a pagar.");
    } finally {
      setLoading(false);
    }
  }, [selectedBranchId, page, statusFilter, supplierFilter, queryText, startDate, endDate]);

  const fetchSummary = useCallback(async () => {
    if (!selectedBranchId) return;
    setLoadingSummary(true);
    try {
      const params = new URLSearchParams();
      if (startDate) params.set("startDate", startDate);
      if (endDate) params.set("endDate", endDate);

      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables/summary?${params.toString()}`);
      if (res.ok) {
        const data = await res.json();
        setSummary(data);
      }
    } catch (err) {
      console.error("Erro carregando resumo financeiro", err);
    } finally {
      setLoadingSummary(false);
    }
  }, [selectedBranchId, startDate, endDate]);

  useEffect(() => {
    if (selectedBranchId) {
      fetchPayables();
      fetchSummary();
    }
  }, [selectedBranchId, fetchPayables, fetchSummary]);

  async function openDetailModal(id: string) {
    if (!selectedBranchId) return;
    setOpenDetail(true);
    setLoadingDetail(true);
    try {
      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables/${id}`);
      if (res.ok) {
        const data = await res.json();
        setSelectedDetail(data);
      } else {
        toast.error("Erro ao buscar detalhes da obrigação.");
        setOpenDetail(false);
      }
    } catch (err) {
      toast.error("Erro de comunicação com o servidor.");
      setOpenDetail(false);
    } finally {
      setLoadingDetail(false);
    }
  }

  function handlePreparePay(pay: PayableListItem | PayableDetail) {
    setSelectedDetail(pay as PayableDetail);
    setPayAmountInput(pay.remainingAmount.toFixed(2));
    setPayInterestInput("0.00");
    setPayPenaltyInput("0.00");
    setPayDiscountInput("0.00");
    setPayMethodSelect(pay.paymentMethod || "pix");
    setPayAccountSelect("caixa_operacional");
    setPayNotesInput("");
    setPayStep(1);
    setOpenPayModal(true);
  }

  async function handleConfirmPay() {
    if (!selectedDetail || !selectedBranchId) return;

    const amountNum = parseFloat(payAmountInput);
    if (isNaN(amountNum) || amountNum <= 0) {
      toast.error("Informe um valor de baixa válido.");
      return;
    }

    setSubmittingPay(true);
    try {
      const payload = {
        amount: amountNum,
        interestAmount: parseFloat(payInterestInput) || 0,
        penaltyAmount: parseFloat(payPenaltyInput) || 0,
        discountAmount: parseFloat(payDiscountInput) || 0,
        paymentMethod: payMethodSelect,
        notes: payNotesInput.trim() || undefined
      };

      const idempotencyKey = `pay-${selectedDetail.id}-${Date.now()}`;
      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables/${selectedDetail.id}/pay`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "If-Match": `"${selectedDetail.version}"`,
          "Idempotency-Key": idempotencyKey
        },
        body: JSON.stringify(payload)
      });

      if (res.ok) {
        toast.success("Pagamento/Baixa efetuado com sucesso!");
        setOpenPayModal(false);
        setOpenDetail(false);
        fetchPayables();
        fetchSummary();
      } else if (res.status === 409) {
        toast.error("Conflito de concorrência (409): A conta foi alterada por outro usuário. Dados atualizados.");
        setOpenPayModal(false);
        if (openDetail) openDetailModal(selectedDetail.id);
        fetchPayables();
      } else {
        const errObj = await res.json();
        toast.error(errObj?.message || "Falha ao processar pagamento.");
      }
    } catch (err) {
      toast.error("Erro inesperado durante a execução da baixa.");
    } finally {
      setSubmittingPay(false);
    }
  }

  async function handleConfirmReversal() {
    if (!selectedDetail || !selectedBranchId) return;
    if (!reversalReasonInput.trim()) {
      toast.error("Informe a justificativa do estorno.");
      return;
    }

    setSubmittingReversal(true);
    try {
      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables/${selectedDetail.id}/reversals`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ reason: reversalReasonInput.trim() })
      });

      if (res.ok) {
        toast.success("Estorno registrado com sucesso!");
        setOpenReversalModal(false);
        setReversalReasonInput("");
        openDetailModal(selectedDetail.id);
        fetchPayables();
        fetchSummary();
      } else {
        const errObj = await res.json();
        toast.error(errObj?.message || "Falha ao registrar estorno.");
      }
    } catch (err) {
      toast.error("Erro ao comunicar com o servidor.");
    } finally {
      setSubmittingReversal(false);
    }
  }

  async function handleCancelPayable(id: string) {
    if (!selectedBranchId) return;
    if (!confirm("Tem certeza que deseja cancelar esta conta a pagar?")) return;

    try {
      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables/${id}/cancel`, {
        method: "POST"
      });

      if (res.ok) {
        toast.success("Conta a pagar cancelada com sucesso!");
        if (openDetail) openDetailModal(id);
        fetchPayables();
        fetchSummary();
      } else {
        const errObj = await res.json();
        toast.error(errObj?.message || "Não foi possível cancelar o título.");
      }
    } catch (err) {
      toast.error("Erro de comunicação com o servidor.");
    }
  }

  async function handleCreateManual() {
    if (!selectedBranchId) return;
    if (!newDesc.trim() || !newAmount || !newDueDate) {
      toast.error("Preencha Descrição, Valor e Data de Vencimento.");
      return;
    }

    setSubmittingCreate(true);
    try {
      const payload = {
        branchId: selectedBranchId,
        supplierId: newSupplierId === "null" ? null : newSupplierId,
        description: newDesc.trim(),
        amount: parseFloat(newAmount),
        dueDate: newDueDate,
        documentType: newDocumentType,
        documentNumber: newDocumentNumber.trim() || undefined,
        paymentMethod: newPaymentMethod,
        status: "OPEN"
      };

      const res = await fetch(`/api/v1/branches/${selectedBranchId}/financial/payables`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload)
      });

      if (res.ok) {
        toast.success("Conta a pagar manual criada com sucesso!");
        setOpenCreateModal(false);
        setNewDesc("");
        setNewAmount("");
        setNewDueDate("");
        setNewDocumentNumber("");
        fetchPayables();
        fetchSummary();
      } else {
        const errObj = await res.json();
        toast.error(errObj?.message || "Erro ao criar conta a pagar manual.");
      }
    } catch (err) {
      toast.error("Falha ao enviar requisição.");
    } finally {
      setSubmittingCreate(false);
    }
  }

  // Preview calculations for Pay Modal Step 1
  const origVal = selectedDetail ? selectedDetail.remainingAmount : 0;
  const payVal = parseFloat(payAmountInput) || 0;
  const intVal = parseFloat(payInterestInput) || 0;
  const penVal = parseFloat(payPenaltyInput) || 0;
  const discVal = parseFloat(payDiscountInput) || 0;

  const effPay = payVal + intVal + penVal - discVal;
  const resultingBalance = Math.max(0, origVal - payVal);

  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Contas a Pagar" }
        ]}
      />

      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4">
        <PageTitle
          title="Contas a Pagar"
          description="Gestão de obrigações com fornecedores, saídas de caixa/banco, baixas imutáveis e auditoria"
        />

        <div className="flex items-center gap-3 w-full sm:w-auto">
          {branches.length > 0 && (
            <Select value={selectedBranchId} onValueChange={setSelectedBranchId}>
              <SelectTrigger className="w-[200px]">
                <SelectValue placeholder="Selecione a Filial" />
              </SelectTrigger>
              <SelectContent>
                {branches.map(b => (
                  <SelectItem key={b.id} value={b.id}>{b.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          )}

          <Button
            onClick={() => setOpenCreateModal(true)}
            className="bg-primary text-primary-foreground hover:bg-primary/90"
          >
            <Plus className="w-4 h-4 mr-2" /> Nova Conta a Pagar
          </Button>

          <Button variant="outline" size="icon" onClick={() => { fetchPayables(); fetchSummary(); }}>
            <RefreshCcw className="w-4 h-4" />
          </Button>
        </div>
      </div>

      {/* KPI Cards (Incluindo Vence Hoje e Próximos 7 Dias) */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
        <Card className="bg-slate-900 border-slate-800 text-white">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-slate-400">Total a Pagar</CardTitle>
            <DollarSign className="w-4 h-4 text-amber-400" />
          </CardHeader>
          <CardContent>
            {loadingSummary ? (
              <Skeleton className="h-8 w-24 bg-slate-800" />
            ) : (
              <div>
                <div className="text-xl font-bold text-amber-400">
                  R$ {(summary?.totalOpenAmount || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </div>
                <p className="text-xs text-slate-400 mt-1">
                  {(summary?.openCount || 0) + (summary?.partiallyPaidCount || 0)} obrigações
                </p>
              </div>
            )}
          </CardContent>
        </Card>

        <Card className="bg-slate-900 border-slate-800 text-white">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-slate-400">Vence Hoje</CardTitle>
            <Clock className="w-4 h-4 text-orange-400" />
          </CardHeader>
          <CardContent>
            {loadingSummary ? (
              <Skeleton className="h-8 w-24 bg-slate-800" />
            ) : (
              <div>
                <div className="text-xl font-bold text-orange-400">
                  R$ {(summary?.dueTodayAmount || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </div>
                <p className="text-xs text-slate-400 mt-1">
                  {summary?.dueTodayCount || 0} títulos com vencimento hoje
                </p>
              </div>
            )}
          </CardContent>
        </Card>

        <Card className="bg-slate-900 border-slate-800 text-white">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-slate-400">Próximos 7 Dias</CardTitle>
            <Calendar className="w-4 h-4 text-blue-400" />
          </CardHeader>
          <CardContent>
            {loadingSummary ? (
              <Skeleton className="h-8 w-24 bg-slate-800" />
            ) : (
              <div>
                <div className="text-xl font-bold text-blue-400">
                  R$ {(summary?.dueNext7DaysAmount || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </div>
                <p className="text-xs text-slate-400 mt-1">
                  {summary?.dueNext7DaysCount || 0} contas previstas
                </p>
              </div>
            )}
          </CardContent>
        </Card>

        <Card className="bg-slate-900 border-slate-800 text-white">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-slate-400">Vencidos (Overdue)</CardTitle>
            <AlertTriangle className="w-4 h-4 text-rose-400" />
          </CardHeader>
          <CardContent>
            {loadingSummary ? (
              <Skeleton className="h-8 w-24 bg-slate-800" />
            ) : (
              <div>
                <div className="text-xl font-bold text-rose-400">
                  R$ {(summary?.overdueAmount || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </div>
                <p className="text-xs text-slate-400 mt-1">
                  {summary?.overdueCount || 0} contas em atraso
                </p>
              </div>
            )}
          </CardContent>
        </Card>

        <Card className="bg-slate-900 border-slate-800 text-white">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <CardTitle className="text-sm font-medium text-slate-400">Pago no Mês</CardTitle>
            <CheckCircle2 className="w-4 h-4 text-emerald-400" />
          </CardHeader>
          <CardContent>
            {loadingSummary ? (
              <Skeleton className="h-8 w-24 bg-slate-800" />
            ) : (
              <div>
                <div className="text-xl font-bold text-emerald-400">
                  R$ {(summary?.paidMonthAmount || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                </div>
                <p className="text-xs text-slate-400 mt-1">
                  {summary?.paidCount || 0} liquidadas
                </p>
              </div>
            )}
          </CardContent>
        </Card>
      </div>

      {/* Filters Bar */}
      <Card className="p-4 bg-slate-950 border-slate-850">
        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-5 gap-3 items-end">
          <div>
            <label className="text-xs text-slate-400 font-medium mb-1 block">Buscar</label>
            <Input
              placeholder="Nº Título / Doc / Fornecedor..."
              value={queryText}
              onChange={e => setQueryText(e.target.value)}
              className="h-9 bg-slate-900 border-slate-800"
            />
          </div>

          <div>
            <label className="text-xs text-slate-400 font-medium mb-1 block">Status</label>
            <Select value={statusFilter} onValueChange={setStatusFilter}>
              <SelectTrigger className="h-9 bg-slate-900 border-slate-800">
                <SelectValue placeholder="Todos os Status" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todos os Status</SelectItem>
                <SelectItem value="OPEN">Em Aberto (OPEN)</SelectItem>
                <SelectItem value="PARTIALLY_PAID">Parcialmente Pago</SelectItem>
                <SelectItem value="OVERDUE">Vencidos (OVERDUE)</SelectItem>
                <SelectItem value="PAID">Quitados (PAID)</SelectItem>
                <SelectItem value="CANCELED">Cancelados</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div>
            <label className="text-xs text-slate-400 font-medium mb-1 block">Fornecedor</label>
            <Select value={supplierFilter} onValueChange={setSupplierFilter}>
              <SelectTrigger className="h-9 bg-slate-900 border-slate-800">
                <SelectValue placeholder="Todos os Fornecedores" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">Todos os Fornecedores</SelectItem>
                {suppliers.map(s => (
                  <SelectItem key={s.id} value={s.id}>{s.name}</SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <div>
            <label className="text-xs text-slate-400 font-medium mb-1 block">Vencimento De</label>
            <Input
              type="date"
              value={startDate}
              onChange={e => setStartDate(e.target.value)}
              className="h-9 bg-slate-900 border-slate-800"
            />
          </div>

          <div>
            <label className="text-xs text-slate-400 font-medium mb-1 block">Vencimento Até</label>
            <Input
              type="date"
              value={endDate}
              onChange={e => setEndDate(e.target.value)}
              className="h-9 bg-slate-900 border-slate-800"
            />
          </div>
        </div>
      </Card>

      {/* Payables Table */}
      <Card className="border-slate-800 bg-slate-950 overflow-hidden">
        <Table>
          <TableHeader className="bg-slate-900">
            <TableRow>
              <TableHead className="text-slate-300 font-semibold">Nº Título / Doc</TableHead>
              <TableHead className="text-slate-300 font-semibold">Fornecedor</TableHead>
              <TableHead className="text-slate-300 font-semibold">Descrição / Origem</TableHead>
              <TableHead className="text-slate-300 font-semibold">Vencimento</TableHead>
              <TableHead className="text-slate-300 font-semibold">Valor Efetivo</TableHead>
              <TableHead className="text-slate-300 font-semibold">Saldo Restante</TableHead>
              <TableHead className="text-slate-300 font-semibold">Status</TableHead>
              <TableHead className="text-slate-300 font-semibold text-right">Ações</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {loading ? (
              Array.from({ length: 5 }).map((_, idx) => (
                <TableRow key={idx}>
                  <TableCell><Skeleton className="h-4 w-20 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-28 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-20 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-16 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-16 bg-slate-800" /></TableCell>
                  <TableCell><Skeleton className="h-6 w-24 bg-slate-800" /></TableCell>
                  <TableCell className="text-right"><Skeleton className="h-8 w-20 bg-slate-800 ml-auto" /></TableCell>
                </TableRow>
              ))
            ) : payables.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} className="text-center py-8 text-slate-400">
                  Nenhuma conta a pagar encontrada para os filtros selecionados.
                </TableCell>
              </TableRow>
            ) : (
              payables.map(item => {
                let badgeText = item.status;
                let badgeClass = "border-slate-700 text-slate-300";

                if (item.status === "PAID") {
                  badgeText = "Pago";
                  badgeClass = "bg-emerald-950 text-emerald-300 border-emerald-800";
                } else if (item.status === "PARTIALLY_PAID") {
                  badgeText = "Parcialmente Pago";
                  badgeClass = "bg-amber-950 text-amber-300 border-amber-800";
                } else if (item.isOverdue) {
                  badgeText = "Vencido (Overdue)";
                  badgeClass = "bg-rose-950 text-rose-300 border-rose-800";
                } else if (item.status === "OPEN") {
                  badgeText = "Em Aberto";
                  badgeClass = "bg-blue-950 text-blue-300 border-blue-800";
                } else if (item.status === "CANCELED") {
                  badgeText = "Cancelado";
                  badgeClass = "bg-slate-800 text-slate-400 border-slate-700";
                }

                return (
                  <TableRow key={item.id} className="hover:bg-slate-900/50 border-slate-850">
                    <TableCell className="font-mono text-sm text-slate-200">
                      <div>{item.payableNumber}</div>
                      {item.documentNumber && (
                        <div className="text-xs text-slate-500 font-mono">Doc: {item.documentNumber}</div>
                      )}
                    </TableCell>
                    <TableCell className="text-slate-300 font-medium">
                      {item.supplierName || "Fornecedor Não Informado"}
                    </TableCell>
                    <TableCell className="text-slate-300 text-xs">
                      <div>{item.description}</div>
                      <div className="text-slate-500 font-mono mt-0.5">
                        Origem: {item.originType || "Manual"}
                      </div>
                    </TableCell>
                    <TableCell className="text-slate-300 font-mono text-xs">
                      {new Date(item.dueDate).toLocaleDateString("pt-BR")}
                    </TableCell>
                    <TableCell className="text-slate-200 font-semibold text-xs">
                      R$ {item.effectiveAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </TableCell>
                    <TableCell className="text-slate-200 font-bold text-xs">
                      R$ {item.remainingAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </TableCell>
                    <TableCell>
                      <Badge className={badgeClass}>{badgeText}</Badge>
                    </TableCell>
                    <TableCell className="text-right space-x-2">
                      <Button
                        size="sm"
                        variant="secondary"
                        onClick={() => openDetailModal(item.id)}
                      >
                        Detalhes
                      </Button>
                      {item.status !== "PAID" && item.status !== "CANCELED" && (
                        <Button
                          size="sm"
                          className="bg-amber-600 hover:bg-amber-500 text-white"
                          onClick={() => handlePreparePay(item)}
                        >
                          Pagar
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                );
              })
            )}
          </TableBody>
        </Table>
      </Card>

      {/* Detail & Origin Modal */}
      <Dialog open={openDetail} onOpenChange={setOpenDetail}>
        <DialogContent className="max-w-3xl bg-slate-950 border-slate-800 text-white">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2 text-xl font-bold text-amber-400">
              <Receipt className="w-5 h-5 text-amber-400" />
              Detalhes da Obrigação {selectedDetail?.payableNumber}
            </DialogTitle>
            <DialogDescription className="text-slate-400">
              Origem da compra, fornecedor, documento fiscal, histórico de pagamentos e auditoria
            </DialogDescription>
          </DialogHeader>

          {loadingDetail ? (
            <div className="space-y-4 py-4">
              <Skeleton className="h-6 w-1/3 bg-slate-900" />
              <Skeleton className="h-20 w-full bg-slate-900" />
            </div>
          ) : selectedDetail ? (
            <div className="space-y-6 py-2 text-sm">
              {/* Header Info */}
              <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 p-4 rounded-lg bg-slate-900 border border-slate-800">
                <div>
                  <span className="text-xs text-slate-400 block">Fornecedor</span>
                  <span className="font-semibold text-slate-200 block">{selectedDetail.supplierName || "Não informado"}</span>
                  <span className="text-xs text-slate-500">{selectedDetail.supplierDocument || ""}</span>
                </div>
                <div>
                  <span className="text-xs text-slate-400 block">Origem Comercial/Fiscal</span>
                  <span className="font-semibold text-amber-400 block">
                    {selectedDetail.originType || "Manual"}
                  </span>
                  {selectedDetail.documentNumber && (
                    <span className="text-xs text-slate-400 block">Doc: {selectedDetail.documentNumber}</span>
                  )}
                </div>
                <div>
                  <span className="text-xs text-slate-400 block">Data de Emissão</span>
                  <span className="font-semibold text-slate-200 block">
                    {selectedDetail.issueDate ? new Date(selectedDetail.issueDate).toLocaleDateString("pt-BR") : "N/I"}
                  </span>
                </div>
                <div>
                  <span className="text-xs text-slate-400 block">Vencimento</span>
                  <span className="font-semibold text-slate-200 block">
                    {new Date(selectedDetail.dueDate).toLocaleDateString("pt-BR")}
                  </span>
                </div>
              </div>

              {/* Fiscal Key Bar if available */}
              {selectedDetail.fiscalKey && (
                <div className="p-3 rounded-lg bg-slate-900/90 border border-slate-800 flex items-center justify-between text-xs">
                  <span className="text-slate-400 font-medium">Chave NFe (44 dígitos):</span>
                  <span className="font-mono text-slate-200 tracking-wider">{selectedDetail.fiscalKey}</span>
                </div>
              )}

              {/* Values Summary */}
              <div className="grid grid-cols-3 gap-4 p-4 rounded-lg bg-slate-900/80 border border-slate-800">
                <div>
                  <span className="text-xs text-slate-400 block">Valor Original</span>
                  <span className="text-base font-semibold text-slate-300">
                    R$ {selectedDetail.originalAmount.toFixed(2)}
                  </span>
                </div>
                <div>
                  <span className="text-xs text-slate-400 block">Já Pago</span>
                  <span className="text-base font-semibold text-emerald-400">
                    R$ {selectedDetail.paidAmount.toFixed(2)}
                  </span>
                </div>
                <div>
                  <span className="text-xs text-slate-400 block">Saldo Restante</span>
                  <span className="text-lg font-bold text-amber-400">
                    R$ {selectedDetail.remainingAmount.toFixed(2)}
                  </span>
                </div>
              </div>

              {/* Immutable Payments History */}
              <div className="space-y-3">
                <div className="flex items-center justify-between">
                  <h4 className="font-semibold text-slate-300 flex items-center gap-2">
                    <FileText className="w-4 h-4 text-amber-400" /> Histórico de Pagamentos (Imutável)
                  </h4>
                  {selectedDetail.payments.length > 0 && selectedDetail.status !== "CANCELED" && (
                    <Button
                      size="sm"
                      variant="outline"
                      className="border-rose-800 text-rose-400 hover:bg-rose-950/50 h-7 text-xs"
                      onClick={() => setOpenReversalModal(true)}
                    >
                      <RotateCcw className="w-3 h-3 mr-1" /> Estornar Último Pagamento
                    </Button>
                  )}
                </div>

                {selectedDetail.payments.length === 0 ? (
                  <div className="p-4 rounded-lg bg-slate-900 border border-slate-850 text-slate-400 text-center text-xs">
                    Nenhum pagamento efetuado até o momento.
                  </div>
                ) : (
                  <div className="space-y-2">
                    {selectedDetail.payments.map(p => (
                      <div key={p.id} className="p-3 rounded-lg bg-slate-900 border border-slate-850 flex items-center justify-between">
                        <div>
                          <div className="font-semibold text-emerald-400">
                            Pagamento via {p.paymentMethod.toUpperCase()} — R$ {p.amount.toFixed(2)}
                          </div>
                          <div className="text-xs text-slate-400 mt-0.5">
                            Data: {new Date(p.paidAt).toLocaleString("pt-BR")} | Juros: R$ {p.interestAmount.toFixed(2)} | Desconto: R$ {p.discountAmount.toFixed(2)}
                          </div>
                          {p.notes && <div className="text-xs text-slate-500 mt-0.5">Obs: {p.notes}</div>}
                        </div>
                        <Badge className="bg-emerald-950 text-emerald-300 border-emerald-800 text-xs">Pago / Baixado</Badge>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Reversals History */}
              {selectedDetail.reversals && selectedDetail.reversals.length > 0 && (
                <div className="space-y-2">
                  <h4 className="font-semibold text-rose-400 flex items-center gap-2">
                    <RotateCcw className="w-4 h-4 text-rose-400" /> Histórico de Estornos / Reversões
                  </h4>
                  <div className="space-y-2">
                    {selectedDetail.reversals.map(rv => (
                      <div key={rv.id} className="p-3 rounded-lg bg-rose-950/30 border border-rose-900/50 flex items-center justify-between">
                        <div>
                          <div className="font-semibold text-rose-400">
                            Estorno de R$ {rv.revertedAmount.toFixed(2)}
                          </div>
                          <div className="text-xs text-slate-400 mt-0.5">
                            Data: {new Date(rv.revertedAt).toLocaleString("pt-BR")} | Motivo: {rv.reason}
                          </div>
                        </div>
                        <Badge className="bg-rose-950 text-rose-300 border-rose-800 text-xs">Estornado</Badge>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          ) : null}

          <DialogFooter className="gap-2 sm:gap-0">
            {selectedDetail && selectedDetail.status !== "PAID" && selectedDetail.status !== "CANCELED" && (
              <>
                <Button
                  variant="destructive"
                  size="sm"
                  onClick={() => handleCancelPayable(selectedDetail.id)}
                >
                  <Ban className="w-4 h-4 mr-1" /> Cancelar Obrigação
                </Button>

                <Button
                  className="bg-amber-600 hover:bg-amber-500 text-white"
                  size="sm"
                  onClick={() => handlePreparePay(selectedDetail)}
                >
                  Efetuar Pagamento
                </Button>
              </>
            )}
            <Button variant="outline" onClick={() => setOpenDetail(false)}>Fechar</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Pay Modal (2 Steps with Cash Account Selection) */}
      <Dialog open={openPayModal} onOpenChange={setOpenPayModal}>
        <DialogContent className="max-w-lg bg-slate-950 border-slate-800 text-white">
          <DialogHeader>
            <DialogTitle className="text-amber-400 font-bold flex items-center gap-2">
              <DollarSign className="w-5 h-5 text-amber-400" />
              Pagamento da Conta {selectedDetail?.payableNumber} ({payStep === 1 ? "Etapa 1: Valores" : "Etapa 2: Origem do Recurso"})
            </DialogTitle>
            <DialogDescription className="text-slate-400">
              {payStep === 1 ? "Simulação de valores, juros, multa e desconto" : "Selecione a conta bancária/caixa de saída e confirme o pagamento"}
            </DialogDescription>
          </DialogHeader>

          {payStep === 1 ? (
            <div className="space-y-4 py-2 text-sm">
              <div className="p-3 rounded bg-slate-900 border border-slate-800 flex justify-between items-center">
                <span className="text-slate-400">Saldo Atual da Obrigação:</span>
                <span className="font-bold text-white text-base">R$ {origVal.toFixed(2)}</span>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs text-slate-300 font-medium mb-1 block">Valor a Pagar (R$)</label>
                  <Input
                    type="number"
                    step="0.01"
                    value={payAmountInput}
                    onChange={e => setPayAmountInput(e.target.value)}
                    className="bg-slate-900 border-slate-800 text-amber-400 font-bold"
                  />
                </div>

                <div>
                  <label className="text-xs text-slate-300 font-medium mb-1 block">Desconto (R$)</label>
                  <Input
                    type="number"
                    step="0.01"
                    value={payDiscountInput}
                    onChange={e => setPayDiscountInput(e.target.value)}
                    className="bg-slate-900 border-slate-800 text-slate-200"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs text-slate-300 font-medium mb-1 block">Juros (R$)</label>
                  <Input
                    type="number"
                    step="0.01"
                    value={payInterestInput}
                    onChange={e => setPayInterestInput(e.target.value)}
                    className="bg-slate-900 border-slate-800 text-slate-200"
                  />
                </div>

                <div>
                  <label className="text-xs text-slate-300 font-medium mb-1 block">Multa (R$)</label>
                  <Input
                    type="number"
                    step="0.01"
                    value={payPenaltyInput}
                    onChange={e => setPayPenaltyInput(e.target.value)}
                    className="bg-slate-900 border-slate-800 text-slate-200"
                  />
                </div>
              </div>

              {/* Preview Result Card */}
              <div className="p-4 rounded-lg bg-amber-950/30 border border-amber-900/50 space-y-1">
                <div className="flex justify-between text-xs text-slate-400">
                  <span>Valor Líquido Baixado:</span>
                  <span className="font-semibold text-amber-400">R$ {effPay.toFixed(2)}</span>
                </div>
                <div className="flex justify-between text-sm text-slate-200 font-bold pt-1 border-t border-amber-900/30">
                  <span>Saldo Resultante Após Baixa:</span>
                  <span className={resultingBalance === 0 ? "text-emerald-400" : "text-amber-400"}>
                    R$ {resultingBalance.toFixed(2)} {resultingBalance === 0 ? "(QUITADO)" : "(PARCIAL)"}
                  </span>
                </div>
              </div>
            </div>
          ) : (
            <div className="space-y-4 py-2 text-sm">
              <div className="p-3 rounded bg-slate-900 border border-slate-800 space-y-1">
                <div className="text-xs text-slate-400">Fornecedor: <span className="font-semibold text-slate-200">{selectedDetail?.supplierName || "Fornecedor Não Informado"}</span></div>
                <div className="text-xs text-slate-400">Valor de Saída: <span className="font-bold text-amber-400">R$ {effPay.toFixed(2)}</span></div>
                <div className="text-xs text-slate-400">Novo Saldo Devedor: <span className="font-semibold text-slate-200">R$ {resultingBalance.toFixed(2)}</span></div>
              </div>

              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Conta / Caixa de Saída dos Recursos</label>
                <Select value={payAccountSelect} onValueChange={setPayAccountSelect}>
                  <SelectTrigger className="bg-slate-900 border-slate-800">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="caixa_operacional">Caixa Operacional da Loja</SelectItem>
                    <SelectItem value="banco_bradesco">Banco Bradesco (Conta Principal)</SelectItem>
                    <SelectItem value="banco_sicredi">Banco Sicredi (Conta Corrente)</SelectItem>
                    <SelectItem value="banco_itau">Banco Itaú (Conta Pagamentos)</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Meio de Pagamento</label>
                <Select value={payMethodSelect} onValueChange={setPayMethodSelect}>
                  <SelectTrigger className="bg-slate-900 border-slate-800">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="pix">PIX</SelectItem>
                    <SelectItem value="transferencia">TED / Transferência Bancária</SelectItem>
                    <SelectItem value="boleto">Boleto Bancário</SelectItem>
                    <SelectItem value="dinheiro">Dinheiro Físico</SelectItem>
                    <SelectItem value="cartao_corporativo">Cartão Corporativo</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Observações / Comprovante (Opcional)</label>
                <Input
                  placeholder="Ex: Pagamento autorizado via lote bancário"
                  value={payNotesInput}
                  onChange={e => setPayNotesInput(e.target.value)}
                  className="bg-slate-900 border-slate-800"
                />
              </div>
            </div>
          )}

          <DialogFooter className="gap-2">
            {payStep === 1 ? (
              <>
                <Button variant="outline" onClick={() => setOpenPayModal(false)}>Cancelar</Button>
                <Button className="bg-amber-600 hover:bg-amber-500 text-white" onClick={() => setPayStep(2)}>
                  Avançar <ChevronRight className="w-4 h-4 ml-1" />
                </Button>
              </>
            ) : (
              <>
                <Button variant="outline" onClick={() => setPayStep(1)}>Voltar</Button>
                <Button
                  className="bg-amber-600 hover:bg-amber-500 text-white"
                  disabled={submittingPay}
                  onClick={handleConfirmPay}
                >
                  {submittingPay ? "Processando Pagamento..." : "Confirmar Pagamento Final"}
                </Button>
              </>
            )}
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Reversal / Estorno Modal */}
      <Dialog open={openReversalModal} onOpenChange={setOpenReversalModal}>
        <DialogContent className="max-w-md bg-slate-950 border-slate-800 text-white">
          <DialogHeader>
            <DialogTitle className="text-rose-400 font-bold flex items-center gap-2">
              <RotateCcw className="w-5 h-5 text-rose-400" />
              Estorno do Último Pagamento
            </DialogTitle>
            <DialogDescription className="text-slate-400">
              Esta ação registrará um estorno imutável e reverterá o movimento de saída do caixa/banco
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-2 text-sm">
            <div className="p-3 rounded bg-rose-950/30 border border-rose-900/50 text-xs text-rose-200">
              O estorno preserva o histórico de auditoria e recalcula o saldo da conta a pagar automaticamente.
            </div>

            <div>
              <label className="text-xs text-slate-300 font-medium mb-1 block">Motivo do Estorno (Obrigatório)</label>
              <Input
                placeholder="Ex: Lançamento em conta bancária incorreta"
                value={reversalReasonInput}
                onChange={e => setReversalReasonInput(e.target.value)}
                className="bg-slate-900 border-slate-800"
              />
            </div>
          </div>

          <DialogFooter className="gap-2">
            <Button variant="outline" onClick={() => setOpenReversalModal(false)}>Cancelar</Button>
            <Button
              className="bg-rose-600 hover:bg-rose-500 text-white"
              disabled={submittingReversal}
              onClick={handleConfirmReversal}
            >
              {submittingReversal ? "Estornando..." : "Confirmar Estorno"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Create Manual Modal */}
      <Dialog open={openCreateModal} onOpenChange={setOpenCreateModal}>
        <DialogContent className="max-w-md bg-slate-950 border-slate-800 text-white">
          <DialogHeader>
            <DialogTitle className="text-amber-400 font-bold">Nova Conta a Pagar Manual</DialogTitle>
            <DialogDescription className="text-slate-400">
              Lançamento manual de despesa / obrigação financeira
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-3 py-2 text-sm">
            <div>
              <label className="text-xs text-slate-300 font-medium mb-1 block">Descrição da Obrigação</label>
              <Input
                placeholder="Ex: Aluguel da Loja / Fornecimento de energia"
                value={newDesc}
                onChange={e => setNewDesc(e.target.value)}
                className="bg-slate-900 border-slate-800"
              />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Valor (R$)</label>
                <Input
                  type="number"
                  step="0.01"
                  placeholder="0.00"
                  value={newAmount}
                  onChange={e => setNewAmount(e.target.value)}
                  className="bg-slate-900 border-slate-800"
                />
              </div>

              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Data de Vencimento</label>
                <Input
                  type="date"
                  value={newDueDate}
                  onChange={e => setNewDueDate(e.target.value)}
                  className="bg-slate-900 border-slate-800"
                />
              </div>
            </div>

            <div>
              <label className="text-xs text-slate-300 font-medium mb-1 block">Fornecedor (Opcional)</label>
              <Select value={newSupplierId} onValueChange={setNewSupplierId}>
                <SelectTrigger className="bg-slate-900 border-slate-800">
                  <SelectValue placeholder="Selecione um fornecedor" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="null">Nenhum (Despesa Direta)</SelectItem>
                  {suppliers.map(s => (
                    <SelectItem key={s.id} value={s.id}>{s.name}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Tipo de Documento</label>
                <Select value={newDocumentType} onValueChange={setNewDocumentType}>
                  <SelectTrigger className="bg-slate-900 border-slate-800">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="NF-e">Nota Fiscal (NF-e)</SelectItem>
                    <SelectItem value="NFS-e">Nota de Serviço (NFS-e)</SelectItem>
                    <SelectItem value="Boleto">Boleto / Duplicata</SelectItem>
                    <SelectItem value="Recibo">Recibo / Fatura</SelectItem>
                    <SelectItem value="Contrato">Contrato / Despesa Fixa</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div>
                <label className="text-xs text-slate-300 font-medium mb-1 block">Nº Documento</label>
                <Input
                  placeholder="Ex: 000123"
                  value={newDocumentNumber}
                  onChange={e => setNewDocumentNumber(e.target.value)}
                  className="bg-slate-900 border-slate-800"
                />
              </div>
            </div>
          </div>

          <DialogFooter className="gap-2">
            <Button variant="outline" onClick={() => setOpenCreateModal(false)}>Cancelar</Button>
            <Button
              className="bg-amber-600 hover:bg-amber-500 text-white"
              disabled={submittingCreate}
              onClick={handleCreateManual}
            >
              {submittingCreate ? "Salvando..." : "Salvar Conta a Pagar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
