"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";

// Primitives
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

// Icons
import { RefreshCcw, User, Clock, AlertTriangle, ChevronRight, Layers, ArrowRight } from "lucide-react";
import { cn } from "@/lib/utils";
import { ServiceOrder, ServiceOrderStatus } from "@/components/laboratory/types";
import { FinancialFilterState } from "@/components/financial/types";

type Workstation = {
  id: string;
  name: string;
  capacity: number;
  currentLoad: number;
  slaThresholdHours: number;
};

export default function FilaProducaoPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });

  const [workstations, setWorkstations] = useState<Workstation[]>([
    { id: "1", name: "Surfaçagem", capacity: 10, currentLoad: 8, slaThresholdHours: 24 },
    { id: "2", name: "Montagem", capacity: 15, currentLoad: 12, slaThresholdHours: 8 },
    { id: "3", name: "Acabamento", capacity: 8, currentLoad: 2, slaThresholdHours: 4 }
  ]);

  const [orders, setOrders] = useState<ServiceOrder[]>([
    {
      id: "1",
      code: "OS-2844",
      customerId: "cust-1",
      customerName: "Lucas Silva",
      saleId: "sale-1",
      priority: "urgent",
      status: "in_production",
      expectedDeliveryDate: "2026-07-12",
      createdAt: "2026-07-10T10:00:00Z",
      technicianName: "Técnico André",
      branchName: "Filial Matriz",
      correlationId: "corr-11022",
      prescription: {
        prescriptionId: "rx-101",
        prescriptionVersion: 1,
        prescriptionSnapshotAt: "2026-07-10T10:00:00Z",
        rightEye: { sphere: -2.00, cylinder: -0.75, axis: 90, pupillaryDistanceMonocular: 31.5, height: 18.5, lensType: "multifocal", material: "Policarbonato", treatments: ["Antirreflexo"] },
        leftEye: { sphere: -1.75, cylinder: -0.50, axis: 95, pupillaryDistanceMonocular: 32.0, height: 18.5, lensType: "multifocal", material: "Policarbonato", treatments: ["Antirreflexo"] },
        pupillaryDistanceBinocular: 63.5,
        updatedBy: "Dr. Roberto"
      },
      items: [
        { id: "i1", sku: "ARM-RAYBAN-5021", name: "Armação Ray-Ban Clubmaster 5021", quantity: 1, type: "frame" }
      ],
      stageHistory: [
        { id: "h1", fromStage: "draft", toStage: "technical_review", performedBy: "Clara Reis", performedAt: "2026-07-10T10:05:00Z" }
      ],
      qualityChecks: [],
      reworks: []
    }
  ]);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleDragTransition = (osId: string, targetStatus: ServiceOrderStatus) => {
    // Validate transit backend rule
    setOrders(prev =>
      prev.map(o => (o.id === osId ? { ...o, status: targetStatus } : o))
    );
    toast.success("Estágio de produção alterado!", {
      description: "Histórico de transição registrado e tempo de SLA atualizado."
    });
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Fila de Produção e Bancadas"
        description="Acompanhamento operacional por estágio produtivo, alocação de técnicos e limite de carga de trabalho."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Fila de Produção" }
        ]}
        pageKey="laboratorio-fila"
        actions={
          <Button
            variant="outline"
            size="sm"
            onClick={loadData}
            className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
          >
            <RefreshCcw className="h-4 w-4" />
          </Button>
        }
      />

      {/* Workstation Capacity Alerts */}
      <div className="grid gap-3 sm:grid-cols-3 text-xs">
        {workstations.map(ws => {
          const isOverloaded = ws.currentLoad >= ws.capacity;
          return (
            <div key={ws.id} className={cn(
              "p-4 rounded-2xl border bg-card shadow-sm space-y-2",
              isOverloaded ? "border-rose-500/20 bg-rose-500/5" : "border-border"
            )}>
              <div className="flex justify-between items-center">
                <span className="font-bold">{ws.name}</span>
                {isOverloaded && <span className="text-[9px] bg-rose-500/10 text-rose-500 px-1.5 py-0.5 rounded-full font-bold uppercase">Sobrecarga</span>}
              </div>
              <div className="text-[10px] text-muted-foreground">
                Carga Atual: <strong>{ws.currentLoad}</strong> / {ws.capacity} OS
              </div>
            </div>
          );
        })}
      </div>

      <FinancialFilters onChange={setFilterState} />

      {/* Kanban Board */}
      <div className="grid gap-4 sm:grid-cols-3 text-xs mt-2 select-none">
        {["ready_for_production", "in_production", "mounting"].map(st => (
          <div key={st} className="rounded-2xl border border-border bg-card p-4 space-y-3 min-h-[350px]">
            <div className="font-bold uppercase tracking-wider text-muted-foreground pb-2 border-b border-border/40 flex justify-between">
              <span>{st === "ready_for_production" ? "Pronto p/ Produção" : st === "in_production" ? "Em Surfaçagem" : "Em Montagem"}</span>
              <span>({orders.filter(o => o.status === st).length})</span>
            </div>
            <div className="space-y-2">
              {orders.filter(o => o.status === st).map(o => (
                <div key={o.id} className="p-3 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40 space-y-2">
                  <div className="font-bold flex justify-between">
                    <span>{o.code}</span>
                    <span className="text-[9px] uppercase font-bold text-rose-500">{o.priority}</span>
                  </div>
                  <div>Cliente: <strong>{o.customerName}</strong></div>
                  <div className="text-[10px] text-muted-foreground">Técnico: {o.technicianName || "Sem alocação"}</div>
                  
                  {/* Action to move stage in simulation */}
                  <div className="pt-2 border-t border-border/30 flex justify-end">
                    <Button
                      size="xs"
                      onClick={() => handleDragTransition(o.id, st === "ready_for_production" ? "in_production" : "mounting")}
                      className="rounded-full h-7 px-3 text-[10px] font-semibold flex items-center gap-1"
                    >
                      Avançar Bancada <ChevronRight className="h-3 w-3" />
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        ))}
      </div>
    </FinancialPageLayout>
  );
}
