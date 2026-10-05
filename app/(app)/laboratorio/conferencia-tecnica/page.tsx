"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives & Icons
import { Button } from "@/components/ui/button";
import { ShieldCheck, AlertCircle, RefreshCcw } from "lucide-react";
import { ServiceOrder } from "@/components/laboratory/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function ConferenciaTecnicaPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [pendingOrders, setPendingOrders] = useState<ServiceOrder[]>([
    {
      id: "2",
      code: "OS-2845",
      customerId: "cust-2",
      customerName: "Mariana Souza",
      saleId: "sale-2",
      priority: "normal",
      status: "technical_review",
      expectedDeliveryDate: "2026-07-13",
      createdAt: "2026-07-10T11:00:00Z",
      branchName: "Filial Matriz",
      correlationId: "corr-11023",
      prescription: {
        prescriptionId: "rx-102",
        prescriptionVersion: 1,
        prescriptionSnapshotAt: "2026-07-10T11:00:00Z",
        rightEye: { sphere: -3.25, cylinder: -1.00, axis: 180, pupillaryDistanceMonocular: 30.5, height: 19.0, lensType: "multifocal", material: "Resina", treatments: [] },
        leftEye: { sphere: -3.00, cylinder: -0.75, axis: 175, pupillaryDistanceMonocular: 31.0, height: 19.0, lensType: "multifocal", material: "Resina", treatments: [] },
        pupillaryDistanceBinocular: 61.5,
        updatedBy: "Dr. Roberto"
      },
      items: [],
      stageHistory: [],
      qualityChecks: [],
      reworks: []
    }
  ]);

  const [selectedOrder, setSelectedOrder] = useState<ServiceOrder | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleApprovePrescription = (id: string) => {
    setPendingOrders(prev => prev.filter(o => o.id !== id));
    toast.success("Receita validada e aprovada!", {
      description: "A Ordem de Serviço foi enviada para a fila de produção."
    });
    setIsDrawerOpen(false);
  };

  const columns: ColumnDef<ServiceOrder>[] = [
    {
      id: "codigo",
      header: "OS",
      cell: (row) => <span className="font-mono font-bold">{row.code}</span>
    },
    {
      id: "cliente",
      header: "Cliente",
      cell: (row) => <span className="font-bold">{row.customerName}</span>
    },
    {
      id: "tipo",
      header: "Lente Vendida",
      cell: (row) => <span>{row.prescription.rightEye.lensType.toUpperCase()}</span>
    },
    {
      id: "prioridade",
      header: "Prioridade",
      cell: (row) => <span className="font-bold text-rose-500 uppercase text-[9px]">{row.priority}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Conferência Técnica"
        description="Auditoria inicial de receitas, graus e tratamentos solicitados antes do envio à bancada de produção."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Conferência Técnica" }
        ]}
        pageKey="laboratorio-conferencia"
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

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={pendingOrders}
        onRowClick={(row) => {
          setSelectedOrder(row);
          setIsDrawerOpen(true);
        }}
      />

      {/* Drawer */}
      {selectedOrder && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Receita OS ${selectedOrder.code}`}
          description="Valide as dioptrias informadas na venda."
          footer={
            <Button
              onClick={() => handleApprovePrescription(selectedOrder.id)}
              className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white font-semibold text-xs px-4 flex items-center gap-1"
            >
              <ShieldCheck className="h-3.5 w-3.5" /> Aprovar e Liberar OS
            </Button>
          }
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 bg-muted/15 rounded-xl border border-border/40 space-y-3">
                    <h4 className="font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Graus Auditados</h4>
                    <div className="grid grid-cols-2 gap-3">
                      <div>OD Esf: <strong>{selectedOrder.prescription.rightEye.sphere.toFixed(2)}</strong></div>
                      <div>OE Esf: <strong>{selectedOrder.prescription.leftEye.sphere.toFixed(2)}</strong></div>
                      <div>OD Cil: <strong>{selectedOrder.prescription.rightEye.cylinder.toFixed(2)}</strong></div>
                      <div>OE Cil: <strong>{selectedOrder.prescription.leftEye.cylinder.toFixed(2)}</strong></div>
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}
    </FinancialPageLayout>
  );
}
