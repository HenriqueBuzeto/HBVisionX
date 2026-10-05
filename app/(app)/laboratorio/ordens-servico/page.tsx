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
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons & Types
import { Plus, RefreshCcw, Eye, KanbanSquare, Table2, User, Landmark, ShieldAlert, Sparkles, Layers } from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { ServiceOrder, ServiceOrderStatus, ServiceOrderPriority } from "@/components/laboratory/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function CentralOSPage() {
  const [loading, setLoading] = useState(false);
  const [viewMode, setViewMode] = useState<"table" | "kanban">("table");
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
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
        clinicalNotes: "Fotofobia leve",
        updatedBy: "Dr. Roberto"
      },
      items: [
        { id: "i1", sku: "ARM-RAYBAN-5021", name: "Armação Ray-Ban Clubmaster 5021", quantity: 1, type: "frame" }
      ],
      stageHistory: [
        { id: "h1", fromStage: "draft", toStage: "technical_review", performedBy: "Clara Reis", performedAt: "2026-07-10T10:05:00Z" },
        { id: "h2", fromStage: "technical_review", toStage: "in_production", performedBy: "Técnico André", performedAt: "2026-07-10T10:15:00Z" }
      ],
      qualityChecks: [],
      reworks: []
    }
  ]);

  const [selectedOrder, setSelectedOrder] = useState<ServiceOrder | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [openCreate, setOpenCreate] = useState(false);

  // Form States (New OS)
  const [customerName, setCustomerName] = useState("");
  const [priority, setPriority] = useState<ServiceOrderPriority>("normal");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!customerName) {
      toast.error("Por favor, preencha o nome do cliente.");
      return;
    }

    const nextOS: ServiceOrder = {
      id: Math.random().toString(),
      code: `OS-${2845 + orders.length}`,
      customerId: "cust-new",
      customerName,
      saleId: "sale-new",
      priority,
      status: "draft",
      expectedDeliveryDate: new Date(Date.now() + 86400000 * 3).toISOString().slice(0, 10),
      createdAt: new Date().toISOString(),
      branchName: "Filial Matriz",
      correlationId: Math.random().toString(),
      prescription: {
        prescriptionId: "rx-new",
        prescriptionVersion: 1,
        prescriptionSnapshotAt: new Date().toISOString(),
        rightEye: { sphere: 0.00, cylinder: 0.00, axis: 0, pupillaryDistanceMonocular: 31.0, lensType: "monofocal", material: "Resina", treatments: [] },
        leftEye: { sphere: 0.00, cylinder: 0.00, axis: 0, pupillaryDistanceMonocular: 31.0, lensType: "monofocal", material: "Resina", treatments: [] },
        pupillaryDistanceBinocular: 62.0,
        updatedBy: "Recepcionista Clara"
      },
      items: [],
      stageHistory: [],
      qualityChecks: [],
      reworks: []
    };

    setOrders(prev => [nextOS, ...prev]);
    toast.success("Ordem de serviço criada com sucesso!");
    setOpenCreate(false);
    setCustomerName("");
  };

  const filteredOrders = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return orders.filter(o => {
      if (q) {
        return o.customerName.toLowerCase().includes(q) || o.code.toLowerCase().includes(q);
      }
      return true;
    });
  }, [orders, filterState.searchQuery]);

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
      id: "prioridade",
      header: "Prioridade",
      cell: (row) => (
        <span className={cn(
          "px-2 py-0.5 rounded-full text-[9px] font-bold uppercase",
          row.priority === "urgent" && "bg-rose-500/10 text-rose-500",
          row.priority === "normal" && "bg-muted text-muted-foreground",
          row.priority === "warranty" && "bg-amber-500/10 text-amber-500"
        )}>
          {row.priority}
        </span>
      )
    },
    {
      id: "status",
      header: "Estágio",
      cell: (row) => (
        <span className="px-2.5 py-0.5 rounded-full bg-primary/10 text-primary text-[10px] uppercase font-bold">
          {row.status}
        </span>
      )
    },
    {
      id: "entrega",
      header: "Entrega Prometida",
      cell: (row) => <span>{new Date(row.expectedDeliveryDate).toLocaleDateString("pt-BR")}</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Central de OS"
        description="Acompanhamento e emissão de ordens de serviço do laboratório."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Laboratório", href: "/laboratorio/dashboard" },
          { label: "Ordens de Serviço" }
        ]}
        pageKey="laboratorio-central-os"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setViewMode(viewMode === "table" ? "kanban" : "table")}
              className="h-9 rounded-full px-3 font-semibold gap-1 text-xs"
            >
              {viewMode === "table" ? <KanbanSquare className="h-4 w-4" /> : <Table2 className="h-4 w-4" />}
              {viewMode === "table" ? "Visualizar Kanban" : "Visualizar Tabela"}
            </Button>
            <Button
              variant="outline"
              size="sm"
              onClick={loadData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center focus-visible:ring-2 focus-visible:ring-primary"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={() => setOpenCreate(true)}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Plus className="h-4 w-4" />
              Nova OS
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      {viewMode === "table" ? (
        <FinancialDataTable
          columns={columns}
          data={filteredOrders}
          onRowClick={(row) => {
            setSelectedOrder(row);
            setIsDrawerOpen(true);
          }}
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-3 text-xs mt-2 select-none">
          {["draft", "in_production", "mounting"].map((st) => (
            <div key={st} className="rounded-2xl border border-border bg-card p-4 space-y-3 min-h-[300px]">
              <div className="font-bold uppercase tracking-wider text-muted-foreground pb-2 border-b border-border/40 flex justify-between">
                <span>{st}</span>
                <span>({filteredOrders.filter(o => o.status === st).length})</span>
              </div>
              <div className="space-y-2">
                {filteredOrders.filter(o => o.status === st).map(o => (
                  <div
                    key={o.id}
                    onClick={() => {
                      setSelectedOrder(o);
                      setIsDrawerOpen(true);
                    }}
                    className="p-3 bg-muted/20 dark:bg-white/[0.01] rounded-xl border border-border/40 space-y-1.5 cursor-pointer hover:border-primary/50 transition-colors"
                  >
                    <div className="font-bold flex justify-between">
                      <span>{o.code}</span>
                      <span className="text-[9px] uppercase font-bold text-rose-500">{o.priority}</span>
                    </div>
                    <div>Cliente: <strong>{o.customerName}</strong></div>
                  </div>
                ))}
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Detail Drawer */}
      {selectedOrder && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`${selectedOrder.code} - ${selectedOrder.customerName}`}
          description={`Técnico: ${selectedOrder.technicianName || "Aguardando"} • Status: ${selectedOrder.status.toUpperCase()}`}
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Filial Origem</span>
                      <span className="font-bold">{selectedOrder.branchName}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Prazo Prometido</span>
                      <span className="font-bold">{new Date(selectedOrder.expectedDeliveryDate).toLocaleDateString("pt-BR")}</span>
                    </div>
                  </div>
                </div>
              )
            },
            {
              value: "od_oe",
              label: "OD / OE",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="p-4 bg-muted/15 rounded-xl border border-border/40 space-y-3">
                    <h4 className="font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Olho Direito (OD)</h4>
                    <div className="grid grid-cols-3 gap-2">
                      <div>Esf: <strong>{selectedOrder.prescription.rightEye.sphere.toFixed(2)}</strong></div>
                      <div>Cil: <strong>{selectedOrder.prescription.rightEye.cylinder.toFixed(2)}</strong></div>
                      <div>Eixo: <strong>{selectedOrder.prescription.rightEye.axis}°</strong></div>
                    </div>
                  </div>
                  <div className="p-4 bg-muted/15 rounded-xl border border-border/40 space-y-3">
                    <h4 className="font-bold text-[10px] uppercase text-muted-foreground tracking-wider">Olho Esquerdo (OE)</h4>
                    <div className="grid grid-cols-3 gap-2">
                      <div>Esf: <strong>{selectedOrder.prescription.leftEye.sphere.toFixed(2)}</strong></div>
                      <div>Cil: <strong>{selectedOrder.prescription.leftEye.cylinder.toFixed(2)}</strong></div>
                      <div>Eixo: <strong>{selectedOrder.prescription.leftEye.axis}°</strong></div>
                    </div>
                  </div>
                </div>
              )
            },
            { value: "ficha", label: "Ficha Técnica", content: <div className="text-xs text-muted-foreground">Parâmetros de produção e compensações de lente.</div> },
            { value: "materiais", label: "Materiais", content: <div className="text-xs text-muted-foreground">Insumos e armações vinculadas ao estoque.</div> },
            { value: "producao", label: "Produção", content: <div className="text-xs text-muted-foreground">Bancada ativa e monitor de SLA.</div> },
            { value: "timeline", label: "Timeline", content: <div className="text-xs text-muted-foreground">Trilha de alterações e auditoria técnica.</div> },
            { value: "documentos", label: "Documentos", content: <div className="text-xs text-muted-foreground">Anexos de receitas e comprovantes.</div> },
            { value: "qualidade", label: "Qualidade", content: <div className="text-xs text-muted-foreground">Checklist de conferência técnica.</div> },
            { value: "retrabalho", label: "Retrabalho", content: <div className="text-xs text-muted-foreground">Perdas e reexecuções logadas.</div> },
            { value: "auditoria", label: "Auditoria", content: <div className="text-xs text-muted-foreground">Logs de sistema, IP e auditor.</div> }
          ]}
        />
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Lançar Ordem de Serviço</DialogTitle>
              <DialogDescription className="text-xs">Inicie um rascunho de ordem técnica com snapshot clínico imutável.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Nome do Cliente</label>
                <Input className="h-9 rounded-xl text-xs" value={customerName} onChange={(e) => setCustomerName(e.target.value)} placeholder="Cliente final..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Criar OS</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
