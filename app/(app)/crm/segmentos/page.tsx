"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";

// Icons
import { Plus, RefreshCcw, Settings, Users, Save } from "lucide-react";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type DynamicSegment = {
  id: string;
  name: string;
  querySummary: string;
  memberCount: number;
  version: number;
  lastRecalculated: string;
};

export default function SegmentosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [segments, setSegments] = useState<DynamicSegment[]>([
    { id: "1", name: "Clientes VIP (Alto LTV)", querySummary: "LTV > R$ 2.000 AND RFM = vip", memberCount: 45, version: 2, lastRecalculated: "2026-07-10T15:00:00Z" },
    { id: "2", name: "Inativos para Recompra (12M)", querySummary: "Dias sem compra > 330 AND tipo_lente = multifocal", memberCount: 112, version: 1, lastRecalculated: "2026-07-09T09:00:00Z" }
  ]);

  const [openCreate, setOpenCreate] = useState(false);
  const [newName, setNewName] = useState("");
  const [newQuery, setNewQuery] = useState("LTV > 1000");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newName) {
      toast.error("Por favor, preencha o nome do segmento.");
      return;
    }

    const nextSeg: DynamicSegment = {
      id: Math.random().toString(),
      name: newName,
      querySummary: newQuery,
      memberCount: 0, // Recalculated backend trigger
      version: 1,
      lastRecalculated: new Date().toISOString()
    };

    setSegments(prev => [...prev, nextSeg]);
    toast.success("Segmentação dinâmica criada e salva com sucesso!");
    setOpenCreate(false);
    setNewName("");
  };

  const handleRecalculate = (id: string) => {
    toast.success("Recalculando audiência baseada nos dados consolidados...");
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "nome",
      header: "Segmentação Dinâmica",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground font-mono">{row.querySummary}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "contatos",
      header: "Contatos Qualificados",
      cell: (row) => <span className="font-bold">{row.memberCount} contatos</span>
    },
    {
      id: "versao",
      header: "Versão da Regra",
      cell: (row) => <span>v{row.version}</span>
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          <Button
            size="xs"
            variant="outline"
            onClick={() => handleRecalculate(row.id)}
            className="rounded-full h-7 px-3 text-[10px] font-semibold flex items-center gap-1"
          >
            <RefreshCcw className="h-3.5 w-3.5" />
            Recalcular
          </Button>
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Segmentação Dinâmica"
        description="Agrupamento dinâmico de clientes baseado em filtros de LTV, curva de lente e compras anteriores."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Segmentação" }
        ]}
        pageKey="crm-segmentos"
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
              Novo Segmento
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={segments}
      />

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Criar Segmentação Dinâmica</DialogTitle>
              <DialogDescription className="text-xs">Filtros dinâmicos que geram snapshots imutáveis de audiência.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Nome do Segmento</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Clientes Inativos Multifocal..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Expressão / Filtros (Query)</label>
                <Input className="h-9 rounded-xl text-xs" value={newQuery} onChange={(e) => setNewQuery(e.target.value)} placeholder="LTV > 1000 AND rfmSegment = vip" />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Salvar Segmento</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
