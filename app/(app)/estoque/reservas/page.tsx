"use client";

import { useState, useMemo } from "react";
import { Plus, Search, RefreshCcw, AlertTriangle, Unlock, CheckCircle } from "lucide-react";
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
  useStockReservations, 
  useReleaseStockReservation,
  useConsumeStockReservation,
  StockReservationRow
} from "@/hooks/useStockReservations";

import { ReservationForm } from "./_components/ReservationForm";

const ReservationStatusMeta: Record<string, { label: string; badge: string }> = {
  "ACTIVE": { label: "Ativa", badge: "bg-blue-500/15 text-blue-700 dark:text-blue-300" },
  "CONSUMED": { label: "Consumida", badge: "bg-emerald-500/15 text-emerald-700 dark:text-emerald-300" },
  "PARTIALLY_CONSUMED": { label: "Parcialmente Consumida", badge: "bg-yellow-500/15 text-yellow-700 dark:text-yellow-300" },
  "RELEASED": { label: "Liberada", badge: "bg-zinc-500/12 text-zinc-700 dark:text-zinc-300" },
  "EXPIRED": { label: "Expirada", badge: "bg-rose-500/12 text-rose-700 dark:text-rose-300" }
};

export default function EstoqueReservasPage() {
  const [isSheetOpen, setIsSheetOpen] = useState(false);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  
  const { can } = usePermissions();
  const canView = can("inventory", "movements.view") || can("inventory", "view");
  const canCreate = can("inventory", "movements.view");
  const canRelease = can("inventory", "movements.view");
  const canConsume = can("inventory", "movements.view");

  const { data, isLoading, isError, refetch } = useStockReservations({
    page,
    pageSize: 50,
    referenceType: search
  });

  const items = useMemo(() => data?.items ?? [], [data?.items]);

  const releaseMutation = useReleaseStockReservation("");
  const consumeMutation = useConsumeStockReservation("");

  const [confirmDialog, setConfirmDialog] = useState<{
    type: "RELEASE" | "CONSUME" | null;
    reservation: StockReservationRow | null;
  }>({ type: null, reservation: null });

  const [actionQuantity, setActionQuantity] = useState<string>("");

  const kpis: KpiItem[] = useMemo(() => {
    const totalReserved = items.reduce((acc, x) => acc + x.quantity, 0);
    const activeCount = items.filter(x => x.status === "ACTIVE" || x.status === "PARTIALLY_CONSUMED").length;
    const consumedCount = items.filter(x => x.status === "CONSUMED").length;

    return [
      {
        id: "res-total",
        label: "Total de Reservas",
        value: String(data?.total ?? 0),
        trend: "neutral",
        comparisonLabel: "Total filtrado",
        comparisonValue: "Registros encontrados"
      },
      {
        id: "res-active",
        label: "Reservas Ativas",
        value: String(activeCount),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Aguardando consumo"
      },
      {
        id: "res-consumed",
        label: "Consumidas",
        value: String(consumedCount),
        trend: "positive",
        comparisonLabel: "Na página atual",
        comparisonValue: "Consumo integral"
      },
      {
        id: "res-qty",
        label: "Qtd Reservada",
        value: String(totalReserved),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Soma das quantidades"
      }
    ];
  }, [items, data?.total]);

  if (!canView) {
    return (
      <div className="flex flex-col items-center justify-center h-[60vh] space-y-4">
        <h2 className="text-2xl font-bold text-foreground">Acesso Negado</h2>
        <p className="text-muted-foreground">Você não possui permissão para visualizar reservas de estoque.</p>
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
    <>
      <RegistryPageLayout
        header={
          <RegistryHeader
            title="Reservas de Estoque"
            subtitle="Gerencie quantidades de produtos reservados para clientes ou finalidades específicas."
            actions={
              canCreate ? (
                <Button onClick={() => setIsSheetOpen(true)} className="h-10">
                  <Plus className="mr-2 h-4 w-4" /> Nova reserva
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
                  placeholder="Buscar por tipo de referência..."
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
                <p className="mt-1 text-rose-700/80 dark:text-rose-200/80">Ocorreu um erro ao buscar o histórico de reservas.</p>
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
                key: "reference",
                header: "Referência",
                render: (row: StockReservationRow) => (
                  <div className="min-w-0">
                    <div className="font-mono text-xs font-semibold">{row.referenceType}</div>
                    {row.referenceId && <div className="text-xs text-muted-foreground truncate max-w-[120px]">{row.referenceId}</div>}
                  </div>
                )
              },
              {
                key: "date",
                header: "Data",
                render: (row: StockReservationRow) => (
                  <span className="whitespace-nowrap tabular-nums text-muted-foreground">
                    {format(new Date(row.createdAt), "dd/MM/yy HH:mm")}
                  </span>
                )
              },
              {
                key: "branch",
                header: "Filial / Depósito",
                render: (row: StockReservationRow) => (
                  <div className="min-w-0">
                    <div className="font-semibold text-foreground truncate max-w-[150px]">{row.branchId}</div>
                    <div className="text-xs text-muted-foreground truncate max-w-[150px]">{row.warehouseId}</div>
                  </div>
                )
              },
              {
                key: "product",
                header: "Produto",
                render: (row: StockReservationRow) => (
                  <div className="min-w-0">
                    <div className="font-semibold text-foreground truncate max-w-[150px]">{row.productId}</div>
                    {row.productVariantId && <div className="text-xs text-muted-foreground truncate max-w-[150px]">Var: {row.productVariantId}</div>}
                  </div>
                )
              },
              {
                key: "total",
                header: "Total",
                render: (row: StockReservationRow) => <span className="tabular-nums font-semibold text-foreground">{row.quantity}</span>
              },
              {
                key: "consumed",
                header: "Consumido",
                render: (row: StockReservationRow) => <span className="tabular-nums font-semibold text-emerald-600 dark:text-emerald-400">{row.consumedQuantity}</span>
              },
              {
                key: "released",
                header: "Liberado",
                render: (row: StockReservationRow) => <span className="tabular-nums font-semibold text-muted-foreground">{row.releasedQuantity}</span>
              },
              {
                key: "status",
                header: "Status",
                render: (row: StockReservationRow) => {
                  const meta = ReservationStatusMeta[row.status] || { label: row.status, badge: "bg-zinc-500/12 text-zinc-700" };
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
                render: (row: StockReservationRow) => {
                  const remaining = row.quantity - row.consumedQuantity - row.releasedQuantity;
                  if ((row.status !== "ACTIVE" && row.status !== "PARTIALLY_CONSUMED") || remaining <= 0) return null;

                  return (
                    <div className="flex justify-end gap-2">
                      {canRelease && (
                        <Button variant="outline" size="sm" title="Liberar/Devolver" onClick={() => handleOpenAction("RELEASE", row)}>
                          <Unlock className="h-4 w-4" />
                        </Button>
                      )}
                      {canConsume && (
                        <Button variant="default" size="sm" title="Consumir Reserva" onClick={() => handleOpenAction("CONSUME", row)}>
                          <CheckCircle className="h-4 w-4" />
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
            emptyMessage="Nenhuma reserva encontrada para os filtros informados."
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
            <DialogTitle className="text-xl">Nova Reserva Manual</DialogTitle>
            <DialogDescription>
              Reserve quantidades de produtos para clientes ou finalidades específicas.
            </DialogDescription>
          </DialogHeader>
          
          {isSheetOpen && (
            <ReservationForm 
              onSuccess={() => {
                setIsSheetOpen(false);
                refetch();
              }}
              onCancel={() => setIsSheetOpen(false)}
            />
          )}
        </DialogContent>
      </Dialog>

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
    </>
  );
}
