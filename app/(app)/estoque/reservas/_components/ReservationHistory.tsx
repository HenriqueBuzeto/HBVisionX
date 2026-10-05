"use client";

import { useState } from "react";
import { format } from "date-fns";
import { Search, Unlock, CheckCircle } from "lucide-react";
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
  useStockReservations, 
  useReleaseStockReservation,
  useConsumeStockReservation,
  StockReservationRow
} from "@/hooks/useStockReservations";

import { usePermissions } from "@/hooks/usePermissions";

const ReservationStatusMeta: Record<string, { label: string; badge: string }> = {
  "ACTIVE": { label: "Ativa", badge: "bg-blue-600" },
  "CONSUMED": { label: "Consumida", badge: "bg-emerald-600" },
  "PARTIALLY_CONSUMED": { label: "Parcialmente Consumida", badge: "bg-yellow-600" },
  "RELEASED": { label: "Liberada", badge: "secondary" },
  "EXPIRED": { label: "Expirada", badge: "destructive" }
};

export function ReservationHistory() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  
  const { can } = usePermissions();
  const canRelease = can("inventory", "movements.view");
  const canConsume = can("inventory", "movements.view");

  const { data, isLoading, isError, refetch } = useStockReservations({
    page,
    pageSize: 20,
    referenceType: search
  });

  const releaseMutation = useReleaseStockReservation("");
  const consumeMutation = useConsumeStockReservation("");

  const [confirmDialog, setConfirmDialog] = useState<{
    type: "RELEASE" | "CONSUME" | null;
    reservation: StockReservationRow | null;
  }>({ type: null, reservation: null });

  const [actionQuantity, setActionQuantity] = useState<string>("");

  if (isError) {
    return (
      <div className="p-8 text-center space-y-4">
        <p className="text-red-500">Erro ao carregar o histórico de reservas.</p>
        <Button variant="outline" onClick={() => refetch()}>Tentar Novamente</Button>
      </div>
    );
  }

  const handleOpenAction = (type: "RELEASE" | "CONSUME", reservation: StockReservationRow) => {
    const remaining = reservation.quantity - reservation.consumedQuantity - reservation.releasedQuantity;
    setActionQuantity(String(remaining > 0 ? remaining : 0));
    setConfirmDialog({ type, reservation });
  };

  const handleAction = async () => {
    const { type, reservation } = confirmDialog;
    if (!type || !reservation) return;

    const remaining = reservation.quantity - reservation.consumedQuantity - reservation.releasedQuantity;
    const qtyNum = parseFloat(actionQuantity);

    if (isNaN(qtyNum) || qtyNum <= 0 || qtyNum > remaining) {
      toast.error(`Informe uma quantidade válida entre 0.01 e ${remaining}`);
      return;
    }

    if (type === "RELEASE") {
      releaseMutation.mutate(
        { reservationId: reservation.id, quantityToRelease: qtyNum },
        {
          onSuccess: () => {
            toast.success("Reserva liberada com sucesso.");
            setConfirmDialog({ type: null, reservation: null });
            refetch();
          },
          onError: (err: any) => {
            toast.error("Erro ao liberar reserva", { description: err.message });
          }
        }
      );
    } else {
      consumeMutation.mutate(
        { 
          reservationId: reservation.id,
          quantityToConsume: qtyNum,
          consumerReferenceType: "MANUAL",
          consumerReferenceId: "00000000-0000-0000-0000-000000000000" // Requires Guid
        },
        {
          onSuccess: () => {
            toast.success("Reserva consumida com sucesso.");
            setConfirmDialog({ type: null, reservation: null });
            refetch();
          },
          onError: (err: any) => {
            toast.error("Erro ao consumir reserva", { description: err.message });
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
            placeholder="Buscar por tipo de referência..." 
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
              <TableHead>Referência</TableHead>
              <TableHead>Data</TableHead>
              <TableHead>Filial / Depósito</TableHead>
              <TableHead>Produto</TableHead>
              <TableHead className="text-right">Total</TableHead>
              <TableHead className="text-right">Consumido</TableHead>
              <TableHead className="text-right">Liberado</TableHead>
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
                  <TableCell><Skeleton className="h-4 w-48" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-12 ml-auto" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-8 w-8 ml-auto" /></TableCell>
                </TableRow>
              ))
            ) : data?.items?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={9} className="h-24 text-center text-muted-foreground">
                  Nenhuma reserva encontrada.
                </TableCell>
              </TableRow>
            ) : (
              data?.items.map((row) => {
                const meta = ReservationStatusMeta[row.status] || { label: row.status, badge: "default" };
                const remaining = row.quantity - row.consumedQuantity - row.releasedQuantity;

                return (
                  <TableRow key={row.id}>
                    <TableCell>
                      <div className="font-mono text-xs font-semibold">{row.referenceType}</div>
                      {row.referenceId && <div className="text-xs text-muted-foreground truncate w-24">{row.referenceId}</div>}
                    </TableCell>
                    <TableCell className="whitespace-nowrap text-sm text-muted-foreground">
                      {format(new Date(row.createdAt), "dd/MM/yy HH:mm")}
                    </TableCell>
                    <TableCell>
                      <div className="font-medium text-sm">{row.branchId}</div>
                      <div className="text-xs text-muted-foreground truncate w-24">{row.warehouseId}</div>
                    </TableCell>
                    <TableCell>
                      <div className="font-medium text-sm">{row.productId}</div>
                      {row.productVariantId && <div className="text-xs text-muted-foreground">Var: {row.productVariantId}</div>}
                    </TableCell>
                    <TableCell className="text-right font-medium text-blue-600 dark:text-blue-400">
                      {row.quantity}
                    </TableCell>
                    <TableCell className="text-right font-medium text-emerald-600 dark:text-emerald-400">
                      {row.consumedQuantity}
                    </TableCell>
                    <TableCell className="text-right font-medium text-muted-foreground">
                      {row.releasedQuantity}
                    </TableCell>
                    <TableCell>
                      <Badge className={meta.badge !== "default" && meta.badge !== "secondary" && meta.badge !== "outline" && meta.badge !== "destructive" ? meta.badge + " text-white" : ""} variant={meta.badge as any}>
                        {meta.label}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-right">
                      <div className="flex justify-end gap-2">
                        {(row.status === "ACTIVE" || row.status === "PARTIALLY_CONSUMED") && remaining > 0 && (
                          <>
                            {canRelease && (
                              <Button 
                                variant="outline" 
                                size="sm" 
                                title="Liberar/Devolver"
                                onClick={() => handleOpenAction("RELEASE", row)}
                              >
                                <Unlock className="h-4 w-4" />
                              </Button>
                            )}
                            {canConsume && (
                              <Button 
                                variant="default" 
                                size="sm" 
                                title="Consumir Reserva"
                                onClick={() => handleOpenAction("CONSUME", row)}
                              >
                                <CheckCircle className="h-4 w-4" />
                              </Button>
                            )}
                          </>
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

      {/* Confirmation Dialog */}
      <Dialog open={!!confirmDialog.type} onOpenChange={(o) => !o && setConfirmDialog({ type: null, reservation: null })}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>
              {confirmDialog.type === "RELEASE" ? "Liberar Reserva" : "Consumir Reserva"}
            </DialogTitle>
            <DialogDescription>
              {confirmDialog.type === "RELEASE" 
                ? "Devolver a quantidade selecionada para o estoque disponível." 
                : "Consumir a quantidade selecionada do estoque de forma definitiva."}
            </DialogDescription>
          </DialogHeader>
          
          <div className="space-y-4 py-4">
            <div className="space-y-2">
              <label className="text-sm font-medium">
                Quantidade a {confirmDialog.type === "RELEASE" ? "Liberar" : "Consumir"}
              </label>
              <Input 
                type="number" 
                step="0.01" 
                value={actionQuantity}
                onChange={e => setActionQuantity(e.target.value)}
                placeholder="Ex: 5"
              />
              <p className="text-xs text-muted-foreground">
                Quantidade máxima permitida: {confirmDialog.reservation ? (confirmDialog.reservation.quantity - confirmDialog.reservation.consumedQuantity - confirmDialog.reservation.releasedQuantity) : 0}
              </p>
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setConfirmDialog({ type: null, reservation: null })}>
              Cancelar
            </Button>
            <Button 
              variant="default" 
              onClick={handleAction}
              disabled={releaseMutation.isPending || consumeMutation.isPending}
            >
              {releaseMutation.isPending || consumeMutation.isPending ? "Processando..." : "Confirmar"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
