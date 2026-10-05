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
import { Plus, RefreshCcw, Check, Clock, Phone, MessageSquare } from "lucide-react";
import { cn } from "@/lib/utils";
import { CustomerTask } from "@/components/crm/types";
import { FinancialFilterState } from "@/components/financial/types";

export default function AgendaCrmPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [tasks, setTasks] = useState<CustomerTask[]>([
    { id: "1", customerId: "cust-1", title: "Retornar orçamento de Lucas", type: "follow_up", status: "pending", dueDate: "2026-07-11T10:00:00Z", assignedTo: "Vendedor André" },
    { id: "2", customerId: "cust-2", title: "Ligar para Mariana (Pós-Venda)", type: "call", status: "pending", dueDate: "2026-07-10T14:00:00Z", assignedTo: "Vendedora Clara" }
  ]);

  const [selectedTask, setSelectedTask] = useState<CustomerTask | null>(null);
  const [openResolve, setOpenResolve] = useState(false);
  const [outcomeText, setOutcomeText] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleResolveTask = () => {
    if (!outcomeText.trim()) {
      toast.error("Por favor, registre o resultado/desfecho da ligação ou contato.");
      return;
    }

    setTasks(prev =>
      prev.map(t => (t.id === selectedTask?.id ? { ...t, status: "completed", outcome: outcomeText } : t))
    );
    toast.success("Tarefa concluída!");
    setOpenResolve(false);
    setOutcomeText("");
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "tarefa",
      header: "Tarefa",
      cell: (row) => <span className="font-bold">{row.title}</span>
    },
    {
      id: "vencimento",
      header: "Data / Prazo",
      cell: (row) => <span>{new Date(row.dueDate).toLocaleString("pt-BR")}</span>
    },
    {
      id: "tipo",
      header: "Tipo",
      cell: (row) => (
        <span className="flex items-center gap-1.5 font-semibold text-[10px]">
          {row.type === "call" ? <Phone className="h-3.5 w-3.5 text-sky-500" /> : <MessageSquare className="h-3.5 w-3.5 text-emerald-500" />}
          {row.type.toUpperCase()}
        </span>
      )
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          {row.status === "pending" && (
            <Button
              size="xs"
              onClick={() => {
                setSelectedTask(row);
                setOpenResolve(true);
              }}
              className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white h-7 px-3.5 gap-1"
            >
              <Check className="h-3.5 w-3.5" /> Concluir
            </Button>
          )}
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Agenda Comercial"
        description="Fila de follow-up, ligações, pós-venda e lembretes de retorno para vendedores."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Agenda Comercial" }
        ]}
        pageKey="crm-agenda"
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
        data={tasks}
      />

      {/* Dialog: Resolve Task */}
      {openResolve && (
        <Dialog open={openResolve} onOpenChange={setOpenResolve}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Concluir Atividade Comercial</DialogTitle>
              <DialogDescription className="text-xs">Registre obrigatoriamente o resultado do contato ou retorno.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Resultado / Desfecho</label>
                <Input className="h-9 rounded-xl text-xs" value={outcomeText} onChange={(e) => setOutcomeText(e.target.value)} placeholder="Ex.: Cliente solicitou retorno na próxima segunda-feira pois está viajando..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenResolve(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleResolveTask} className="rounded-full text-xs font-semibold h-9 px-4 bg-emerald-500 hover:bg-emerald-600 text-white">Concluir Atividade</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
