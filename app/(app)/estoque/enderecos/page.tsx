"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons
import { Plus, RefreshCcw, MapPin } from "lucide-react";
import { FinancialKpi, FinancialFilterState } from "@/components/financial/types";

type WarehouseSlot = {
  id: string;
  warehouseName: string;
  aisle: string;
  shelf: string;
  level: string;
  position: string;
  capacityUsed: number;
};

export default function EnderecamentoPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [slots, setSlots] = useState<WarehouseSlot[]>([
    { id: "1", warehouseName: "Depósito Central", aisle: "Corredor A", shelf: "Prateleira 1", level: "Nível 3", position: "Gaveta 2", capacityUsed: 42 },
    { id: "2", warehouseName: "Depósito Central", aisle: "Corredor B", shelf: "Prateleira 4", level: "Nível 1", position: "Gaveta 8", capacityUsed: 80 }
  ]);

  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [warehouse, setWarehouse] = useState("Depósito Central");
  const [newAisle, setNewAisle] = useState("");
  const [newShelf, setNewShelf] = useState("");
  const [newLevel, setNewLevel] = useState("");
  const [newPos, setNewPos] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newAisle || !newShelf || !newLevel) {
      toast.error("Por favor, preencha rua, prateleira e nível.");
      return;
    }

    const nextSlot: WarehouseSlot = {
      id: Math.random().toString(),
      warehouseName: warehouse,
      aisle: newAisle,
      shelf: newShelf,
      level: newLevel,
      position: newPos || "Livre",
      capacityUsed: 0
    };

    setSlots(prev => [...prev, nextSlot]);
    toast.success("Endereço de armazenagem cadastrado!");
    setOpenCreate(false);
    setNewAisle("");
    setNewShelf("");
    setNewLevel("");
    setNewPos("");
  };

  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      {
        id: "total_depositos",
        title: "Total de Depósitos",
        value: 1,
        format: "number",
        iconName: "piggy"
      },
      {
        id: "total_enderecos",
        title: "Posições Endereçadas",
        value: slots.length,
        format: "number",
        iconName: "users"
      }
    ];
  }, [slots]);

  const columns: ColumnDef<WarehouseSlot>[] = [
    {
      id: "deposito",
      header: "Depósito",
      cell: (row) => <span>{row.warehouseName}</span>,
      enableSorting: true,
      sortingKey: "warehouseName"
    },
    {
      id: "rua",
      header: "Corredor / Rua",
      cell: (row) => <span className="font-bold">{row.aisle}</span>,
      enableSorting: true,
      sortingKey: "aisle"
    },
    {
      id: "prateleira",
      header: "Prateleira",
      cell: (row) => <span>{row.shelf}</span>
    },
    {
      id: "nivel",
      header: "Nível / Altura",
      cell: (row) => <span>{row.level}</span>
    },
    {
      id: "gaveta",
      header: "Posição / Gaveta",
      cell: (row) => <span className="font-mono text-muted-foreground">{row.position}</span>
    },
    {
      id: "capacidade",
      header: "Ocupação",
      cell: (row) => <span>{row.capacityUsed}%</span>
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Gestão de Depósitos e Endereçamento"
        description="Planejamento de localizações físicas de armazenamento por corredor, prateleiras e gavetas."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Estoque", href: "/estoque/dashboard" },
          { label: "Endereçamento" }
        ]}
        pageKey="estoque-enderecos"
        actions={
          <div className="flex items-center gap-2">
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
              Novo Endereço
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={slots}
      />

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Endereço de Armazenagem</DialogTitle>
              <DialogDescription className="text-xs">Registre uma nova posição física para facilitar a coleta (picking) de mercadorias.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Depósito</label>
                <Input className="h-9 rounded-xl text-xs" value={warehouse} onChange={(e) => setWarehouse(e.target.value)} />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Corredor / Rua</label>
                <Input className="h-9 rounded-xl text-xs" value={newAisle} onChange={(e) => setNewAisle(e.target.value)} placeholder="Ex.: Corredor A" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Prateleira</label>
                <Input className="h-9 rounded-xl text-xs" value={newShelf} onChange={(e) => setNewShelf(e.target.value)} placeholder="Ex.: Prateleira 2" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Nível / Altura</label>
                <Input className="h-9 rounded-xl text-xs" value={newLevel} onChange={(e) => setNewLevel(e.target.value)} placeholder="Ex.: Nível 4" />
              </div>
              <div className="sm:col-span-2">
                <label className="text-muted-foreground block mb-1">Posição / Gaveta</label>
                <Input className="h-9 rounded-xl text-xs" value={newPos} onChange={(e) => setNewPos(e.target.value)} placeholder="Ex.: Gaveta 5" />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Confirmar</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
