"use client";

import { useEffect, useState, useCallback } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Search, Plus, RotateCcw, AlertCircle, CheckCircle2, DollarSign, PackageCheck, Eye, RefreshCw, XCircle } from "lucide-react";
import { toast } from "sonner";
import Link from "next/link";
import { useSecurity } from "@/components/providers/SecurityProvider";

interface ReturnListItem {
  id: string;
  returnNumber: string;
  originalSaleId: string;
  originalSaleNumber: string | null;
  customerId: string;
  customerName: string;
  returnedAmount: number;
  reason: string;
  notes: string | null;
  status: string;
  refundStatus: string;
  itemsCount: number;
  createdAt: string;
}

interface ReturnDetail {
  id: string;
  tenantId: string;
  branchId: string;
  returnNumber: string;
  originalSaleId: string;
  originalSaleNumber: string | null;
  customerId: string;
  customerName: string;
  sellerId: string;
  sellerName: string | null;
  status: string;
  refundStatus: string;
  totalRefundAmount: number;
  reason: string | null;
  notes: string | null;
  version: number;
  replacementSalesOrderId: string | null;
  createdAt: string;
  items: Array<{
    id: string;
    originalSaleItemId: string;
    productId: string;
    productVariantId: string | null;
    productName: string;
    quantity: number;
    unitPrice: number;
    refundAmount: number;
    inventoryDisposition: string;
  }>;
  events: Array<{
    id: string;
    eventType: string;
    fromStatus: string | null;
    toStatus: string | null;
    reason: string | null;
    occurredAt: string;
    userId: string;
    userName: string | null;
  }>;
}

export default function ReturnsPage() {
  const { user, branches } = useSecurity();
  const currentBranchId = user?.primaryBranchId || (branches && branches.length > 0 ? branches[0].id : undefined);
  const [returns, setReturns] = useState<ReturnListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState("ALL");
  
  // Detalhes & Ações
  const [selectedReturn, setSelectedReturn] = useState<ReturnDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailOpen, setDetailOpen] = useState(false);
  const [actionProcessing, setActionProcessing] = useState(false);

  const fetchReturns = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      if (searchTerm) params.set("search", searchTerm);
      if (statusFilter !== "ALL") params.set("status", statusFilter);
      if (currentBranchId) params.set("branchId", currentBranchId);

      const res = await fetch(`/api/returns?${params.toString()}`);
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || `Erro ${res.status} ao carregar devoluções`);
      }
      const data = await res.json();
      setReturns(data.items || []);
    } catch (err: any) {
      setError(err?.message || "Falha na comunicação com o servidor.");
      toast.error("Erro ao carregar devoluções");
    } finally {
      setLoading(false);
    }
  }, [searchTerm, statusFilter, currentBranchId]);

  useEffect(() => {
    fetchReturns();
  }, [fetchReturns]);

  const loadReturnDetail = async (id: string) => {
    setDetailLoading(true);
    try {
      const res = await fetch(`/api/returns/${id}`);
      if (!res.ok) {
        throw new Error("Erro ao consultar detalhes da devolução.");
      }
      const data = await res.json();
      setSelectedReturn(data);
      setDetailOpen(true);
    } catch (err: any) {
      toast.error(err.message || "Erro ao carregar detalhes");
    } finally {
      setDetailLoading(false);
    }
  };

  const handleProcessReturn = async () => {
    if (!selectedReturn) return;
    setActionProcessing(true);
    try {
      const res = await fetch(`/api/returns/${selectedReturn.id}/process`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          returnId: selectedReturn.id,
          branchId: selectedReturn.branchId,
          version: selectedReturn.version,
          createExchangeSalesOrder: false,
        }),
      });

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || "Falha ao processar devolução.");
      }

      toast.success("Devolução processada com sucesso! Estoque e financeiro atualizados.");
      setDetailOpen(false);
      fetchReturns();
    } catch (err: any) {
      toast.error(err.message || "Erro ao processar devolução");
    } finally {
      setActionProcessing(false);
    }
  };

  const handleCancelReturn = async () => {
    if (!selectedReturn) return;
    setActionProcessing(true);
    try {
      const res = await fetch(`/api/returns/${selectedReturn.id}/cancel`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          returnId: selectedReturn.id,
          branchId: selectedReturn.branchId,
          version: selectedReturn.version,
          reason: "Cancelamento solicitado pelo operador.",
        }),
      });

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || "Falha ao cancelar devolução.");
      }

      toast.success("Devolução cancelada com sucesso!");
      setDetailOpen(false);
      fetchReturns();
    } catch (err: any) {
      toast.error(err.message || "Erro ao cancelar devolução");
    } finally {
      setActionProcessing(false);
    }
  };

  // KPIs dinâmicos calculados a partir da lista
  const inAnalysisCount = returns.filter((r) => r.status === "DRAFT" || r.status === "PENDING_APPROVAL").length;
  const completedCount = returns.filter((r) => r.status === "COMPLETED" || r.status === "APPROVED").length;
  const totalRefundAmount = returns
    .filter((r) => r.status === "COMPLETED" || r.status === "APPROVED")
    .reduce((acc, curr) => acc + (curr.returnedAmount || 0), 0);
  const totalItemsReturned = returns.reduce((acc, curr) => acc + (curr.itemsCount || 0), 0);

  const getStatusBadge = (status: string) => {
    switch (status) {
      case "COMPLETED":
      case "APPROVED":
        return <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">Concluída</Badge>;
      case "DRAFT":
      case "PENDING_APPROVAL":
        return <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">Em Análise</Badge>;
      case "CANCELED":
      case "REJECTED":
        return <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">Cancelada</Badge>;
      default:
        return <Badge variant="outline">{status}</Badge>;
    }
  };

  const getDispositionLabel = (disp: string) => {
    switch (disp) {
      case "RESTOCK":
        return "Retorno ao Estoque";
      case "QUARANTINE":
        return "Quarentena / Laboratório";
      case "BLOCKED":
        return "Bloqueado para Perícia";
      case "NO_RETURN_TO_STOCK":
        return "Sem Retorno (Descarte/Consumido)";
      default:
        return disp;
    }
  };

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Trocas & Devoluções" }
            ]}
          />
          <PageTitle title="Gestão de Trocas e Devoluções Comerciais" />
          <p className="text-sm text-muted-foreground mt-1">
            Processamento de devoluções com destinação de estoque, reversões de comissão e restituição financeira
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button variant="outline" onClick={fetchReturns} disabled={loading} className="gap-2">
            <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} /> Atualizar
          </Button>
          <Link href="/comercial/trocas-devolucoes/nova">
            <Button className="flex items-center gap-2">
              <Plus className="h-4 w-4" /> Nova Devolução / Troca
            </Button>
          </Link>
        </div>
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-destructive flex items-center gap-3">
          <AlertCircle className="h-5 w-5 shrink-0" />
          <div className="text-sm font-medium">{error}</div>
        </div>
      )}

      {/* KPIs Dinâmicos */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Em Análise / Pendentes</CardTitle>
            <RotateCcw className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-amber-500">{inAnalysisCount} Solicitações</div>
            <p className="text-xs text-muted-foreground mt-1">Aguardando conferência ou processamento</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Concluídas</CardTitle>
            <CheckCircle2 className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">{completedCount} Devoluções</div>
            <p className="text-xs text-muted-foreground mt-1">Processadas com movimentação real</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Volume Restituído</CardTitle>
            <DollarSign className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-sky-500">
              {totalRefundAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Créditos/reembolsos finalizados</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Itens em Movimento</CardTitle>
            <PackageCheck className="h-4 w-4 text-purple-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-purple-500">{totalItemsReturned} Itens</div>
            <p className="text-xs text-muted-foreground mt-1">Total de unidades nas solicitações</p>
          </CardContent>
        </Card>
      </div>

      {/* Tabela de Devoluções */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div className="relative flex-1 max-w-md">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por nº devolução, venda ou cliente..."
                className="pl-9"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>
            <div className="w-full md:w-56">
              <Select value={statusFilter} onValueChange={setStatusFilter}>
                <SelectTrigger>
                  <SelectValue placeholder="Filtrar por status..." />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="ALL">Todos os status</SelectItem>
                  <SelectItem value="DRAFT">Em Rascunho / Aberta</SelectItem>
                  <SelectItem value="COMPLETED">Concluída</SelectItem>
                  <SelectItem value="CANCELED">Cancelada</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <div className="rounded-md border border-border">
            <Table>
              <TableHeader>
                <TableRow className="bg-muted/40">
                  <TableHead>Número</TableHead>
                  <TableHead>Venda Origem</TableHead>
                  <TableHead>Cliente</TableHead>
                  <TableHead>Motivo</TableHead>
                  <TableHead className="text-center">Qtd Itens</TableHead>
                  <TableHead className="text-right">Valor Restituído</TableHead>
                  <TableHead className="text-center">Status</TableHead>
                  <TableHead className="text-center">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={8} className="text-center py-8 text-muted-foreground">
                      Carregando devoluções...
                    </TableCell>
                  </TableRow>
                ) : returns.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={8} className="text-center py-8 text-muted-foreground">
                      Nenhuma devolução encontrada para os critérios informados.
                    </TableCell>
                  </TableRow>
                ) : (
                  returns.map((r) => (
                    <TableRow key={r.id}>
                      <TableCell className="font-mono font-medium text-primary">{r.returnNumber}</TableCell>
                      <TableCell className="font-mono text-muted-foreground">{r.originalSaleNumber || "—"}</TableCell>
                      <TableCell className="font-medium">{r.customerName}</TableCell>
                      <TableCell className="text-xs max-w-xs truncate">{r.reason || "Não especificado"}</TableCell>
                      <TableCell className="text-center font-semibold">{r.itemsCount}</TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600">
                        {r.returnedAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                      </TableCell>
                      <TableCell className="text-center">{getStatusBadge(r.status)}</TableCell>
                      <TableCell className="text-center">
                        <Button
                          variant="ghost"
                          size="sm"
                          onClick={() => loadReturnDetail(r.id)}
                          className="gap-1 h-8"
                          disabled={detailLoading}
                        >
                          <Eye className="h-4 w-4" /> Detalhes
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

      {/* Modal de Detalhes da Devolução */}
      <Dialog open={detailOpen} onOpenChange={setDetailOpen}>
        <DialogContent className="max-w-3xl max-h-[85vh] overflow-y-auto">
          {selectedReturn && (
            <>
              <DialogHeader>
                <div className="flex items-center justify-between">
                  <DialogTitle className="text-xl font-bold flex items-center gap-2">
                    Devolução <span className="font-mono text-primary">{selectedReturn.returnNumber}</span>
                  </DialogTitle>
                  <div>{getStatusBadge(selectedReturn.status)}</div>
                </div>
                <DialogDescription>
                  Venda Origem: <span className="font-mono font-medium">{selectedReturn.originalSaleNumber || selectedReturn.originalSaleId}</span> | 
                  Cliente: <span className="font-medium">{selectedReturn.customerName}</span>
                </DialogDescription>
              </DialogHeader>

              <div className="space-y-4 py-3">
                <div className="grid grid-cols-2 gap-4 bg-muted/30 p-3 rounded-lg text-sm">
                  <div>
                    <span className="text-muted-foreground">Motivo:</span>
                    <p className="font-medium">{selectedReturn.reason || "Não informado"}</p>
                  </div>
                  <div>
                    <span className="text-muted-foreground">Valor Total a Restituir:</span>
                    <p className="font-bold text-emerald-600 text-lg">
                      {selectedReturn.totalRefundAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                    </p>
                  </div>
                  {selectedReturn.notes && (
                    <div className="col-span-2">
                      <span className="text-muted-foreground">Observações:</span>
                      <p className="italic">{selectedReturn.notes}</p>
                    </div>
                  )}
                </div>

                <div>
                  <h4 className="font-semibold text-sm mb-2">Itens Devolvidos</h4>
                  <div className="rounded-md border border-border">
                    <Table>
                      <TableHeader>
                        <TableRow className="bg-muted/40">
                          <TableHead>Produto</TableHead>
                          <TableHead className="text-center">Quantidade</TableHead>
                          <TableHead className="text-right">Preço Unitário</TableHead>
                          <TableHead className="text-right">Subtotal</TableHead>
                          <TableHead>Destinação Estoque</TableHead>
                        </TableRow>
                      </TableHeader>
                      <TableBody>
                        {selectedReturn.items.map((item) => (
                          <TableRow key={item.id}>
                            <TableCell className="font-medium">{item.productName}</TableCell>
                            <TableCell className="text-center font-semibold">{item.quantity}</TableCell>
                            <TableCell className="text-right">
                              {item.unitPrice.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                            </TableCell>
                            <TableCell className="text-right font-bold text-emerald-600">
                              {item.refundAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                            </TableCell>
                            <TableCell>
                              <Badge variant="outline">{getDispositionLabel(item.inventoryDisposition)}</Badge>
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </div>
                </div>

                <div>
                  <h4 className="font-semibold text-sm mb-2">Trilha de Eventos e Auditoria</h4>
                  <div className="space-y-2 border rounded-md p-3 max-h-40 overflow-y-auto bg-muted/20 text-xs">
                    {selectedReturn.events.map((evt) => (
                      <div key={evt.id} className="flex justify-between items-center border-b pb-1 last:border-b-0">
                        <div>
                          <span className="font-bold font-mono text-primary">{evt.eventType}</span>
                          {evt.userName && <span className="text-muted-foreground ml-2">por {evt.userName}</span>}
                          {evt.reason && <p className="italic text-muted-foreground">{evt.reason}</p>}
                        </div>
                        <span className="text-muted-foreground">{new Date(evt.occurredAt).toLocaleString("pt-BR")}</span>
                      </div>
                    ))}
                  </div>
                </div>
              </div>

              <DialogFooter className="flex items-center justify-between gap-2 border-t pt-3">
                <Button variant="ghost" onClick={() => setDetailOpen(false)}>Fechar</Button>
                
                {selectedReturn.status === "DRAFT" && (
                  <div className="flex gap-2">
                    <Button 
                      variant="destructive" 
                      onClick={handleCancelReturn}
                      disabled={actionProcessing}
                      className="gap-1"
                    >
                      <XCircle className="h-4 w-4" /> Cancelar Solicitação
                    </Button>
                    <Button 
                      onClick={handleProcessReturn}
                      disabled={actionProcessing}
                      className="gap-1 bg-emerald-600 hover:bg-emerald-700 text-white"
                    >
                      <CheckCircle2 className="h-4 w-4" /> Processar e Efetivar Estoque
                    </Button>
                  </div>
                )}
              </DialogFooter>
            </>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
