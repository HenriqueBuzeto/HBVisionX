"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";

// Icons
import { Check, X, RefreshCcw, Eye, ClipboardCheck } from "lucide-react";
import { ServiceOrder } from "@/components/laboratory/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function ControleQualidadePage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [orders, setOrders] = useState<ServiceOrder[]>([
    {
      id: "1",
      code: "OS-2844",
      customerId: "cust-1",
      customerName: "Lucas Silva",
      saleId: "sale-1",
      priority: "urgent",
      status: "quality_control",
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
      items: [],
      stageHistory: [],
      qualityChecks: [],
      reworks: []
    }
  ]);

  const [selectedOrder, setSelectedOrder] = useState<ServiceOrder | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [openReject, setOpenReject] = useState(false);

  // Form States (Rejection)
  const [rejectionReason, setRejectionReason] = useState("");
  const [rejectionCategory, setRejectionCategory] = useState("mounting_error");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleApprove = (id: string) => {
    setOrders(prev => prev.filter(o => o.id !== id));
    toast.success("Ordem de serviço aprovada no Controle de Qualidade!", {
      description: "Pronta para retirada ou despacho ao cliente final."
    });
    setIsDrawerOpen(false);
  };

  const handleReject = () => {
    if (!rejectionReason.trim()) {
      toast.error("Por favor, preencha a causa raiz da reprovação.");
      return;
    }

    setOrders(prev => prev.filter(o => o.id !== selectedOrder?.id));
    toast.error("OS Reprovada no CQ!", {
      description: `Enviada para retrabalho. Causa raiz: ${rejectionCategory}.`
    });

    setOpenReject(false);
    setIsDrawerOpen(false);
    setRejectionReason("");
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
      id: "tecnico",
      header: "Técnico Responsável",
      cell: (row) => <span>{row.technicianName}</span>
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
        title="Controle de Qualidade (OS)"
        description="Checklist técnico final de alinhamentos e dioptria antes da entrega final."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Controle de Qualidade" }
        ]}
        pageKey="laboratorio-qualidade"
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
        data={orders}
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
          title={`Inspeção OS ${selectedOrder.code}`}
          description={`Cliente: ${selectedOrder.customerName}`}
          footer={
            <div className="flex gap-2">
              <Button
                onClick={() => handleApprove(selectedOrder.id)}
                className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white font-semibold text-xs px-4 flex items-center gap-1"
              >
                <Check className="h-3.5 w-3.5" /> Aprovar Produto
              </Button>
              <Button
                variant="outline"
                onClick={() => setOpenReject(true)}
                className="rounded-full text-rose-500 border-rose-500/20 hover:bg-rose-500/10 font-semibold text-xs px-4 flex items-center gap-1"
              >
                <X className="h-3.5 w-3.5" /> Reprovar / Retrabalho
              </Button>
            </div>
          }
          tabs={[
            {
              value: "checklist",
              label: "Checklist de Verificação",
              content: (
                <div className="space-y-3 text-xs leading-relaxed">
                  <div className="p-4 bg-muted/15 rounded-xl border border-border/40 space-y-2.5">
                    <div className="flex items-center gap-2">
                      <input type="checkbox" defaultChecked className="rounded border-border focus:ring-primary" />
                      <span>Conferência da receita OD/OE OK</span>
                    </div>
                    <div className="flex items-center gap-2">
                      <input type="checkbox" defaultChecked className="rounded border-border focus:ring-primary" />
                      <span>Alinhamento óptico e eixo OK</span>
                    </div>
                    <div className="flex items-center gap-2">
                      <input type="checkbox" defaultChecked className="rounded border-border focus:ring-primary" />
                      <span>Lentes sem riscos ou avarias</span>
                    </div>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* Dialog: Reject Rework */}
      {openReject && (
        <Dialog open={openReject} onOpenChange={setOpenReject}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold text-rose-500">Reprovação & Retrabalho</DialogTitle>
              <DialogDescription className="text-xs">Registre a justificativa técnica e o motivo da reprovação operacional.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Causa Raiz</label>
                <select
                  value={rejectionCategory}
                  onChange={(e) => setRejectionCategory(e.target.value)}
                  className="w-full h-9 rounded-xl border border-border bg-card px-3 text-xs"
                >
                  <option value="mounting_error">Erro de Montagem / Eixo</option>
                  <option value="lens_defect">Defeito de Fábrica na Lente</option>
                  <option value="prescription_error">Erro na Receita Médica</option>
                  <option value="customer_change">Alteração do Cliente</option>
                </select>
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Justificativa Detalhada</label>
                <Input className="h-9 rounded-xl text-xs" value={rejectionReason} onChange={(e) => setRejectionReason(e.target.value)} placeholder="Ex.: Lente riscada na borda externa durante biselamento..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenReject(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleReject} className="rounded-full text-xs font-semibold h-9 px-4 bg-rose-500 hover:bg-rose-600 text-white">Encaminhar Retrabalho</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
