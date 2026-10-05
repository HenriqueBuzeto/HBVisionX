"use client";

import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Clock,
  CheckCircle2,
  AlertTriangle,
  Tv,
  RefreshCw,
  Search,
  Glasses
} from "lucide-react";
import { toast } from "sonner";
import Link from "next/link";
import type { OpticalServiceOrderDetail, ServiceOrderStatus } from "@/features/optical-service-orders/types";

const KANBAN_COLUMNS: { key: ServiceOrderStatus; label: string; bg: string; text: string }[] = [
  { key: "DRAFT", label: "Rascunho / Novo", bg: "bg-zinc-100 dark:bg-zinc-900", text: "text-zinc-700 dark:text-zinc-300" },
  { key: "AWAITING_FRAME", label: "Aguard. Armação", bg: "bg-amber-500/10", text: "text-amber-700 dark:text-amber-300" },
  { key: "READY_FOR_LAB", label: "Aguard. Lab", bg: "bg-blue-500/10", text: "text-blue-700 dark:text-blue-300" },
  { key: "SENT_TO_LAB", label: "No Laboratório", bg: "bg-purple-500/10", text: "text-purple-700 dark:text-purple-300" },
  { key: "IN_INSPECTION", label: "Conferência", bg: "bg-indigo-500/10", text: "text-indigo-700 dark:text-indigo-300" },
  { key: "READY_FOR_DELIVERY", label: "Pronto p/ Retirada", bg: "bg-emerald-500/10", text: "text-emerald-700 dark:text-emerald-300" }
];

export default function OpticalAssemblyKanbanPage() {
  const [search, setSearch] = useState("");
  const queryClient = useQueryClient();
  const branchId = "00000000-0000-0000-0000-000000000000";

  const [inspectionModalOpen, setInspectionModalOpen] = useState(false);
  const [selectedOsForInspection, setSelectedOsForInspection] = useState<OpticalServiceOrderDetail | null>(null);

  const { data: orders = [], isLoading, refetch } = useQuery<OpticalServiceOrderDetail[]>({
    queryKey: ["optical-kanban-orders", branchId],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail[]>(`/api/v1/branches/${branchId}/optical-service-orders`, {
        query: { pageSize: "100" }
      });
    }
  });

  const inspectionMutation = useMutation({
    mutationFn: async ({ id, version, outcome, notes }: { id: string; version: number; outcome: string; notes: string }) => {
      return await apiFetch(`/api/v1/branches/${branchId}/optical-service-orders/${id}/inspections`, {
        method: "POST",
        body: { version, outcome, notes }
      });
    },
    onSuccess: () => {
      toast.success("Inspeção de qualidade registrada!");
      setInspectionModalOpen(false);
      void queryClient.invalidateQueries({ queryKey: ["optical-kanban-orders"] });
    },
    onError: (err: any) => {
      toast.error(err?.message || "Erro ao registrar inspeção.");
    }
  });

  const filteredOrders = orders.filter(os => {
    if (!search.trim()) return true;
    const term = search.toLowerCase();
    return os.orderNumber.toLowerCase().includes(term) || os.customer.name.toLowerCase().includes(term);
  });

  return (
    <div className="space-y-6 p-8 pt-6">
      <Breadcrumbs items={[{ label: "Comercial", href: "/comercial/ordens-servico" }, { label: "Montagem & Laboratório" }]} />

      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <PageTitle
          title="Esteira de Montagem & Laboratório"
          description="Acompanhamento kanban em tempo real conectado à state machine oficial."
        />
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => void refetch()}>
            <RefreshCw className="mr-2 h-4 w-4" /> Atualizar
          </Button>
          <Link href="/comercial/montagem/tv" target="_blank">
            <Button size="sm" className="bg-indigo-600 text-white hover:bg-indigo-700">
              <Tv className="mr-2 h-4 w-4" /> Modo TV Oficina
            </Button>
          </Link>
        </div>
      </div>

      <div className="flex items-center gap-4">
        <div className="relative flex-1">
          <Search className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
          <Input
            placeholder="Filtrar kanban por OS # ou cliente..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="pl-9 bg-background/50"
          />
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-6 overflow-x-auto min-h-[600px]">
        {KANBAN_COLUMNS.map((col) => {
          const colOrders = filteredOrders.filter(o => o.status === col.key);
          return (
            <div key={col.key} className="flex flex-col rounded-xl bg-card/40 p-3 ring-1 ring-border/60 backdrop-blur-sm">
              <div className="mb-3 flex items-center justify-between">
                <span className={`rounded-lg px-2.5 py-1 text-xs font-bold ${col.bg} ${col.text}`}>
                  {col.label}
                </span>
                <span className="text-xs font-bold text-muted-foreground">{colOrders.length}</span>
              </div>

              <div className="flex-1 space-y-3">
                {colOrders.length === 0 ? (
                  <div className="grid h-24 place-items-center rounded-lg border border-dashed border-border/40 text-xs text-muted-foreground">
                    Nenhuma OS
                  </div>
                ) : (
                  colOrders.map((os) => (
                    <Card key={os.id} className="p-3 border-border/60 bg-card hover:shadow-md transition-all space-y-2">
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-xs font-bold text-foreground">#{os.orderNumber}</span>
                        {os.saleId ? (
                          <Badge className="bg-emerald-600/15 text-emerald-700 text-[10px] py-0">Paga</Badge>
                        ) : (
                          <Badge variant="outline" className="text-[10px] py-0">Não Faturada</Badge>
                        )}
                      </div>

                      <div>
                        <p className="text-xs font-bold text-foreground truncate">{os.customer.name}</p>
                        <p className="text-[11px] text-muted-foreground">Armação: {os.frame?.brand || "Própria"}</p>
                        <p className="text-[11px] text-muted-foreground">Lab: {os.labTracking?.externalOrderNumber || "Interno"}</p>
                      </div>

                      <div className="flex items-center justify-between text-[10px] text-muted-foreground pt-1 border-t border-border/40">
                        <span className="flex items-center gap-1"><Clock className="h-3 w-3" /> v{os.version}</span>
                        <div className="flex items-center gap-1">
                          <Link href={`/comercial/ordens-servico/${os.id}`}>
                            <Button variant="ghost" size="icon" className="h-6 w-6" title="Ver Detalhes">
                              <Glasses className="h-3.5 w-3.5" />
                            </Button>
                          </Link>
                          {col.key === "IN_INSPECTION" && (
                            <Button
                              variant="outline"
                              size="sm"
                              className="h-6 text-[10px] px-2 bg-indigo-50 border-indigo-200 text-indigo-700"
                              onClick={() => {
                                setSelectedOsForInspection(os);
                                setInspectionModalOpen(true);
                              }}
                            >
                              Inspecionar
                            </Button>
                          )}
                        </div>
                      </div>
                    </Card>
                  ))
                )}
              </div>
            </div>
          );
        })}
      </div>

      <Dialog open={inspectionModalOpen} onOpenChange={setInspectionModalOpen}>
        <DialogContent className="sm:max-w-[450px]">
          <DialogHeader>
            <DialogTitle>Inspeção de Qualidade Óptica</DialogTitle>
            <DialogDescription>
              Conferência dos parâmetros para a OS #{selectedOsForInspection?.orderNumber}.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-2">
            <div className="rounded-lg bg-muted/40 p-3 text-xs space-y-1">
              <p><strong>Paciente:</strong> {selectedOsForInspection?.customer.name}</p>
              <p><strong>DNP OD/OE:</strong> {selectedOsForInspection?.measurements?.dnpRight}/{selectedOsForInspection?.measurements?.dnpLeft} mm</p>
            </div>

            <div className="space-y-2">
              <label className="text-xs font-bold uppercase tracking-wider text-muted-foreground">Resultado da Conferência</label>
              <div className="grid grid-cols-2 gap-2">
                <Button
                  variant="outline"
                  className="border-emerald-500 text-emerald-600 hover:bg-emerald-50"
                  onClick={() => {
                    if (selectedOsForInspection) {
                      inspectionMutation.mutate({
                        id: selectedOsForInspection.id,
                        version: selectedOsForInspection.version,
                        outcome: "APPROVED",
                        notes: "Inspeção aprovada no checklist"
                      });
                    }
                  }}
                >
                  <CheckCircle2 className="mr-2 h-4 w-4" /> Aprovado
                </Button>
                <Button
                  variant="outline"
                  className="border-red-500 text-red-600 hover:bg-red-50"
                  onClick={() => {
                    if (selectedOsForInspection) {
                      inspectionMutation.mutate({
                        id: selectedOsForInspection.id,
                        version: selectedOsForInspection.version,
                        outcome: "REWORK_REQUIRED",
                        notes: "Inconformidade detectada na conferência"
                      });
                    }
                  }}
                >
                  <AlertTriangle className="mr-2 h-4 w-4" /> Refazer (Remake)
                </Button>
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
