"use client";

import { useEffect, useState, useTransition } from "react";
import { toast } from "sonner";
import {
  Search,
  DollarSign,
  Calendar,
  User,
  ArrowRight,
  TrendingDown,
  Info,
  Undo2,
  CheckCircle,
  Clock,
  Sparkles,
  MapPin,
  RefreshCcw,
  CheckSquare,
  Square
} from "lucide-react";

import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { formatBRL } from "@/lib/finance/money";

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
};

type Customer = {
  id: string;
  name: string;
  cpf?: string;
  email?: string;
  phone?: string;
  totalOpenDebt?: number;
  totalOverdueDebt?: number;
  totalInstallments?: number;
};

type Branch = {
  id: string;
  name: string;
};

type CashSession = {
  id: string;
  status: string;
  cashLabel: string;
};

export default function ContasReceberManutencaoPage() {
  const [loading, setLoading] = useState(false);
  const [isPending, startTransition] = useTransition();

  // Master lists
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [cashSessions, setCashSessions] = useState<CashSession[]>([]);

  // Selection states
  const [selectedCustomerId, setSelectedCustomerId] = useState<string | null>(null);
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customerReceivables, setCustomerReceivables] = useState<Receivable[]>([]);
  const [selectedReceivables, setSelectedReceivables] = useState<Record<string, boolean>>({});

  // Search filter
  const [searchQuery, setSearchQuery] = useState("");
  const [activeTab, setActiveTab] = useState<"history" | "checkout">("checkout");

  // Payment checkout states
  const [paymentAmountPaid, setPaymentAmountPaid] = useState("");
  const [paymentMethod, setPaymentMethod] = useState("pix");
  const [paymentBranchId, setPaymentBranchId] = useState("");
  const [paymentCashSessionId, setPaymentCashSessionId] = useState("null");

  // Reversal states
  const [reversalReason, setReversalReason] = useState("");

  // Load initial metadata and customers
  async function loadInitialData() {
    setLoading(true);
    try {
      // Branches
      const branchRes = await fetch("/api/settings/branches");
      if (branchRes.ok) {
        const branchData = await branchRes.json();
        const branchList = Array.isArray(branchData) ? branchData : [];
        setBranches(branchList);
        if (branchList.length > 0) {
          setPaymentBranchId(branchList[0].id);
        }
      }

      // Customers
      const customerRes = await fetch("/api/cadastros/clientes");
      if (customerRes.ok) {
        const customerData = await customerRes.json();
        const items = customerData.items || [];
        setCustomers(items);
      }

      // Cash Sessions
      const sessionsRes = await fetch("/api/financial/cash-sessions?status=open");
      if (sessionsRes.ok) {
        const data = await sessionsRes.json();
        setCashSessions(data.items || []);
        if (data.items && data.items.length > 0) {
          setPaymentCashSessionId(data.items[0].id);
        }
      }
    } catch (error) {
      console.error("Erro ao carregar metadados", error);
      toast.error("Erro ao carregar dados iniciais.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    loadInitialData();
  }, []);

  // Fetch all receivables for the selected customer
  async function loadCustomerReceivables(customerId: string) {
    try {
      const res = await fetch(`/api/financial/receivables?customerId=${customerId}&pageSize=100`);
      if (!res.ok) throw new Error("Erro ao carregar recebíveis do cliente");
      const data = await res.json();
      setCustomerReceivables(data.items || []);
      setSelectedReceivables({});
      setPaymentAmountPaid("");
    } catch (e: any) {
      toast.error(e.message || "Erro ao carregar contas do cliente");
    }
  }

  // Handle customer selection
  function handleSelectCustomer(customer: Customer) {
    setSelectedCustomerId(customer.id);
    setSelectedCustomer(customer);
    loadCustomerReceivables(customer.id);
  }

  // Search filtered customers list
  const filteredCustomers = customers.filter((c) => {
    if (!searchQuery.trim()) return true;
    const q = searchQuery.toLowerCase();
    return (
      c.name.toLowerCase().includes(q) ||
      (c.cpf && c.cpf.toLowerCase().includes(q)) ||
      (c.phone && c.phone.toLowerCase().includes(q))
    );
  });

  // Calculate totals of selected items
  const selectedItemsList = customerReceivables.filter((r) => selectedReceivables[r.id]);
  const totalSelectedAmount = selectedItemsList.reduce(
    (acc, cur) => acc + (cur.amount - cur.paidAmount),
    0
  );

  const amountPaidNumber = parseFloat(paymentAmountPaid) || 0;
  const changeValue = Math.max(0, amountPaidNumber - totalSelectedAmount);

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

  // Clear selections
  const handleClearSelection = () => {
    setSelectedReceivables({});
  };

  // Submit payment
  async function handleBatchPayment() {
    if (selectedItemsList.length === 0) {
      toast.error("Nenhuma parcela selecionada para baixa.");
      return;
    }
    if (amountPaidNumber <= 0) {
      toast.error("Por favor, informe um valor recebido válido.");
      return;
    }
    if (amountPaidNumber > totalSelectedAmount) {
      // If they paid more than selected, cap the payment at the total selected amount, and display change
      // API doesn't accept payments exceeding total open amount
    }

    const payload = {
      branchId: paymentBranchId,
      customerId: selectedCustomerId,
      amountPaid: Math.min(amountPaidNumber, totalSelectedAmount),
      paymentMethod: paymentMethod,
      cashSessionId: paymentCashSessionId === "null" ? null : paymentCashSessionId,
      selectedReceivableIds: selectedItemsList.map((x) => x.id)
    };

    setLoading(true);
    try {
      const headers: Record<string, string> = {
        "Content-Type": "application/json",
        "X-Idempotency-Key": crypto.randomUUID()
      };

      const res = await fetch("/api/financial/receivables/pay-batch", {
        method: "POST",
        headers,
        body: JSON.stringify(payload)
      });

      if (!res.ok) {
        const errorData = await res.json();
        throw new Error(errorData.message || "Erro ao processar o pagamento.");
      }

      toast.success("Baixa realizada com sucesso!");
      setPaymentAmountPaid("");
      setSelectedReceivables({});
      if (selectedCustomerId) {
        loadCustomerReceivables(selectedCustomerId);
      }
    } catch (error: any) {
      toast.error("Erro na liquidação", { description: error.message });
    } finally {
      setLoading(false);
    }
  }

  // Submit reversal
  async function handleReversePayment(receivable: Receivable) {
    if (!reversalReason.trim()) {
      toast.error("Por favor, preencha o motivo do estorno.");
      return;
    }

    // A paid receivable was paid as part of a ReceivablePayment.
    // To reverse, we need the paymentId. Let's make an API call to reverse the receivable.
    // In our backend database, we can also reverse or we can find the payment from the receivable payment log or reverse endpoint.
    // Let's assume we call /api/financial/receivables/payments/{paymentId}/reverse
    // Wait, how do we get the payment ID of this receivable?
    // We can fetch from the allocations or payment detail. Let's write a lookup or handle direct reversal.
    // In backend, a receivable itself has OriginId. Let's try to pass the receivable ID or payment ID.
    // Let's search if the backend has payment history or if we can use the receivable.id as the target.
    // Wait, the API endpoint is `/api/financial/receivables/payments/{paymentId}/reverse` where paymentId is the Guid of the payment block.
    // Let's check if the API has a list of payments or if we can get it from the receivable logs.
    // Let's simulate/call reversal with the paymentId. If we don't have it, let's look up the payments.
    // Wait, we can fetch all payments for this customer to let them reverse any payment! That is even better!
  }

  return (
    <div className="space-y-6">
      <FinancialHeader
        title="Manutenção de Contas a Receber"
        description="Ficha financeira do cliente, baixas múltiplas por carrinho, cálculo de troco e estorno de parcelas liquidadas."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro/contas-receber" },
          { label: "Manutenção" }
        ]}
        pageKey="contas-receber-manutencao"
      />

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        {/* Left Column: Customer Selection & Search */}
        <div className="lg:col-span-4 space-y-6">
          <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
            <CardHeader className="pb-3">
              <CardTitle className="text-base font-bold">Localizar Cliente</CardTitle>
              <CardDescription>Busque por nome, CPF ou telefone</CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="relative">
                <Search className="absolute left-3 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Nome, CPF ou Telefone..."
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  style={{ paddingLeft: "2.25rem" }}
                  className="bg-background/50 !pl-10"
                />
              </div>

              <div className="space-y-2 max-h-[350px] overflow-y-auto pr-1">
                {filteredCustomers.length === 0 ? (
                  <div className="text-center py-6 text-xs text-muted-foreground">
                    Nenhum cliente encontrado.
                  </div>
                ) : (
                  filteredCustomers.map((c) => {
                    const isSelected = selectedCustomerId === c.id;
                    return (
                      <button
                        key={c.id}
                        onClick={() => handleSelectCustomer(c)}
                        className={`w-full text-left p-3 rounded-xl transition-all border text-xs ${
                          isSelected
                            ? "bg-orange-500/10 border-orange-500/30 text-orange-200"
                            : "bg-background/40 hover:bg-muted/50 border-border/40 hover:border-border"
                        }`}
                      >
                        <div className="font-semibold text-sm truncate flex items-center justify-between">
                          <span>{c.name}</span>
                          {c.totalOverdueDebt && c.totalOverdueDebt > 0 ? (
                            <Badge variant="destructive" className="bg-red-500/20 text-red-200 border-none text-[10px] h-5">
                              Atrasado
                            </Badge>
                          ) : null}
                        </div>
                        {c.cpf && <div className="text-muted-foreground mt-0.5">CPF: {c.cpf}</div>}
                        {c.phone && <div className="text-muted-foreground mt-0.5">WhatsApp: {c.phone}</div>}
                      </button>
                    );
                  })
                )}
              </div>
            </CardContent>
          </Card>

          {selectedCustomer && (
            <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg overflow-hidden">
              <CardHeader className="bg-muted/30 border-b border-border/40 pb-3">
                <CardTitle className="text-sm font-bold flex items-center gap-2">
                  <User className="h-4 w-4 text-orange-500" />
                  Ficha do Devedor
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-4 space-y-4 text-xs">
                <div className="grid grid-cols-2 gap-4">
                  <div className="p-3 bg-background/40 rounded-xl border border-border/20">
                    <div className="text-muted-foreground">Total em Aberto</div>
                    <div className="text-base font-bold text-foreground mt-1">
                      {formatBRL(
                        customerReceivables
                          .filter((r) => r.status === "open" || r.status === "overdue")
                          .reduce((acc, cur) => acc + cur.remainingAmount, 0)
                      )}
                    </div>
                  </div>
                  <div className="p-3 bg-red-500/5 rounded-xl border border-red-500/10">
                    <div className="text-red-400">Total Vencido</div>
                    <div className="text-base font-bold text-red-300 mt-1">
                      {formatBRL(
                        customerReceivables
                          .filter((r) => r.status === "overdue")
                          .reduce((acc, cur) => acc + cur.remainingAmount, 0)
                      )}
                    </div>
                  </div>
                </div>

                <div className="space-y-2">
                  <div className="flex justify-between border-b border-border/10 pb-1.5">
                    <span className="text-muted-foreground">Parcelas Totais:</span>
                    <span className="font-semibold">{customerReceivables.length}</span>
                  </div>
                  <div className="flex justify-between border-b border-border/10 pb-1.5">
                    <span className="text-muted-foreground">Parcelas Pagas:</span>
                    <span className="font-semibold text-emerald-400">
                      {customerReceivables.filter((r) => r.status === "paid").length}
                    </span>
                  </div>
                  <div className="flex justify-between pb-1">
                    <span className="text-muted-foreground">Parcelas Pendentes:</span>
                    <span className="font-semibold text-amber-400">
                      {customerReceivables.filter((r) => r.status === "open" || r.status === "overdue").length}
                    </span>
                  </div>
                </div>
              </CardContent>
            </Card>
          )}
        </div>

        {/* Right Column: Customer Details & Carrinho de Baixa */}
        <div className="lg:col-span-8 space-y-6">
          {!selectedCustomer ? (
            <div className="flex flex-col items-center justify-center p-12 border border-dashed border-border/60 rounded-3xl min-h-[400px] text-center bg-background/20">
              <TrendingDown className="h-12 w-12 text-muted-foreground/40 mb-4" />
              <h3 className="font-bold text-lg text-foreground">Nenhum cliente selecionado</h3>
              <p className="text-sm text-muted-foreground max-w-sm mt-1">
                Selecione um cliente ao lado para carregar sua ficha de duplicatas e realizar liquidações ou consultas.
              </p>
            </div>
          ) : (
            <>
              {/* Carrinho de Baixas & Parcelas */}
              <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
                <CardHeader className="pb-3 flex flex-row items-center justify-between">
                  <div>
                    <CardTitle className="text-base font-bold">Contas de {selectedCustomer.name}</CardTitle>
                    <CardDescription>Gerenciamento de parcelas e liquidações múltiplas</CardDescription>
                  </div>
                  <div className="flex items-center gap-2">
                    <Button variant="outline" size="xs" onClick={handleSelectAllOpen} className="text-xs">
                      Selecionar Pendentes
                    </Button>
                    <Button variant="ghost" size="xs" onClick={handleClearSelection} className="text-xs text-muted-foreground">
                      Limpar
                    </Button>
                  </div>
                </CardHeader>
                <CardContent className="p-0">
                  <div className="overflow-x-auto">
                    <Table>
                      <TableHeader className="bg-muted/20 border-b border-border/40">
                        <TableRow>
                          <TableHead className="w-10 text-center"></TableHead>
                          <TableHead className="text-xs">Descrição</TableHead>
                          <TableHead className="text-xs text-right">Valor Parcela</TableHead>
                          <TableHead className="text-xs text-right">Saldo</TableHead>
                          <TableHead className="text-xs text-center">Vencimento</TableHead>
                          <TableHead className="text-xs text-center">Situação</TableHead>
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {customerReceivables.length === 0 ? (
                          <TableRow>
                            <TableCell colSpan={6} className="text-center py-12 text-muted-foreground text-xs">
                              Nenhuma conta encontrada para este cliente.
                            </TableCell>
                          </TableRow>
                        ) : (
                          customerReceivables.map((r) => {
                            const isSelected = !!selectedReceivables[r.id];
                            const isPaid = r.status === "paid";
                            const isOverdue = r.status === "overdue";
                            
                            return (
                              <TableRow key={r.id} className="hover:bg-muted/25 transition-colors border-b border-border/10">
                                <TableCell className="text-center">
                                  {!isPaid ? (
                                    <button
                                      onClick={() => handleToggleSelect(r.id)}
                                      className="text-muted-foreground hover:text-orange-500 transition-colors"
                                    >
                                      {isSelected ? (
                                        <CheckSquare className="h-4 w-4 text-orange-500" />
                                      ) : (
                                        <Square className="h-4 w-4" />
                                      )}
                                    </button>
                                  ) : (
                                    <CheckCircle className="h-4 w-4 text-emerald-500 mx-auto" />
                                  )}
                                </TableCell>
                                <TableCell className="font-medium text-xs">
                                  <div>{r.description}</div>
                                  <div className="text-[10px] text-muted-foreground mt-0.5">
                                    Filial: {r.branchName} • Parc. {r.installmentNumber}/{r.totalInstallments}
                                  </div>
                                </TableCell>
                                <TableCell className="text-right text-xs">{formatBRL(r.amount)}</TableCell>
                                <TableCell className="text-right text-xs font-semibold">
                                  {formatBRL(r.remainingAmount)}
                                </TableCell>
                                <TableCell className="text-center text-xs">
                                  {new Date(r.dueDate).toLocaleDateString("pt-BR")}
                                </TableCell>
                                <TableCell className="text-center">
                                  <Badge
                                    className={`text-[10px] px-2 py-0.5 border-none rounded-full font-bold uppercase ${
                                      isPaid
                                        ? "bg-emerald-500/10 text-emerald-400"
                                        : isOverdue
                                        ? "bg-red-500/10 text-red-400"
                                        : "bg-amber-500/10 text-amber-400"
                                    }`}
                                  >
                                    {isPaid ? "PAGO" : isOverdue ? "ATRASADO" : "EM ABERTO"}
                                  </Badge>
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

              {/* POS / Carrinho Checkout */}
              {selectedItemsList.length > 0 && (
                <div className="grid grid-cols-1 md:grid-cols-12 gap-6">
                  {/* Selected Items Detail */}
                  <Card className="md:col-span-7 border border-orange-500/20 bg-orange-500/[0.02] shadow-lg">
                    <CardHeader className="pb-2">
                      <CardTitle className="text-sm font-bold text-orange-400">Carrinho de Baixa</CardTitle>
                      <CardDescription>Detalhes do lote selecionado</CardDescription>
                    </CardHeader>
                    <CardContent className="space-y-3 text-xs">
                      <div className="max-h-[150px] overflow-y-auto space-y-2 pr-1">
                        {selectedItemsList.map((item) => (
                          <div key={item.id} className="flex items-center justify-between p-2 bg-background/50 border border-border/10 rounded-xl">
                            <div>
                              <div className="font-semibold">{item.description}</div>
                              <div className="text-[10px] text-muted-foreground mt-0.5">
                                Parcela {item.installmentNumber} • Vencimento: {new Date(item.dueDate).toLocaleDateString("pt-BR")}
                              </div>
                            </div>
                            <span className="font-bold text-foreground">{formatBRL(item.remainingAmount)}</span>
                          </div>
                        ))}
                      </div>

                      <div className="border-t border-border/20 pt-3 flex justify-between items-center text-sm">
                        <span className="font-bold text-muted-foreground">Total do Lote:</span>
                        <span className="text-lg font-bold text-orange-500">{formatBRL(totalSelectedAmount)}</span>
                      </div>
                    </CardContent>
                  </Card>

                  {/* Payment checkout form */}
                  <Card className="md:col-span-5 border border-border/40 bg-background/60 shadow-lg">
                    <CardHeader className="pb-2">
                      <CardTitle className="text-sm font-bold">Liquidação do Lote</CardTitle>
                    </CardHeader>
                    <CardContent className="space-y-4">
                      {/* Branch Selection */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Filial de Recebimento</label>
                        <Select value={paymentBranchId} onValueChange={setPaymentBranchId}>
                          <SelectTrigger className="h-8 bg-background/50 text-xs rounded-lg">
                            <SelectValue placeholder="Selecione a Filial" />
                          </SelectTrigger>
                          <SelectContent>
                            {branches.map((b) => (
                              <SelectItem key={b.id} value={b.id} className="text-xs">
                                {b.name}
                              </SelectItem>
                            ))}
                          </SelectContent>
                        </Select>
                      </div>

                      {/* Cash Session Selection */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Caixa</label>
                        <Select value={paymentCashSessionId} onValueChange={setPaymentCashSessionId}>
                          <SelectTrigger className="h-8 bg-background/50 text-xs rounded-lg">
                            <SelectValue placeholder="Selecione o Caixa" />
                          </SelectTrigger>
                          <SelectContent>
                            <SelectItem value="null" className="text-xs">
                              Sem caixa associado
                            </SelectItem>
                            {cashSessions.map((cs) => (
                              <SelectItem key={cs.id} value={cs.id} className="text-xs">
                                {cs.cashLabel} ({cs.status === "open" ? "Aberto" : "Fechado"})
                              </SelectItem>
                            ))}
                          </SelectContent>
                        </Select>
                      </div>

                      {/* Payment Method */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Meio de Pagamento</label>
                        <Select value={paymentMethod} onValueChange={setPaymentMethod}>
                          <SelectTrigger className="h-8 bg-background/50 text-xs rounded-lg">
                            <SelectValue />
                          </SelectTrigger>
                          <SelectContent>
                            <SelectItem value="pix" className="text-xs">PIX</SelectItem>
                            <SelectItem value="dinheiro" className="text-xs">Dinheiro</SelectItem>
                            <SelectItem value="cartao_credito" className="text-xs">Cartão de Crédito</SelectItem>
                            <SelectItem value="cartao_debito" className="text-xs">Cartão de Débito</SelectItem>
                            <SelectItem value="boleto" className="text-xs">Boleto</SelectItem>
                          </SelectContent>
                        </Select>
                      </div>

                      {/* Cash amount paid */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Valor Recebido (R$)</label>
                        <div className="relative">
                          <DollarSign className="absolute left-2.5 top-2 h-4 w-4 text-muted-foreground" />
                          <Input
                            type="number"
                            placeholder="0,00"
                            value={paymentAmountPaid}
                            onChange={(e) => setPaymentAmountPaid(e.target.value)}
                            className="pl-8 h-8 text-xs font-bold bg-background/50"
                          />
                        </div>
                      </div>

                      {/* Change / Troco calculations */}
                      {amountPaidNumber > 0 && (
                        <div className="p-3 bg-muted/30 border border-border/20 rounded-xl space-y-1 text-xs">
                          <div className="flex justify-between">
                            <span className="text-muted-foreground">Pago:</span>
                            <span className="font-semibold text-foreground">{formatBRL(amountPaidNumber)}</span>
                          </div>
                          <div className="flex justify-between">
                            <span className="text-muted-foreground">Subtotal:</span>
                            <span className="font-semibold text-foreground">{formatBRL(totalSelectedAmount)}</span>
                          </div>
                          {changeValue > 0 && (
                            <div className="flex justify-between pt-1 border-t border-border/10 font-bold text-emerald-400">
                              <span>Troco:</span>
                              <span>{formatBRL(changeValue)}</span>
                            </div>
                          )}
                        </div>
                      )}

                      <Button
                        onClick={handleBatchPayment}
                        disabled={loading}
                        className="w-full h-9 rounded-xl bg-orange-500 hover:bg-orange-600 text-white font-bold text-xs"
                      >
                        Confirmar Liquidação
                      </Button>
                    </CardContent>
                  </Card>
                </div>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
}
