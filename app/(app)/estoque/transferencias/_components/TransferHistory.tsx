"use client";

import { useState } from "react";
import { format } from "date-fns";
import { Search, Truck, CheckCheck, Box } from "lucide-react";
import { toast } from "sonner";

import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Button } from "@/components/ui/button";
import { 
  Dialog, 
  DialogContent, 
  DialogHeader, 
  DialogTitle, 
  DialogDescription, 
  DialogFooter 
} from "@/components/ui/dialog";

import { 
  useStockTransfers,
  useDispatchStockTransfer,
  useReceiveStockTransfer,
  StockTransferRow
} from "@/hooks/useStockTransfers";

import { usePermissions } from "@/hooks/usePermissions";

const TransferStatusMeta: Record<string, { label: string; badge: string; dispatch: boolean; receive: boolean }> = {
  "DRAFT": { label: "Rascunho", badge: "default", dispatch: false, receive: false },
  "REQUESTED": { label: "Pendente", badge: "secondary", dispatch: true, receive: false },
  "APPROVED": { label: "Aprovada", badge: "outline", dispatch: true, receive: false },
  "DISPATCHED": { label: "Em Trânsito", badge: "bg-blue-600", dispatch: false, receive: true },
  "IN_TRANSIT": { label: "Em Trânsito", badge: "bg-blue-600", dispatch: false, receive: true },
  "PARTIALLY_RECEIVED": { label: "Recebimento Parcial", badge: "bg-yellow-600", dispatch: false, receive: true },
  "RECEIVED": { label: "Recebida", badge: "bg-emerald-600", dispatch: false, receive: false },
  "CANCELED": { label: "Cancelada", badge: "destructive", dispatch: false, receive: false },
  "REJECTED": { label: "Rejeitada", badge: "destructive", dispatch: false, receive: false }
};

export function TransferHistory() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  
  const { can } = usePermissions();
  const canDispatch = can("inventory", "movements.view"); 
  const canReceive = can("inventory", "movements.view");

  const { data, isLoading, isError, refetch } = useStockTransfers({
    page,
    pageSize: 20,
    search
  });

  const dispatchMutation = useDispatchStockTransfer();
  const receiveMutation = useReceiveStockTransfer();

  const [confirmDialog, setConfirmDialog] = useState<{
    type: "DISPATCH" | "RECEIVE" | null;
    transfer: StockTransferRow | null;
  }>({ type: null, transfer: null });

  const [receiveQuantities, setReceiveQuantities] = useState<Record<string, string>>({});

  if (isError) {
    return (
      <div className="p-8 text-center space-y-4">
        <p className="text-red-500">Erro ao carregar transferências.</p>
        <Button variant="outline" onClick={() => refetch()}>Tentar Novamente</Button>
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
    <div className="space-y-4">
      <div className="flex items-center justify-between">
        <div className="relative w-full max-w-sm">
          <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
          <Input 
            type="search" 
            placeholder="Buscar por número..." 
            className="pl-8" 
            value={search}
            onChange={e => setSearch(e.target.value)}
          />
        </div>
      </div>

      <div className="rounded-md border">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Número</TableHead>
              <TableHead>Data</TableHead>
              <TableHead>Origem</TableHead>
              <TableHead>Destino</TableHead>
              <TableHead>Itens / Qtd</TableHead>
              <TableHead>Status</TableHead>
              <TableHead className="text-right">Ações</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              Array.from({ length: 5 }).map((_, i) => (
                <TableRow key={i}>
                  <TableCell><Skeleton className="h-4 w-20" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-48" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-8 w-8 ml-auto" /></TableCell>
                </TableRow>
              ))
            ) : data?.items?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={7} className="h-24 text-center text-muted-foreground">
                  Nenhuma transferência encontrada.
                </TableCell>
              </TableRow>
            ) : (
              data?.items.map((row) => {
                const meta = TransferStatusMeta[row.status] || { label: row.status, badge: "default", dispatch: false, receive: false };
                const totalReq = row.items?.reduce((a, b) => a + b.requestedQuantity, 0) || 0;
                
                return (
                  <TableRow key={row.id}>
                    <TableCell className="font-mono text-xs font-semibold">{row.transferNumber || "S/N"}</TableCell>
                    <TableCell className="whitespace-nowrap text-sm text-muted-foreground">
                      {format(new Date(row.createdAt), "dd/MM/yy HH:mm")}
                    </TableCell>
                    <TableCell>
                      <div className="font-medium text-sm">{row.originBranchId}</div>
                      <div className="text-xs text-muted-foreground truncate w-24">{row.originWarehouseId}</div>
                    </TableCell>
                    <TableCell>
                      <div className="font-medium text-sm">{row.destinationBranchId}</div>
                      <div className="text-xs text-muted-foreground truncate w-24">{row.destinationWarehouseId}</div>
                    </TableCell>
                    <TableCell>
                      <div className="flex items-center text-sm font-medium gap-1">
                        <Box className="w-4 h-4 text-muted-foreground" /> {row.items?.length || 0} unid. ({totalReq} vol.)
                      </div>
                    </TableCell>
                    <TableCell>
                      <Badge className={meta.badge !== "default" && meta.badge !== "secondary" && meta.badge !== "outline" && meta.badge !== "destructive" ? meta.badge + " text-white" : ""} variant={meta.badge as any}>
                        {meta.label}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-right">
                      <div className="flex justify-end gap-2">
                        {meta.dispatch && canDispatch && (
                          <Button 
                            variant="outline" 
                            size="sm" 
                            title="Despachar Itens"
                            onClick={() => setConfirmDialog({ type: "DISPATCH", transfer: row })}
                          >
                            <Truck className="h-4 w-4 mr-1" /> Despachar
                          </Button>
                        )}
                        {meta.receive && canReceive && (
                          <Button 
                            variant="default" 
                            size="sm" 
                            title="Receber Itens"
                            onClick={() => handleOpenReceive(row)}
                          >
                            <CheckCheck className="h-4 w-4 mr-1" /> Receber
                          </Button>
                        )}
                      </div>
                    </TableCell>
                  </TableRow>
                );
              })
            )}
          </TableBody>
        </Table>
      </div>
      
      {data && data.total > data.pageSize && (
        <div className="flex items-center justify-end space-x-2 py-4">
          <Button variant="outline" size="sm" onClick={() => setPage(p => Math.max(1, p - 1))} disabled={page === 1}>
            Anterior
          </Button>
          <div className="text-sm text-muted-foreground">Página {page} de {Math.ceil(data.total / data.pageSize)}</div>
          <Button variant="outline" size="sm" onClick={() => setPage(p => p + 1)} disabled={page >= Math.ceil(data.total / data.pageSize)}>
            Próxima
          </Button>
        </div>
      )}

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
    </div>
  );
}
