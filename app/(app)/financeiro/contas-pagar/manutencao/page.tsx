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
};

type Supplier = {
  id: string;
  name: string;
  cnpj?: string;
  email?: string;
  phone?: string;
};

type Branch = {
  id: string;
  name: string;
};

export default function ContasPagarManutencaoPage() {
  const [loading, setLoading] = useState(false);
  const [isPending, startTransition] = useTransition();

  // Master lists
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [branches, setBranches] = useState<Branch[]>([]);

  // Selection states
  const [selectedSupplierId, setSelectedSupplierId] = useState<string | null>(null);
  const [selectedSupplier, setSelectedSupplier] = useState<Supplier | null>(null);
  const [supplierPayables, setSupplierPayables] = useState<Payable[]>([]);
  const [selectedPayables, setSelectedPayables] = useState<Record<string, boolean>>({});

  // Search filter
  const [searchQuery, setSearchQuery] = useState("");

  // Payment checkout states
  const [payDate, setPayDate] = useState("");
  const [paymentAmountPaid, setPaymentAmountPaid] = useState("");

  // Load initial metadata and suppliers
  async function loadInitialData() {
    setLoading(true);
    try {
      // Branches
      const branchRes = await fetch("/api/settings/branches");
      if (branchRes.ok) {
        const branchData = await branchRes.json();
        setBranches(Array.isArray(branchData) ? branchData : []);
      }

      // Suppliers
      const supplierRes = await fetch("/api/financial/suppliers");
      if (supplierRes.ok) {
        const supplierData = await supplierRes.json();
        setSuppliers(supplierData.items || []);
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

  // Fetch all payables for the selected supplier
  async function loadSupplierPayables(supplierId: string) {
    try {
      const res = await fetch(`/api/financial/payables?supplierId=${supplierId}&pageSize=100`);
      if (!res.ok) throw new Error("Erro ao carregar contas a pagar do fornecedor");
      const data = await res.json();
      setSupplierPayables(data.items || []);
      setSelectedPayables({});
      setPaymentAmountPaid("");
    } catch (e: any) {
      toast.error(e.message || "Erro ao carregar contas do fornecedor");
    }
  }

  // Handle supplier selection
  function handleSelectSupplier(supplier: Supplier) {
    setSelectedSupplierId(supplier.id);
    setSelectedSupplier(supplier);
    loadSupplierPayables(supplier.id);
  }

  // Search filtered suppliers list
  const filteredSuppliers = suppliers.filter((s) => {
    if (!searchQuery.trim()) return true;
    const q = searchQuery.toLowerCase();
    return (
      s.name.toLowerCase().includes(q) ||
      (s.cnpj && s.cnpj.toLowerCase().includes(q)) ||
      (s.phone && s.phone.toLowerCase().includes(q))
    );
  });

  // Calculate totals of selected items
  const selectedItemsList = supplierPayables.filter((r) => selectedPayables[r.id]);
  const totalSelectedAmount = selectedItemsList.reduce(
    (acc, cur) => acc + cur.amount,
    0
  );

  const amountPaidNumber = parseFloat(paymentAmountPaid) || 0;
  const changeValue = Math.max(0, amountPaidNumber - totalSelectedAmount);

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

  // Clear selections
  const handleClearSelection = () => {
    setSelectedPayables({});
  };

  // Submit batch payoff
  async function handleBatchPayment() {
    if (selectedItemsList.length === 0) {
      toast.error("Nenhuma conta selecionada para pagamento.");
      return;
    }

    setLoading(true);
    try {
      // Execute sequentially
      for (const payable of selectedItemsList) {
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
      if (selectedSupplierId) {
        loadSupplierPayables(selectedSupplierId);
      }
    } catch (error: any) {
      toast.error("Erro na liquidação", { description: error.message });
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="space-y-6">
      <FinancialHeader
        title="Manutenção de Contas a Pagar"
        description="Ficha financeira do fornecedor, controle de duplicatas de compras e liquidações em lote."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro/contas-pagar" },
          { label: "Manutenção" }
        ]}
        pageKey="contas-pagar-manutencao"
      />

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        {/* Left Column: Supplier Selection & Search */}
        <div className="lg:col-span-4 space-y-6">
          <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
            <CardHeader className="pb-3">
              <CardTitle className="text-base font-bold">Localizar Fornecedor</CardTitle>
              <CardDescription>Busque por nome ou CNPJ</CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="relative">
                <Search className="absolute left-3 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Nome ou CNPJ..."
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  style={{ paddingLeft: "2.25rem" }}
                  className="bg-background/50 !pl-10"
                />
              </div>

              <div className="space-y-2 max-h-[350px] overflow-y-auto pr-1">
                {filteredSuppliers.length === 0 ? (
                  <div className="text-center py-6 text-xs text-muted-foreground">
                    Nenhum fornecedor encontrado.
                  </div>
                ) : (
                  filteredSuppliers.map((s) => {
                    const isSelected = selectedSupplierId === s.id;
                    return (
                      <button
                        key={s.id}
                        onClick={() => handleSelectSupplier(s)}
                        className={`w-full text-left p-3 rounded-xl transition-all border text-xs ${
                          isSelected
                            ? "bg-orange-500/10 border-orange-500/30 text-orange-200"
                            : "bg-background/40 hover:bg-muted/50 border-border/40 hover:border-border"
                        }`}
                      >
                        <div className="font-semibold text-sm truncate flex items-center justify-between">
                          <span>{s.name}</span>
                        </div>
                        {s.cnpj && <div className="text-muted-foreground mt-0.5">CNPJ: {s.cnpj}</div>}
                        {s.phone && <div className="text-muted-foreground mt-0.5">Telefone: {s.phone}</div>}
                      </button>
                    );
                  })
                )}
              </div>
            </CardContent>
          </Card>

          {selectedSupplier && (
            <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg overflow-hidden">
              <CardHeader className="bg-muted/30 border-b border-border/40 pb-3">
                <CardTitle className="text-sm font-bold flex items-center gap-2">
                  <User className="h-4 w-4 text-orange-500" />
                  Ficha do Credor
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-4 space-y-4 text-xs">
                <div className="grid grid-cols-2 gap-4">
                  <div className="p-3 bg-background/40 rounded-xl border border-border/20">
                    <div className="text-muted-foreground">Total em Aberto</div>
                    <div className="text-base font-bold text-foreground mt-1">
                      {formatBRL(
                        supplierPayables
                          .filter((r) => r.status === "open" || r.status === "overdue")
                          .reduce((acc, cur) => acc + cur.amount, 0)
                      )}
                    </div>
                  </div>
                  <div className="p-3 bg-red-500/5 rounded-xl border border-red-500/10">
                    <div className="text-red-400">Total Vencido</div>
                    <div className="text-base font-bold text-red-300 mt-1">
                      {formatBRL(
                        supplierPayables
                          .filter((r) => r.status === "overdue")
                          .reduce((acc, cur) => acc + cur.amount, 0)
                      )}
                    </div>
                  </div>
                </div>

                <div className="space-y-2">
                  <div className="flex justify-between border-b border-border/10 pb-1.5">
                    <span className="text-muted-foreground">Duplicatas Totais:</span>
                    <span className="font-semibold">{supplierPayables.length}</span>
                  </div>
                  <div className="flex justify-between border-b border-border/10 pb-1.5">
                    <span className="text-muted-foreground">Duplicatas Pagas:</span>
                    <span className="font-semibold text-emerald-400">
                      {supplierPayables.filter((r) => r.status === "paid").length}
                    </span>
                  </div>
                  <div className="flex justify-between pb-1">
                    <span className="text-muted-foreground">Duplicatas Pendentes:</span>
                    <span className="font-semibold text-amber-400">
                      {supplierPayables.filter((r) => r.status === "open" || r.status === "overdue").length}
                    </span>
                  </div>
                </div>
              </CardContent>
            </Card>
          )}
        </div>

        {/* Right Column: Supplier Details & Carrinho de Baixa */}
        <div className="lg:col-span-8 space-y-6">
          {!selectedSupplier ? (
            <div className="flex flex-col items-center justify-center p-12 border border-dashed border-border/60 rounded-3xl min-h-[400px] text-center bg-background/20">
              <TrendingDown className="h-12 w-12 text-muted-foreground/40 mb-4" />
              <h3 className="font-bold text-lg text-foreground">Nenhum fornecedor selecionado</h3>
              <p className="text-sm text-muted-foreground max-w-sm mt-1">
                Selecione um fornecedor ao lado para carregar sua ficha de duplicatas e realizar liquidações ou consultas.
              </p>
            </div>
          ) : (
            <>
              {/* Carrinho de Baixas & Parcelas */}
              <Card className="border border-border/40 dark:border-white/[0.04] bg-background/50 backdrop-blur-md shadow-lg">
                <CardHeader className="pb-3 flex flex-row items-center justify-between">
                  <div>
                    <CardTitle className="text-base font-bold">Contas de {selectedSupplier.name}</CardTitle>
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
                          <TableHead className="text-xs text-right">Valor Duplicata</TableHead>
                          <TableHead className="text-xs text-center">Vencimento</TableHead>
                          <TableHead className="text-xs text-center">Situação</TableHead>
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {supplierPayables.length === 0 ? (
                          <TableRow>
                            <TableCell colSpan={5} className="text-center py-12 text-muted-foreground text-xs">
                              Nenhuma conta encontrada para este fornecedor.
                            </TableCell>
                          </TableRow>
                        ) : (
                          supplierPayables.map((r) => {
                            const isSelected = !!selectedPayables[r.id];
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
                                    Filial: {r.branchName} • Origem: {r.source}
                                  </div>
                                </TableCell>
                                <TableCell className="text-right text-xs font-semibold">
                                  {formatBRL(r.amount)}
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
                      <CardTitle className="text-sm font-bold text-orange-400">Carrinho de Pagamento</CardTitle>
                      <CardDescription>Detalhes do lote selecionado</CardDescription>
                    </CardHeader>
                    <CardContent className="space-y-3 text-xs">
                      <div className="max-h-[150px] overflow-y-auto space-y-2 pr-1">
                        {selectedItemsList.map((item) => (
                          <div key={item.id} className="flex items-center justify-between p-2 bg-background/50 border border-border/10 rounded-xl">
                            <div>
                              <div className="font-semibold">{item.description}</div>
                              <div className="text-[10px] text-muted-foreground mt-0.5">
                                Vencimento: {new Date(item.dueDate).toLocaleDateString("pt-BR")}
                              </div>
                            </div>
                            <span className="font-bold text-foreground">{formatBRL(item.amount)}</span>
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
                      <CardTitle className="text-sm font-bold">Liquidação de Contas</CardTitle>
                    </CardHeader>
                    <CardContent className="space-y-4">
                      {/* Payment Date */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Data do Pagamento</label>
                        <div className="relative">
                          <Calendar className="absolute left-2.5 top-2 h-4 w-4 text-muted-foreground" />
                          <Input
                            type="date"
                            value={payDate}
                            onChange={(e) => setPayDate(e.target.value)}
                            className="pl-8 h-8 text-xs bg-background/50"
                          />
                        </div>
                      </div>

                      {/* Cash amount paid */}
                      <div className="space-y-1.5">
                        <label className="text-[10px] font-bold text-muted-foreground uppercase">Valor a Pagar (R$)</label>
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

                      {/* Calculations */}
                      {amountPaidNumber > 0 && (
                        <div className="p-3 bg-muted/30 border border-border/20 rounded-xl space-y-1 text-xs">
                          <div className="flex justify-between">
                            <span className="text-muted-foreground">Subtotal Lote:</span>
                            <span className="font-semibold text-foreground">{formatBRL(totalSelectedAmount)}</span>
                          </div>
                          <div className="flex justify-between">
                            <span className="text-muted-foreground">Valor Informado:</span>
                            <span className="font-semibold text-foreground">{formatBRL(amountPaidNumber)}</span>
                          </div>
                          {changeValue > 0 && (
                            <div className="flex justify-between pt-1 border-t border-border/10 font-bold text-emerald-400">
                              <span>Troco Estimado:</span>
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
                        Confirmar Baixa em Lote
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
