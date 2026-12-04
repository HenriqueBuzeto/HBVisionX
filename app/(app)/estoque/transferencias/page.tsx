"use client";

import { useState, useMemo } from "react";
import {
  ArrowLeftRight,
  Search,
  RefreshCcw,
  AlertTriangle,
  Truck,
  CheckCheck,
  Box,
  CheckCircle2,
  XCircle,
  ShieldCheck,
  ShieldAlert,
  FileText,
  Clock,
  Eye
} from "lucide-react";
import { format } from "date-fns";
import { toast } from "sonner";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Label } from "@/components/ui/label";
import { 
  Dialog, 
  DialogContent, 
  DialogHeader, 
  DialogTitle, 
  DialogDescription, 
  DialogFooter 
} from "@/components/ui/dialog";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle
} from "@/components/ui/sheet";
import { cn } from "@/lib/utils";

import { usePermissions } from "@/hooks/usePermissions";
import { 
  useStockTransfers,
  useDispatchStockTransfer,
  useReceiveStockTransfer,
  useApproveStockTransfer,
  useCancelStockTransfer,
  StockTransferRow
} from "@/hooks/useStockTransfers";

import { TransferForm } from "./_components/TransferForm";

const TransferStatusMeta: Record<string, { label: string; badge: string; approve: boolean; dispatch: boolean; receive: boolean; cancel: boolean }> = {
  "DRAFT": { label: "Rascunho", badge: "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300", approve: true, dispatch: false, receive: false, cancel: true },
  "REQUESTED": { label: "Aguardando Aprovação", badge: "bg-amber-500/15 text-amber-700 dark:text-amber-300", approve: true, dispatch: true, receive: false, cancel: true },
  "APPROVED": { label: "Aprovada", badge: "bg-blue-500/15 text-blue-700 dark:text-blue-300", approve: false, dispatch: true, receive: false, cancel: true },
  "DISPATCHED": { label: "Em Trânsito", badge: "bg-indigo-500/15 text-indigo-700 dark:text-indigo-300", approve: false, dispatch: false, receive: true, cancel: false },
  "IN_TRANSIT": { label: "Em Trânsito", badge: "bg-indigo-500/15 text-indigo-700 dark:text-indigo-300", approve: false, dispatch: false, receive: true, cancel: false },
  "PARTIALLY_RECEIVED": { label: "Recebimento Parcial", badge: "bg-yellow-500/15 text-yellow-700 dark:text-yellow-300", approve: false, dispatch: false, receive: true, cancel: false },
  "RECEIPT_DISCREPANCY": { label: "Com Divergência", badge: "bg-rose-500/15 text-rose-700 dark:text-rose-300", approve: false, dispatch: false, receive: false, cancel: false },
  "COMPLETED": { label: "Concluída", badge: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300", approve: false, dispatch: false, receive: false, cancel: false },
  "RECEIVED": { label: "Concluída", badge: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300", approve: false, dispatch: false, receive: false, cancel: false },
  "CANCELLED": { label: "Cancelada", badge: "bg-rose-500/12 text-rose-700 dark:text-rose-300", approve: false, dispatch: false, receive: false, cancel: false },
  "REJECTED": { label: "Rejeitada", badge: "bg-rose-500/12 text-rose-700 dark:text-rose-300", approve: false, dispatch: false, receive: false, cancel: false }
};

export default function EstoqueTransferenciasPage() {
  const [isSheetOpen, setIsSheetOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [detailTransfer, setDetailTransfer] = useState<StockTransferRow | null>(null);
  
  const { can } = usePermissions();
  const canView = can("inventory", "movements.view") || can("inventory", "view");
  const canCreate = can("inventory", "movements.view"); 
  const canDispatch = can("inventory", "movements.view"); 
  const canReceive = can("inventory", "movements.view");

  const { data, isLoading, isError, refetch } = useStockTransfers({
    page,
    pageSize: 50,
    search
  });

  const items = useMemo(() => data?.items ?? [], [data?.items]);

  const dispatchMutation = useDispatchStockTransfer();
  const receiveMutation = useReceiveStockTransfer();
  const approveMutation = useApproveStockTransfer();
  const cancelMutation = useCancelStockTransfer();

  const [confirmDialog, setConfirmDialog] = useState<{
    type: "DISPATCH" | "RECEIVE" | "APPROVE" | "CANCEL" | null;
    transfer: StockTransferRow | null;
  }>({ type: null, transfer: null });

  // Estado para conferência de recebimento profissional (integridade, avaria e falta)
  const [receiveConference, setReceiveConference] = useState<
    Record<string, { received: string; damaged: string; shortage: string }>
  >({});
  const [cancelReason, setCancelReason] = useState("");

  const kpis: KpiItem[] = useMemo(() => {
    const inTransit = items.filter(x => x.status === "DISPATCHED" || x.status === "IN_TRANSIT" || x.status === "PARTIALLY_RECEIVED").length;
    const pending = items.filter(x => x.status === "REQUESTED" || x.status === "APPROVED").length;
    const discrepancies = items.filter(x => x.status === "RECEIPT_DISCREPANCY" || x.hasDiscrepancy).length;
    const completed = items.filter(x => x.status === "COMPLETED" || x.status === "RECEIVED").length;

    return [
      {
        id: "trans-total",
        label: "Total Transferências",
        value: String(data?.total ?? 0),
        trend: "neutral",
        comparisonLabel: "Total no sistema",
        comparisonValue: "Registros"
      },
      {
        id: "trans-transit",
        label: "Em Trânsito",
        value: String(inTransit),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Aguardando recebimento"
      },
      {
        id: "trans-pending",
        label: "Aguardando Aprovação/Expedição",
        value: String(pending),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Pendentes de saída"
      },
      {
        id: "trans-discrepancies",
        label: "Divergências",
        value: String(discrepancies),
        trend: discrepancies > 0 ? "down" : "neutral",
        tone: discrepancies > 0 ? "warning" : "default",
        comparisonLabel: "Avarias / Faltas",
        comparisonValue: "Requer resolução"
      }
    ];
  }, [items, data?.total]);

  if (!canView) {
    return (
      <div className="flex flex-col items-center justify-center h-[60vh] space-y-4">
        <h2 className="text-2xl font-bold text-foreground">Acesso Negado</h2>
        <p className="text-muted-foreground">Você não possui permissão para visualizar transferências.</p>
      </div>
    );
  }

  const handleOpenReceive = (transfer: StockTransferRow) => {
    const defaultConf: Record<string, { received: string; damaged: string; shortage: string }> = {};
    transfer.items?.forEach(i => {
      const remaining = i.dispatchedQuantity - i.receivedQuantity;
      defaultConf[i.id] = {
        received: remaining > 0 ? String(remaining) : "0",
        damaged: "0",
        shortage: "0"
      };
    });
    setReceiveConference(defaultConf);
    setConfirmDialog({ type: "RECEIVE", transfer });
  };

  const handleAction = async () => {
    const { type, transfer } = confirmDialog;
    if (!type || !transfer) return;

    if (type === "APPROVE") {
      approveMutation.mutate(
        { transferId: transfer.id },
        {
          onSuccess: () => {
            toast.success("Transferência aprovada com sucesso.");
            setConfirmDialog({ type: null, transfer: null });
            refetch();
          },
          onError: (err: any) => toast.error(err.message || "Erro ao aprovar")
        }
      );
    } else if (type === "CANCEL") {
      if (!cancelReason.trim()) {
        toast.error("Informe a justificativa do cancelamento.");
        return;
      }
      cancelMutation.mutate(
        { transferId: transfer.id, reason: cancelReason },
        {
          onSuccess: () => {
            toast.success("Transferência cancelada.");
            setConfirmDialog({ type: null, transfer: null });
            setCancelReason("");
            refetch();
          },
          onError: (err: any) => toast.error(err.message || "Erro ao cancelar")
        }
      );
    } else if (type === "DISPATCH") {
      dispatchMutation.mutate(
        { transferId: transfer.id, notes: "Despachado via sistema" },
        {
          onSuccess: () => {
            toast.success("Transferência despachada. Mercadorias em trânsito.");
            setConfirmDialog({ type: null, transfer: null });
            refetch();
          },
          onError: (err: any) => toast.error(err.message || "Erro ao despachar")
        }
      );
    } else if (type === "RECEIVE") {
      const itemsToReceive = Object.keys(receiveConference).map(id => ({
        transferItemId: id,
        receivedQuantity: parseFloat(receiveConference[id]?.received || "0"),
        damagedQuantity: parseFloat(receiveConference[id]?.damaged || "0"),
        shortageQuantity: parseFloat(receiveConference[id]?.shortage || "0"),
        excessQuantity: 0
      })).filter(x => x.receivedQuantity > 0 || x.damagedQuantity > 0 || x.shortageQuantity > 0);

      if (itemsToReceive.length === 0) {
        toast.error("Informe pelo menos um item conferido.");
        return;
      }

      receiveMutation.mutate(
        { transferId: transfer.id, items: itemsToReceive },
        {
          onSuccess: () => {
            toast.success("Conferência de recebimento registrada no estoque.");
            setConfirmDialog({ type: null, transfer: null });
            refetch();
          },
          onError: (err: any) => toast.error(err.message || "Erro no recebimento")
        }
      );
    }
  };

  return (
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Transferências de Estoque"
            subtitle="Movimente mercadorias entre depósitos e estabelecimentos com rastreabilidade."
            actions={
              canCreate ? (
                <Button onClick={() => setIsSheetOpen(true)} className="h-10 text-xs">
                  <ArrowLeftRight className="mr-2 h-4 w-4" /> Nova transferência
                </Button>
              ) : null
            }
          />
        }
        statusCard={
          <div className="space-y-5">
            <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm flex flex-col gap-3 sm:flex-row sm:items-center">
              <div className="relative flex-1 max-w-md">
                <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  placeholder="Buscar por número ou motivo..."
                  className="pl-9 h-10 bg-background/50 text-xs"
                />
              </div>

              <Button variant="outline" className="sm:ml-auto h-10 text-xs" onClick={() => refetch()} disabled={isLoading}>
                <RefreshCcw className={cn("mr-2 h-4 w-4", isLoading && "animate-spin")} />
                Atualizar
              </Button>
            </div>

            <section className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
              {isLoading && !data
                ? Array.from({ length: 4 }).map((_, i) => (
                    <div key={i} className="rounded-xl border border-border/50 bg-card p-6 shadow-sm">
                      <div className="h-4 w-24 rounded-full bg-muted/50" />
                      <div className="mt-3 h-8 w-32 rounded-full bg-muted/40" />
                    </div>
                  ))
                : kpis.map((item, i) => <KpiCard key={item.id} item={item} compact index={i} />)}
            </section>
          </div>
        }
      >
        {isError ? (
          <div className="rounded-[20px] border border-rose-500/20 bg-rose-500/5 p-5 text-sm">
            <div className="flex items-start gap-3">
              <AlertTriangle className="mt-0.5 h-4 w-4 text-rose-600" />
              <div className="min-w-0">
                <p className="font-semibold text-rose-700 dark:text-rose-200">Falha ao carregar</p>
                <p className="mt-1 text-rose-700/80 dark:text-rose-200/80">Ocorreu um erro ao buscar o histórico de transferências.</p>
                <div className="mt-4">
                  <Button variant="outline" onClick={() => refetch()} disabled={isLoading} className="text-xs">
                    Tentar novamente
                  </Button>
                </div>
              </div>
            </div>
          </div>
        ) : (
          <RegistryListTable
            columns={[
              {
                key: "number",
                header: "Número",
                render: (row: StockTransferRow) => (
                  <div>
                    <span className="font-mono text-xs font-semibold text-primary cursor-pointer hover:underline" onClick={() => setDetailTransfer(row)}>
                      {row.transferNumber}
                    </span>
                    <div className="text-[10px] text-muted-foreground uppercase tracking-wider font-semibold mt-0.5">
                      {row.legalClassification === "SAME_OWNER_BRANCH_TRANSFER" ? "Mesmo Titular" :
                       row.legalClassification === "INTERNAL_WAREHOUSE_MOVE" ? "Interna Depósito" :
                       row.legalClassification}
                    </div>
                  </div>
                )
              },
              {
                key: "date",
                header: "Data",
                render: (row: StockTransferRow) => (
                  <span className="whitespace-nowrap tabular-nums text-xs text-muted-foreground">
                    {format(new Date(row.createdAt), "dd/MM/yy HH:mm")}
                  </span>
                )
              },
              {
                key: "origin",
                header: "Origem",
                render: (row: StockTransferRow) => (
                  <div className="min-w-0 text-xs">
                    <div className="font-semibold text-foreground truncate max-w-[160px]">{row.originBranchName || row.originBranchId}</div>
                    <div className="text-[11px] text-muted-foreground truncate max-w-[160px]">{row.originWarehouseName || row.originWarehouseId}</div>
                  </div>
                )
              },
              {
                key: "destination",
                header: "Destino",
                render: (row: StockTransferRow) => (
                  <div className="min-w-0 text-xs">
                    <div className="font-semibold text-foreground truncate max-w-[160px]">{row.destinationBranchName || row.destinationBranchId}</div>
                    <div className="text-[11px] text-muted-foreground truncate max-w-[160px]">{row.destinationWarehouseName || row.destinationWarehouseId}</div>
                  </div>
                )
              },
              {
                key: "items",
                header: "Itens / Volume",
                render: (row: StockTransferRow) => {
                  const totalReq = row.items?.reduce((a, b) => a + b.requestedQuantity, 0) || 0;
                  return (
                    <div className="flex items-center font-medium gap-1 text-foreground text-xs">
                      <Box className="w-3.5 h-3.5 text-muted-foreground" /> {row.items?.length || 0} SKU <span className="text-muted-foreground">({totalReq} un.)</span>
                    </div>
                  );
                }
              },
              {
                key: "status",
                header: "Status Logístico",
                render: (row: StockTransferRow) => {
                  const meta = TransferStatusMeta[row.status] || { label: row.status, badge: "bg-zinc-500/12 text-zinc-700" };
                  return (
                    <div className="space-y-1">
                      <Badge variant="secondary" className={cn("rounded-full px-2 py-0.5 text-[11px] font-semibold", meta.badge)}>
                        {meta.label}
                      </Badge>
                      {row.hasDiscrepancy && (
                        <div className="text-[10px] text-rose-600 font-semibold flex items-center gap-1">
                          ⚠️ {row.discrepanciesCount} divergência(s)
                        </div>
                      )}
                    </div>
                  );
                }
              },
              {
                key: "fiscal",
                header: "Status Fiscal",
                render: (row: StockTransferRow) => (
                  <div className="text-xs">
                    <span className="font-medium text-foreground">{row.fiscalStatus}</span>
                    {row.fiscalDocumentKey && (
                      <div className="text-[10px] text-muted-foreground font-mono truncate max-w-[120px]" title={row.fiscalDocumentKey}>
                        Chave: {row.fiscalDocumentKey.substring(0, 10)}...
                      </div>
                    )}
                  </div>
                )
              },
              {
                key: "actions",
                header: "",
                render: (row: StockTransferRow) => {
                  const meta = TransferStatusMeta[row.status] || { label: row.status, badge: "bg-zinc-500/12", approve: false, dispatch: false, receive: false, cancel: false };
                  return (
                    <div className="flex justify-end gap-1.5">
                      <Button variant="ghost" size="sm" onClick={() => setDetailTransfer(row)} className="h-7 text-xs px-2" title="Visualizar Detalhes">
                        <Eye className="h-3.5 w-3.5 mr-1" /> Detalhes
                      </Button>

                      {meta.approve && (
                        <Button variant="outline" size="sm" onClick={() => setConfirmDialog({ type: "APPROVE", transfer: row })} className="h-7 text-xs px-2 text-blue-600">
                          <CheckCircle2 className="h-3.5 w-3.5 mr-1" /> Aprovar
                        </Button>
                      )}

                      {meta.dispatch && canDispatch && (
                        <Button variant="outline" size="sm" onClick={() => setConfirmDialog({ type: "DISPATCH", transfer: row })} className="h-7 text-xs px-2 text-indigo-600">
                          <Truck className="h-3.5 w-3.5 mr-1" /> Despachar
                        </Button>
                      )}

                      {meta.receive && canReceive && (
                        <Button variant="default" size="sm" onClick={() => handleOpenReceive(row)} className="h-7 text-xs px-2 bg-emerald-600 hover:bg-emerald-700">
                          <CheckCheck className="h-3.5 w-3.5 mr-1" /> Receber
                        </Button>
                      )}

                      {meta.cancel && (
                        <Button variant="ghost" size="sm" onClick={() => setConfirmDialog({ type: "CANCEL", transfer: row })} className="h-7 text-xs px-2 text-rose-500 hover:bg-rose-500/10">
                          <XCircle className="h-3.5 w-3.5 mr-1" /> Cancelar
                        </Button>
                      )}
                    </div>
                  );
                }
              }
            ]}
            data={items}
            rowKey={(row) => row.id}
            isLoading={isLoading && !data}
            emptyMessage="Nenhuma transferência encontrada para os filtros informados."
          />
        )}

        <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <p className="text-xs text-muted-foreground">
            Exibindo {items.length} de {data?.total ?? 0} registros na página {page}.
          </p>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={isLoading || page <= 1} className="text-xs">
              Anterior
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={() => setPage((p) => p + 1)}
              disabled={isLoading || Boolean(data && page * (data.pageSize || 50) >= data.total)}
              className="text-xs"
            >
              Próxima
            </Button>
          </div>
        </div>
      </RegistryPageLayout>

      {/* Modal Wizard de Nova Transferência */}
      <Dialog open={isSheetOpen} onOpenChange={setIsSheetOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-5xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30">
            <DialogTitle className="text-lg">Nova Transferência de Estoque (Enterprise)</DialogTitle>
            <DialogDescription className="text-xs">
              Movimentação controlada com classificação jurídica automática, validação de CNPJs e rastreabilidade fiscal.
            </DialogDescription>
          </DialogHeader>
          
          <div className="flex-1 p-6 overflow-hidden">
            {isSheetOpen && (
              <TransferForm 
                onSuccess={() => {
                  setIsSheetOpen(false);
                  refetch();
                }}
                onCancel={() => setIsSheetOpen(false)}
              />
            )}
          </div>
        </DialogContent>
      </Dialog>

      {/* Drawer de Detalhes da Transferência */}
      <Sheet open={!!detailTransfer} onOpenChange={(open) => !open && setDetailTransfer(null)}>
        <SheetContent className="sm:max-w-xl w-full overflow-y-auto">
          {detailTransfer && (
            <div className="space-y-6">
              <SheetHeader>
                <div className="flex items-center justify-between">
                  <Badge variant="outline" className="text-xs font-mono">{detailTransfer.transferNumber}</Badge>
                  <Badge className={TransferStatusMeta[detailTransfer.status]?.badge}>
                    {TransferStatusMeta[detailTransfer.status]?.label || detailTransfer.status}
                  </Badge>
                </div>
                <SheetTitle className="text-base mt-2">Detalhes da Transferência</SheetTitle>
                <SheetDescription className="text-xs">
                  Criada em {format(new Date(detailTransfer.createdAt), "dd/MM/yyyy 'às' HH:mm")}
                </SheetDescription>
              </SheetHeader>

              {/* Informações Jurídicas e Fiscais */}
              <div className="border rounded-lg p-3 space-y-2 bg-muted/20 text-xs">
                <div className="font-semibold text-foreground border-b pb-1">Classificação & Fiscal</div>
                <div className="grid grid-cols-2 gap-2 mt-2">
                  <div>
                    <span className="text-muted-foreground">Classificação:</span>
                    <div className="font-semibold text-emerald-700 dark:text-emerald-400">{detailTransfer.legalClassification}</div>
                  </div>
                  <div>
                    <span className="text-muted-foreground">Status Fiscal:</span>
                    <div className="font-semibold">{detailTransfer.fiscalStatus}</div>
                  </div>
                  {detailTransfer.fiscalOperationNature && (
                    <div className="col-span-2">
                      <span className="text-muted-foreground">Natureza Operacional:</span>
                      <div>{detailTransfer.fiscalOperationNature}</div>
                    </div>
                  )}
                </div>
              </div>

              {/* Origem e Destino */}
              <div className="grid grid-cols-2 gap-3 text-xs border rounded-lg p-3 bg-muted/10">
                <div>
                  <div className="font-semibold text-foreground">Origem</div>
                  <div className="text-muted-foreground">{detailTransfer.originBranchName}</div>
                  <div className="text-[11px] text-muted-foreground">Depósito: {detailTransfer.originWarehouseName}</div>
                  <div className="text-[10px] text-muted-foreground font-mono">CNPJ: {detailTransfer.originBranchCnpj || "—"}</div>
                </div>
                <div>
                  <div className="font-semibold text-foreground">Destino</div>
                  <div className="text-muted-foreground">{detailTransfer.destinationBranchName}</div>
                  <div className="text-[11px] text-muted-foreground">Depósito: {detailTransfer.destinationWarehouseName}</div>
                  <div className="text-[10px] text-muted-foreground font-mono">CNPJ: {detailTransfer.destinationBranchCnpj || "—"}</div>
                </div>
              </div>

              {/* Itens */}
              <div className="border rounded-lg overflow-hidden">
                <div className="bg-muted/40 p-2.5 text-xs font-semibold border-b">
                  Itens da Transferência ({detailTransfer.items.length})
                </div>
                <table className="w-full text-xs text-left">
                  <thead className="bg-muted/20 text-muted-foreground border-b">
                    <tr>
                      <th className="p-2">Produto</th>
                      <th className="p-2 text-right">Solicitado</th>
                      <th className="p-2 text-right">Despachado</th>
                      <th className="p-2 text-right">Recebido</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y">
                    {detailTransfer.items.map(it => (
                      <tr key={it.id}>
                        <td className="p-2">
                          <div className="font-medium">{it.productName}</div>
                          <div className="text-[10px] text-muted-foreground">SKU: {it.productSku || "—"}</div>
                        </td>
                        <td className="p-2 text-right font-medium">{it.requestedQuantity}</td>
                        <td className="p-2 text-right font-medium text-indigo-600">{it.dispatchedQuantity}</td>
                        <td className="p-2 text-right font-medium text-emerald-600">{it.receivedQuantity}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              {/* Divergências Registradas */}
              {detailTransfer.discrepancies && detailTransfer.discrepancies.length > 0 && (
                <div className="border border-rose-500/30 bg-rose-500/5 rounded-lg p-3 space-y-2 text-xs">
                  <div className="font-semibold text-rose-700 dark:text-rose-400 flex items-center gap-1.5">
                    <AlertTriangle className="w-4 h-4" /> Divergências na Conferência ({detailTransfer.discrepancies.length})
                  </div>
                  <div className="space-y-1.5 divide-y divide-rose-500/10">
                    {detailTransfer.discrepancies.map(d => (
                      <div key={d.id} className="pt-1.5 flex justify-between items-start">
                        <div>
                          <Badge variant="outline" className="text-[10px] text-rose-700 border-rose-300">
                            {d.discrepancyType} ({d.discrepancyQuantity} un.)
                          </Badge>
                          <div className="text-muted-foreground mt-0.5">{d.reason}</div>
                        </div>
                        <span className="text-[10px] font-mono text-muted-foreground">Status: {d.status}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          )}
        </SheetContent>
      </Sheet>

      {/* Modal de Confirmação de Operações (Aprovação, Cancelamento, Expedição e Recebimento com Conferência) */}
      <Dialog open={!!confirmDialog.type} onOpenChange={(open) => !open && setConfirmDialog({ type: null, transfer: null })}>
        <DialogContent className="sm:max-w-lg">
          <DialogHeader>
            <DialogTitle className="text-base">
              {confirmDialog.type === "APPROVE" && "Aprovar Transferência"}
              {confirmDialog.type === "CANCEL" && "Cancelar Transferência"}
              {confirmDialog.type === "DISPATCH" && "Confirmar Expedição (Despacho)"}
              {confirmDialog.type === "RECEIVE" && "Conferência e Recebimento de Mercadorias"}
            </DialogTitle>
            <DialogDescription className="text-xs">
              {confirmDialog.type === "APPROVE" && "Aprovar a solicitação autoriza a preparação dos produtos e o posterior despacho."}
              {confirmDialog.type === "CANCEL" && "O cancelamento é irreversível e só pode ser realizado antes do despacho físico."}
              {confirmDialog.type === "DISPATCH" && "Ao despachar, o estoque físico sairá da filial de origem e ficará em trânsito até o recebimento no destino."}
              {confirmDialog.type === "RECEIVE" && "Informe as quantidades conferidas. Itens avariados entrarão em quarentena/bloqueio; faltas gerarão divergência."}
            </DialogDescription>
          </DialogHeader>

          {confirmDialog.type === "CANCEL" && (
            <div className="space-y-2 py-2">
              <Label className="text-xs">Justificativa do Cancelamento</Label>
              <Input
                value={cancelReason}
                onChange={e => setCancelReason(e.target.value)}
                placeholder="Informe o motivo do cancelamento..."
                className="text-xs"
              />
            </div>
          )}

          {confirmDialog.type === "RECEIVE" && confirmDialog.transfer && (
            <div className="space-y-3 py-2 max-h-64 overflow-y-auto">
              {confirmDialog.transfer.items.map(item => {
                const conf = receiveConference[item.id] || { received: "0", damaged: "0", shortage: "0" };
                const remainingInTransit = item.dispatchedQuantity - item.receivedQuantity;
                return (
                  <div key={item.id} className="border rounded-md p-2.5 text-xs space-y-2 bg-muted/20">
                    <div className="flex justify-between font-medium">
                      <span>{item.productName || item.productId}</span>
                      <span className="text-muted-foreground">Em trânsito: {remainingInTransit}</span>
                    </div>
                    <div className="grid grid-cols-3 gap-2">
                      <div>
                        <Label className="text-[10px] text-emerald-700 dark:text-emerald-400">Íntegro (Entrada)</Label>
                        <Input
                          type="number"
                          min="0"
                          value={conf.received}
                          onChange={e => setReceiveConference(prev => ({
                            ...prev,
                            [item.id]: { ...conf, received: e.target.value }
                          }))}
                          className="h-7 text-xs"
                        />
                      </div>
                      <div>
                        <Label className="text-[10px] text-amber-700 dark:text-amber-400">Avaria (Bloqueado)</Label>
                        <Input
                          type="number"
                          min="0"
                          value={conf.damaged}
                          onChange={e => setReceiveConference(prev => ({
                            ...prev,
                            [item.id]: { ...conf, damaged: e.target.value }
                          }))}
                          className="h-7 text-xs"
                        />
                      </div>
                      <div>
                        <Label className="text-[10px] text-rose-700 dark:text-rose-400">Falta (Divergência)</Label>
                        <Input
                          type="number"
                          min="0"
                          value={conf.shortage}
                          onChange={e => setReceiveConference(prev => ({
                            ...prev,
                            [item.id]: { ...conf, shortage: e.target.value }
                          }))}
                          className="h-7 text-xs"
                        />
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          )}

          <DialogFooter className="gap-2 sm:gap-0">
            <Button variant="outline" size="sm" onClick={() => setConfirmDialog({ type: null, transfer: null })} className="text-xs">
              Voltar
            </Button>
            <Button
              size="sm"
              onClick={handleAction}
              disabled={dispatchMutation.isPending || receiveMutation.isPending || approveMutation.isPending || cancelMutation.isPending}
              className={cn(
                "text-xs",
                confirmDialog.type === "CANCEL" ? "bg-rose-600 hover:bg-rose-700 text-white" : "bg-primary text-primary-foreground"
              )}
            >
              Confirmar Operação
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
