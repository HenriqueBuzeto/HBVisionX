"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import {
  Gift,
  DollarSign,
  CheckCircle2,
  ShieldCheck,
  Plus,
  Search,
  RefreshCw,
  AlertCircle,
  Clock,
  Ban,
  Receipt
} from "lucide-react";
import { toast } from "sonner";
import { useSecurity } from "@/components/providers/SecurityProvider";

interface GiftCardListItem {
  id: string;
  code: string;
  maskedCode: string;
  issuedBranchId: string;
  redeemScope: string;
  originalBalance: number;
  availableBalance: number;
  status: "ACTIVE" | "DEPLETED" | "EXPIRED" | "CANCELLED";
  validUntil?: string | null;
  buyerCustomerId?: string | null;
  buyerCustomerName?: string | null;
  beneficiaryCustomerId?: string | null;
  beneficiaryCustomerName?: string | null;
  message?: string | null;
  createdAt: string;
}

interface GiftCardTransactionItem {
  id: string;
  transactionType: string;
  amount: number;
  balanceAfter: number;
  saleId?: string | null;
  reason?: string | null;
  branchId?: string | null;
  createdAt: string;
}

interface GiftCardDetail {
  id: string;
  code: string;
  maskedCode: string;
  issuedBranchId: string;
  redeemScope: string;
  originalBalance: number;
  availableBalance: number;
  status: "ACTIVE" | "DEPLETED" | "EXPIRED" | "CANCELLED";
  validUntil?: string | null;
  buyerCustomerName?: string | null;
  beneficiaryCustomerName?: string | null;
  message?: string | null;
  version: number;
  createdAt: string;
  transactions: GiftCardTransactionItem[];
}

interface GiftCardSummary {
  activeGiftCardsCount: number;
  totalAvailableBalance: number;
  totalIssuedAmount: number;
  totalRedeemedAmount: number;
  blockedOrCancelledCount: number;
  totalRedemptionsCount: number;
  items: GiftCardListItem[];
}

export default function ValePresentePage() {
  const { user, branches } = useSecurity();
  const currentBranchId = user?.primaryBranchId || (branches && branches.length > 0 ? branches[0].id : "00000000-0000-0000-0000-000000000001");
  const [data, setData] = useState<GiftCardSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState<"ALL" | "ACTIVE" | "DEPLETED" | "CANCELLED">("ALL");

  // Detail & Extrato Dialog
  const [selectedCardId, setSelectedCardId] = useState<string | null>(null);
  const [cardDetail, setCardDetail] = useState<GiftCardDetail | null>(null);
  const [loadingDetail, setLoadingDetail] = useState(false);

  // New Gift Card Issue Dialog
  const [issueDialogOpen, setIssueDialogOpen] = useState(false);
  const [issueAmount, setIssueAmount] = useState("");
  const [issueScope, setIssueScope] = useState("TENANT");
  const [issueMessage, setIssueMessage] = useState("");
  const [issuing, setIssuing] = useState(false);

  // Cancel Dialog
  const [cancelDialogOpen, setCancelDialogOpen] = useState(false);
  const [cancelReason, setCancelReason] = useState("");
  const [cancelling, setCancelling] = useState(false);

  const loadGiftCards = async () => {
    setLoading(true);
    setError(null);
    try {
      const url = new URL("/api/comercial/vale-presente", window.location.origin);
      if (statusFilter !== "ALL") url.searchParams.set("status", statusFilter);
      if (searchTerm.trim()) url.searchParams.set("search", searchTerm.trim());

      const res = await fetch(url.toString());
      if (!res.ok) {
        const payload = await res.json().catch(() => null);
        throw new Error(payload?.message || `Erro HTTP ${res.status}`);
      }
      const json: GiftCardSummary = await res.json();
      setData(json);
    } catch (err: any) {
      setError(err?.message || "Falha ao carregar vales-presente.");
      toast.error("Erro ao carregar vales-presente", { description: err?.message });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadGiftCards();
  }, [statusFilter]);

  const openDetailDialog = async (cardId: string) => {
    setSelectedCardId(cardId);
    setLoadingDetail(true);
    setCardDetail(null);
    try {
      const res = await fetch(`/api/comercial/vale-presente/${cardId}`);
      if (res.ok) {
        const detail = await res.json();
        setCardDetail(detail);
      } else {
        toast.error("Falha ao obter extrato do vale-presente.");
      }
    } catch (err: any) {
      toast.error("Erro ao consultar detalhes", { description: err?.message });
    } finally {
      setLoadingDetail(false);
    }
  };

  const handleIssueGiftCard = async () => {
    const parsedAmount = parseFloat(issueAmount.replace(",", "."));
    if (isNaN(parsedAmount) || parsedAmount <= 0) {
      toast.error("Informe um valor monetário válido maior que zero.");
      return;
    }

    setIssuing(true);
    try {
      const res = await fetch("/api/comercial/vale-presente", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Idempotency-Key": crypto.randomUUID(),
        },
        body: JSON.stringify({
          amount: parsedAmount,
          redeemScope: issueScope,
          issuedBranchId: currentBranchId,
          message: issueMessage.trim() || null,
        }),
      });

      if (!res.ok) {
        const payload = await res.json().catch(() => null);
        throw new Error(payload?.message || "Falha ao emitir vale-presente.");
      }

      toast.success("Vale-presente emitido com sucesso!");
      setIssueDialogOpen(false);
      setIssueAmount("");
      setIssueMessage("");
      loadGiftCards();
    } catch (err: any) {
      toast.error("Falha na emissão", { description: err?.message });
    } finally {
      setIssuing(false);
    }
  };

  const handleCancelGiftCard = async () => {
    if (!selectedCardId) return;

    setCancelling(true);
    try {
      const res = await fetch(`/api/comercial/vale-presente/${selectedCardId}/cancelar`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Idempotency-Key": crypto.randomUUID(),
        },
        body: JSON.stringify({
          reason: cancelReason.trim() || "Cancelamento manual solicitado pelo operador",
        }),
      });

      if (!res.ok) {
        const payload = await res.json().catch(() => null);
        throw new Error(payload?.message || "Falha ao cancelar vale-presente.");
      }

      toast.success("Vale-presente cancelado com sucesso.");
      setCancelDialogOpen(false);
      setCancelReason("");
      setSelectedCardId(null);
      loadGiftCards();
    } catch (err: any) {
      toast.error("Falha ao cancelar", { description: err?.message });
    } finally {
      setCancelling(false);
    }
  };

  const giftCards = data?.items || [];
  const filteredCards = giftCards.filter((g) => {
    const matchesSearch =
      g.maskedCode.toLowerCase().includes(searchTerm.toLowerCase()) ||
      g.code.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (g.buyerCustomerName && g.buyerCustomerName.toLowerCase().includes(searchTerm.toLowerCase())) ||
      (g.beneficiaryCustomerName && g.beneficiaryCustomerName.toLowerCase().includes(searchTerm.toLowerCase()));

    return matchesSearch;
  });

  const totalInCirculation = data?.totalAvailableBalance ?? 0;
  const activeCount = data?.activeGiftCardsCount ?? 0;
  const totalIssued = data?.totalIssuedAmount ?? 0;
  const totalRedemptions = data?.totalRedemptionsCount ?? 0;

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      {/* Header */}
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Vale Presente" }
            ]}
          />
          <PageTitle title="Gestão de Vales-Presente & Créditos Comerciais" />
          <p className="text-sm text-muted-foreground mt-1">
            Razão transacional de emissão, amortização atômica em vendas no PDV, idempotência e controle concorrente.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={loadGiftCards}
            disabled={loading}
            className="flex items-center gap-1.5"
          >
            <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            Atualizar
          </Button>
          <Button className="flex items-center gap-2" onClick={() => setIssueDialogOpen(true)}>
            <Plus className="h-4 w-4" /> Emitir Vale-Presente
          </Button>
        </div>
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive flex items-center justify-between">
          <div className="flex items-center gap-2">
            <AlertCircle className="h-4 w-4" />
            <span>{error}</span>
          </div>
          <Button variant="outline" size="sm" onClick={loadGiftCards}>
            Tentar novamente
          </Button>
        </div>
      )}

      {/* KPIs Reais e Auditados */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Vales em Circulação</CardTitle>
            <Gift className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">
              {loading ? "..." : `${activeCount} Ativos`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              De R$ {totalIssued.toLocaleString("pt-BR", { minimumFractionDigits: 2 })} emitidos
            </p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Saldo Total em Aberto</CardTitle>
            <DollarSign className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">
              {loading
                ? "..."
                : `R$ ${totalInCirculation.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Passivo de antecipação comercial</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Resgates Concluídos</CardTitle>
            <CheckCircle2 className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-500">
              {loading ? "..." : `${totalRedemptions} Operações`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Total R$ {(data?.totalRedeemedAmount ?? 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })} amortizados
            </p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Integridade Concorrente</CardTitle>
            <ShieldCheck className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">EF CORE OCC</div>
            <p className="text-xs text-muted-foreground mt-1">Bloqueio atômico de saldo negativo</p>
          </CardContent>
        </Card>
      </div>

      {/* Lista Principal */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Cartões e Vales Emitidos</CardTitle>
              <CardDescription>
                Registro transacional seguro com mascaramento de código e controle de resgate.
              </CardDescription>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              <div className="flex items-center gap-1 border rounded-md p-1 bg-muted/20">
                <Button
                  variant={statusFilter === "ALL" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("ALL")}
                  className="h-7 text-xs"
                >
                  Todos
                </Button>
                <Button
                  variant={statusFilter === "ACTIVE" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("ACTIVE")}
                  className="h-7 text-xs"
                >
                  Ativos
                </Button>
                <Button
                  variant={statusFilter === "DEPLETED" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("DEPLETED")}
                  className="h-7 text-xs"
                >
                  Esgotados
                </Button>
                <Button
                  variant={statusFilter === "CANCELLED" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("CANCELLED")}
                  className="h-7 text-xs"
                >
                  Cancelados
                </Button>
              </div>
              <div className="relative w-64">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Buscar por código ou cliente..."
                  className="pl-9 h-9"
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                />
              </div>
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <div className="rounded-md border border-border">
            <Table>
              <TableHeader>
                <TableRow className="bg-muted/40">
                  <TableHead>Código do Vale</TableHead>
                  <TableHead>Comprador / Titular</TableHead>
                  <TableHead>Beneficiário</TableHead>
                  <TableHead>Escopo</TableHead>
                  <TableHead className="text-right">Valor Emitido</TableHead>
                  <TableHead className="text-right">Saldo Disponível</TableHead>
                  <TableHead className="text-right">Validade</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                  <TableHead className="text-center">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={9} className="text-center py-8 text-muted-foreground">
                      Carregando vales-presente reais...
                    </TableCell>
                  </TableRow>
                ) : filteredCards.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={9} className="text-center py-8 text-muted-foreground">
                      Nenhum vale-presente encontrado com os filtros selecionados.
                    </TableCell>
                  </TableRow>
                ) : (
                  filteredCards.map((g) => (
                    <TableRow key={g.id}>
                      <TableCell className="font-mono font-bold text-primary">
                        {g.maskedCode}
                      </TableCell>
                      <TableCell className="font-medium">
                        {g.buyerCustomerName || "Balcão Direto"}
                      </TableCell>
                      <TableCell className="text-muted-foreground text-sm">
                        {g.beneficiaryCustomerName || "Ao Portador"}
                      </TableCell>
                      <TableCell>
                        <Badge variant="outline" className="text-[10px] font-mono">
                          {g.redeemScope === "TENANT" ? "Rede Geral" : "Filial Específica"}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right font-mono">
                        R$ {g.originalBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600 font-mono">
                        R$ {g.availableBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-right text-xs">
                        {g.validUntil ? new Date(g.validUntil).toLocaleDateString("pt-BR") : "Sem Vencimento"}
                      </TableCell>
                      <TableCell className="text-right">
                        {g.status === "ACTIVE" && (
                          <Badge variant="outline" className="border-emerald-500 text-emerald-600 bg-emerald-500/10">
                            ATIVO
                          </Badge>
                        )}
                        {g.status === "DEPLETED" && (
                          <Badge variant="outline" className="border-sky-500 text-sky-600 bg-sky-500/10">
                            ESGOTADO
                          </Badge>
                        )}
                        {g.status === "CANCELLED" && (
                          <Badge variant="outline" className="border-destructive text-destructive bg-destructive/10">
                            CANCELADO
                          </Badge>
                        )}
                        {g.status === "EXPIRED" && (
                          <Badge variant="outline" className="border-amber-500 text-amber-600 bg-amber-500/10">
                            EXPIRADO
                          </Badge>
                        )}
                      </TableCell>
                      <TableCell className="text-center">
                        <div className="flex items-center justify-center gap-1">
                          <Button
                            variant="ghost"
                            size="sm"
                            className="h-7 px-2 text-sky-600 hover:text-sky-700"
                            onClick={() => openDetailDialog(g.id)}
                            title="Ver Extrato de Transações"
                          >
                            <Receipt className="h-3.5 w-3.5" />
                          </Button>
                          {g.status === "ACTIVE" && g.availableBalance > 0 && (
                            <Button
                              variant="ghost"
                              size="sm"
                              className="h-7 px-2 text-destructive hover:text-destructive"
                              onClick={() => {
                                setSelectedCardId(g.id);
                                setCancelDialogOpen(true);
                              }}
                              title="Cancelar Vale"
                            >
                              <Ban className="h-3.5 w-3.5" />
                            </Button>
                          )}
                        </div>
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>

      {/* Modal de Extrato e Movimentações */}
      <Dialog open={!!selectedCardId && !cancelDialogOpen} onOpenChange={(open) => !open && setSelectedCardId(null)}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Receipt className="h-5 w-5 text-sky-600" />
              Extrato do Vale-Presente {cardDetail?.maskedCode}
            </DialogTitle>
            <DialogDescription>
              Histórico transacional auditável registrado no razão financeiro do cartão.
            </DialogDescription>
          </DialogHeader>

          <div className="py-2 space-y-4">
            {loadingDetail ? (
              <div className="py-8 text-center text-sm text-muted-foreground">
                Carregando movimentações do vale...
              </div>
            ) : cardDetail ? (
              <>
                <div className="grid grid-cols-3 gap-3 p-3 bg-muted/30 rounded-lg text-xs">
                  <div>
                    <span className="text-muted-foreground block">Saldo Disponível:</span>
                    <span className="font-bold text-sm text-emerald-600">
                      R$ {cardDetail.availableBalance.toFixed(2)}
                    </span>
                  </div>
                  <div>
                    <span className="text-muted-foreground block">Valor Original:</span>
                    <span className="font-semibold text-sm">
                      R$ {cardDetail.originalBalance.toFixed(2)}
                    </span>
                  </div>
                  <div>
                    <span className="text-muted-foreground block">Versão de Concorrência (OCC):</span>
                    <span className="font-mono text-sm">v{cardDetail.version}</span>
                  </div>
                </div>

                <div className="rounded-md border max-h-72 overflow-y-auto">
                  <Table>
                    <TableHeader>
                      <TableRow className="bg-muted/30">
                        <TableHead>Operação</TableHead>
                        <TableHead>Data / Hora</TableHead>
                        <TableHead>Motivo / Venda</TableHead>
                        <TableHead className="text-right">Valor</TableHead>
                        <TableHead className="text-right">Saldo Resultante</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {cardDetail.transactions.length === 0 ? (
                        <TableRow>
                          <TableCell colSpan={5} className="text-center py-4 text-xs text-muted-foreground">
                            Nenhuma transação registrada.
                          </TableCell>
                        </TableRow>
                      ) : (
                        cardDetail.transactions.map((tx) => (
                          <TableRow key={tx.id} className="text-xs">
                            <TableCell className="font-semibold">
                              {tx.transactionType === "ISSUE" && (
                                <Badge variant="outline" className="border-emerald-500 text-emerald-600 bg-emerald-500/10 text-[10px]">
                                  EMISSÃO
                                </Badge>
                              )}
                              {tx.transactionType === "REDEEM" && (
                                <Badge variant="outline" className="border-indigo-500 text-indigo-600 bg-indigo-500/10 text-[10px]">
                                  RESGATE
                                </Badge>
                              )}
                              {tx.transactionType === "REVERSAL" && (
                                <Badge variant="outline" className="border-amber-500 text-amber-600 bg-amber-500/10 text-[10px]">
                                  ESTORNO
                                </Badge>
                              )}
                              {tx.transactionType === "CANCEL" && (
                                <Badge variant="outline" className="border-destructive text-destructive bg-destructive/10 text-[10px]">
                                  CANCELAMENTO
                                </Badge>
                              )}
                            </TableCell>
                            <TableCell className="text-muted-foreground">
                              {new Date(tx.createdAt).toLocaleString("pt-BR")}
                            </TableCell>
                            <TableCell className="max-w-[200px] truncate" title={tx.reason || ""}>
                              {tx.reason || (tx.saleId ? `Venda ${tx.saleId.substring(0, 8)}...` : "—")}
                            </TableCell>
                            <TableCell className={`text-right font-mono font-medium ${tx.amount < 0 ? "text-destructive" : "text-emerald-600"}`}>
                              {tx.amount > 0 ? `+R$ ${tx.amount.toFixed(2)}` : `-R$ ${Math.abs(tx.amount).toFixed(2)}`}
                            </TableCell>
                            <TableCell className="text-right font-mono font-bold">
                              R$ {tx.balanceAfter.toFixed(2)}
                            </TableCell>
                          </TableRow>
                        ))
                      )}
                    </TableBody>
                  </Table>
                </div>
              </>
            ) : null}
          </div>
        </DialogContent>
      </Dialog>

      {/* Modal de Emissão de Novo Vale */}
      <Dialog open={issueDialogOpen} onOpenChange={setIssueDialogOpen}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Gift className="h-5 w-5 text-sky-600" />
              Emitir Novo Vale-Presente
            </DialogTitle>
            <DialogDescription>
              Criação respaldada por operação financeira com código aleatório seguro e proteção contra duplicidade.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-2">
            <div className="space-y-1.5">
              <Label htmlFor="amount">Valor Inicial (R$)</Label>
              <Input
                id="amount"
                type="number"
                step="0.01"
                placeholder="Ex: 250.00"
                value={issueAmount}
                onChange={(e) => setIssueAmount(e.target.value)}
              />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="scope">Escopo de Resgate</Label>
              <select
                id="scope"
                value={issueScope}
                onChange={(e) => setIssueScope(e.target.value)}
                className="w-full h-9 rounded-md border border-input bg-background px-3 py-1 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring"
              >
                <option value="TENANT">Rede Geral (Todas as filiais)</option>
                <option value="BRANCH">Filial de Emissão Apenas</option>
              </select>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="message">Mensagem / Observação</Label>
              <Input
                id="message"
                placeholder="Ex: Presente de aniversário para cliente VIP"
                value={issueMessage}
                onChange={(e) => setIssueMessage(e.target.value)}
              />
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setIssueDialogOpen(false)} disabled={issuing}>
              Cancelar
            </Button>
            <Button onClick={handleIssueGiftCard} disabled={issuing} className="flex items-center gap-1.5">
              {issuing ? <RefreshCw className="h-4 w-4 animate-spin" /> : <Gift className="h-4 w-4" />}
              {issuing ? "Emitindo..." : "Emitir Vale"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Modal de Cancelamento de Vale */}
      <Dialog open={cancelDialogOpen} onOpenChange={setCancelDialogOpen}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2 text-destructive">
              <Ban className="h-5 w-5" />
              Cancelar Vale-Presente
            </DialogTitle>
            <DialogDescription>
              O saldo restante será zerado imediatamente através de uma transação compensatória de cancelamento.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-3 py-2">
            <Label htmlFor="cancelReason">Motivo do Cancelamento</Label>
            <Input
              id="cancelReason"
              placeholder="Ex: Solicitação de estorno pelo cliente"
              value={cancelReason}
              onChange={(e) => setCancelReason(e.target.value)}
            />
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setCancelDialogOpen(false)} disabled={cancelling}>
              Voltar
            </Button>
            <Button variant="destructive" onClick={handleCancelGiftCard} disabled={cancelling}>
              {cancelling ? "Cancelando..." : "Confirmar Cancelamento"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
