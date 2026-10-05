"use client";

import { useState, useMemo } from "react";
import { ArrowLeftRight, Search, RefreshCcw, AlertTriangle, Truck, CheckCheck, Box } from "lucide-react";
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
import { 
  Sheet, 
  SheetContent, 
  SheetDescription, 
  SheetHeader, 
  SheetTitle 
} from "@/components/ui/sheet";
import { 
  Dialog, 
  DialogContent, 
  DialogHeader, 
  DialogTitle, 
  DialogDescription, 
  DialogFooter 
} from "@/components/ui/dialog";
import { cn } from "@/lib/utils";

import { usePermissions } from "@/hooks/usePermissions";
import { 
  useStockTransfers,
  useDispatchStockTransfer,
  useReceiveStockTransfer,
  StockTransferRow
} from "@/hooks/useStockTransfers";

import { TransferForm } from "./_components/TransferForm";

const TransferStatusMeta: Record<string, { label: string; badge: string; dispatch: boolean; receive: boolean }> = {
  "DRAFT": { label: "Rascunho", badge: "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300", dispatch: false, receive: false },
  "REQUESTED": { label: "Pendente", badge: "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300", dispatch: true, receive: false },
  "APPROVED": { label: "Aprovada", badge: "bg-blue-500/15 text-blue-700 dark:text-blue-300", dispatch: true, receive: false },
  "DISPATCHED": { label: "Em Trânsito", badge: "bg-indigo-500/15 text-indigo-700 dark:text-indigo-300", dispatch: false, receive: true },
  "IN_TRANSIT": { label: "Em Trânsito", badge: "bg-indigo-500/15 text-indigo-700 dark:text-indigo-300", dispatch: false, receive: true },
  "PARTIALLY_RECEIVED": { label: "Recebimento Parcial", badge: "bg-yellow-500/15 text-yellow-700 dark:text-yellow-300", dispatch: false, receive: true },
  "RECEIVED": { label: "Recebida", badge: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300", dispatch: false, receive: false },
  "CANCELED": { label: "Cancelada", badge: "bg-rose-500/12 text-rose-700 dark:text-rose-300", dispatch: false, receive: false },
  "REJECTED": { label: "Rejeitada", badge: "bg-rose-500/12 text-rose-700 dark:text-rose-300", dispatch: false, receive: false }
};

export default function EstoqueTransferenciasPage() {
  const [isSheetOpen, setIsSheetOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  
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

  const [confirmDialog, setConfirmDialog] = useState<{
    type: "DISPATCH" | "RECEIVE" | null;
    transfer: StockTransferRow | null;
  }>({ type: null, transfer: null });

  const [receiveQuantities, setReceiveQuantities] = useState<Record<string, string>>({});

  const kpis: KpiItem[] = useMemo(() => {
    const inTransit = items.filter(x => x.status === "DISPATCHED" || x.status === "IN_TRANSIT" || x.status === "PARTIALLY_RECEIVED").length;
    const pending = items.filter(x => x.status === "REQUESTED" || x.status === "APPROVED").length;
    const received = items.filter(x => x.status === "RECEIVED").length;

    return [
      {
        id: "trans-total",
        label: "Total Transferências",
        value: String(data?.total ?? 0),
        trend: "neutral",
        comparisonLabel: "Total filtrado",
        comparisonValue: "Registros encontrados"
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
        label: "Pendentes",
        value: String(pending),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Aguardando despacho"
      },
      {
        id: "trans-received",
        label: "Concluídas",
        value: String(received),
        trend: "positive",
        comparisonLabel: "Na página atual",
        comparisonValue: "Totalmente recebidas"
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
    const defaultQtys: Record<string, string> = {};
    transfer.items?.forEach(i => {
      const remaining = i.dispatchedQuantity - i.receivedQuantity;
      defaultQtys[i.id] = remaining > 0 ? String(remaining) : "0";
    });
    setReceiveQuantities(defaultQtys);
    setConfirmDialog({ type: "RECEIVE", transfer });
  };

  const handleAction = async () => {
    const { type, transfer } = confirmDialog;
    if (!type || !transfer) return;

    if (type === "DISPATCH") {
      dispatchMutation.mutate(
        { transferId: transfer.id, notes: "Despachado via sistema" },
        {
          onSuccess: () => {
            toast.success("Transferência despachada com sucesso.");
            setConfirmDialog({ type: null, transfer: null });
            refetch();
          },
          onError: (err: any) => {
            toast.error("Erro ao despachar", { description: err.message });
          }
        }
      );
    } else {
      const itemsToReceive = Object.keys(receiveQuantities).map(id => ({
        transferItemId: id,
        receivedQuantity: parseFloat(receiveQuantities[id] || "0")
      })).filter(x => x.receivedQuantity > 0);

      if (itemsToReceive.length === 0) {
        toast.error("Informe pelo menos um item com quantidade > 0 para receber.");
        return;
      }

      receiveMutation.mutate(
        { transferId: transfer.id, items: itemsToReceive },
        {
          onSuccess: () => {
            toast.success("Transferência atualizada (Recebimento).");
            setConfirmDialog({ type: null, transfer: null });
            refetch();
          },
          onError: (err: any) => {
            toast.error("Erro ao receber", { description: err.message });
          }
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
            subtitle="Solicite e monitore o envio de produtos entre diferentes filiais e depósitos."
            actions={
              canCreate ? (
                <Button onClick={() => setIsSheetOpen(true)} className="h-10">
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
                  placeholder="Buscar por número..."
                  className="pl-9 h-10 bg-background/50"
                />
              </div>

              <Button variant="outline" className="sm:ml-auto h-10" onClick={() => refetch()} disabled={isLoading}>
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
                  <Button variant="outline" onClick={() => refetch()} disabled={isLoading}>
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
                render: (row: StockTransferRow) => <span className="font-mono text-xs font-semibold">{row.transferNumber || "S/N"}</span>
              },
              {
                key: "date",
                header: "Data",
                render: (row: StockTransferRow) => (
                  <span className="whitespace-nowrap tabular-nums text-muted-foreground">
                    {format(new Date(row.createdAt), "dd/MM/yy HH:mm")}
                  </span>
                )
              },
              {
                key: "origin",
                header: "Origem",
                render: (row: StockTransferRow) => (
                  <div className="min-w-0">
                    <div className="font-semibold text-foreground truncate max-w-[150px]">{row.originBranchId}</div>
                    <div className="text-xs text-muted-foreground truncate max-w-[150px]">{row.originWarehouseId}</div>
                  </div>
                )
              },
              {
                key: "destination",
                header: "Destino",
                render: (row: StockTransferRow) => (
                  <div className="min-w-0">
                    <div className="font-semibold text-foreground truncate max-w-[150px]">{row.destinationBranchId}</div>
                    <div className="text-xs text-muted-foreground truncate max-w-[150px]">{row.destinationWarehouseId}</div>
                  </div>
                )
              },
              {
                key: "items",
                header: "Itens / Qtd",
                render: (row: StockTransferRow) => {
                  const totalReq = row.items?.reduce((a, b) => a + b.requestedQuantity, 0) || 0;
                  return (
                    <div className="flex items-center font-medium gap-1 text-foreground">
                      <Box className="w-4 h-4 text-muted-foreground" /> {row.items?.length || 0} unid. <span className="text-muted-foreground">({totalReq} vol.)</span>
                    </div>
                  );
                }
              },
              {
                key: "status",
                header: "Status",
                render: (row: StockTransferRow) => {
                  const meta = TransferStatusMeta[row.status] || { label: row.status, badge: "bg-zinc-500/12 text-zinc-700", dispatch: false, receive: false };
                  return (
                    <Badge variant="secondary" className={cn("rounded-full px-2.5 py-1 text-[12px] font-semibold", meta.badge)}>
                      {meta.label}
                    </Badge>
                  );
                }
              },
              {
                key: "actions",
                header: "",
                render: (row: StockTransferRow) => {
                  const meta = TransferStatusMeta[row.status] || { label: row.status, badge: "bg-zinc-500/12 text-zinc-700", dispatch: false, receive: false };
                  return (
                    <div className="flex justify-end gap-2">
                      {meta.dispatch && canDispatch && (
                        <Button variant="outline" size="sm" title="Despachar Itens" onClick={() => setConfirmDialog({ type: "DISPATCH", transfer: row })}>
                          <Truck className="h-4 w-4 mr-1" /> Despachar
                        </Button>
                      )}
                      {meta.receive && canReceive && (
                        <Button variant="default" size="sm" title="Receber Itens" onClick={() => handleOpenReceive(row)}>
                          <CheckCheck className="h-4 w-4 mr-1" /> Receber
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
            Exibindo {items.length} de {data?.total ?? 0} itens na página {page}.
          </p>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={isLoading || page <= 1}>
              Anterior
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={() => setPage((p) => p + 1)}
              disabled={isLoading || Boolean(data && page * (data.pageSize || 50) >= data.total)}
            >
              Próxima
            </Button>
          </div>
        </div>
      </RegistryPageLayout>

      <Dialog open={isSheetOpen} onOpenChange={setIsSheetOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30">
            <DialogTitle className="text-xl">Nova Solicitação de Transferência</DialogTitle>
            <DialogDescription>
              Solicite o envio de produtos de uma filial para outra. A mercadoria entrará em trânsito até ser recebida.
            </DialogDescription>
          </DialogHeader>
          
          {isSheetOpen && (
            <TransferForm 
              onSuccess={() => {
                setIsSheetOpen(false);
                refetch();
              }}
              onCancel={() => setIsSheetOpen(false)}
            />
          )}
        </DialogContent>
      </Dialog>

      <Dialog open={!!confirmDialog.type} onOpenChange={(o) => !o && setConfirmDialog({ type: null, transfer: null })}>
        <DialogContent className="sm:max-w-[600px]">
          <DialogHeader>
            <DialogTitle>
              {confirmDialog.type === "DISPATCH" ? "Despachar Transferência" : "Receber Transferência Parcial/Total"}
            </DialogTitle>
            <DialogDescription>
              {confirmDialog.type === "DISPATCH" 
                ? "Esta ação iniciará o trânsito da mercadoria. O backend processará os itens requisitados."
                : "Informe a quantidade recebida AGORA para cada item. Valores zerados serão ignorados."}
            </DialogDescription>
          </DialogHeader>
          
          {confirmDialog.type === "RECEIVE" && confirmDialog.transfer && (
            <div className="space-y-4 py-4 max-h-[60vh] overflow-y-auto">
              {confirmDialog.transfer.items?.map(item => {
                const remaining = item.dispatchedQuantity - item.receivedQuantity;
                return (
                  <div key={item.id} className="grid grid-cols-4 gap-2 items-center p-2 border rounded-md">
                    <div className="col-span-2 text-sm font-medium">Item: {item.productId.split('-')[0]}</div>
                    <div className="text-xs text-muted-foreground text-center">
                      Restante: {remaining > 0 ? remaining : 0}
                    </div>
                    <div>
                      <Input 
                        type="number" 
                        step="0.01" 
                        max={remaining}
                        className="h-8 text-right"
                        value={receiveQuantities[item.id] || ""}
                        onChange={e => setReceiveQuantities(prev => ({ ...prev, [item.id]: e.target.value }))}
                      />
                    </div>
                  </div>
                );
              })}
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" onClick={() => setConfirmDialog({ type: null, transfer: null })}>
              Cancelar
            </Button>
            <Button 
              variant="default" 
              onClick={handleAction}
              disabled={dispatchMutation.isPending || receiveMutation.isPending}
            >
              {dispatchMutation.isPending || receiveMutation.isPending ? "Processando..." : "Confirmar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
