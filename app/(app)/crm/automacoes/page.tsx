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
import { Plus, RefreshCcw, Eye, Play, Pause, GitBranch, Settings } from "lucide-react";
import { cn } from "@/lib/utils";
import { FinancialFilterState } from "@/components/financial/types";

type AutomationWorkflow = {
  id: string;
  name: string;
  triggerType: string;
  version: number;
  status: "active" | "paused" | "draft";
  activeContacts: number;
  successRate: number;
  lastExecuted: string;
};

export default function AutomacoesPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [workflows, setWorkflows] = useState<AutomationWorkflow[]>([
    { id: "1", name: "Recuperação de Orçamento Abandonado", triggerType: "quotation_abandoned", version: 2, status: "active", activeContacts: 14, successRate: 35.8, lastExecuted: "2026-07-10T14:00:00Z" },
    { id: "2", name: "Parabéns no Aniversário", triggerType: "customer_birthday", version: 1, status: "paused", activeContacts: 0, successRate: 98.2, lastExecuted: "2026-07-09T09:00:00Z" }
  ]);

  const [openCreate, setOpenCreate] = useState(false);
  const [newName, setNewName] = useState("");
  const [newTrigger, setNewTrigger] = useState("quotation_abandoned");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newName) {
      toast.error("Por favor, informe o nome do workflow.");
      return;
    }

    const nextWorkflow: AutomationWorkflow = {
      id: Math.random().toString(),
      name: newName,
      triggerType: newTrigger,
      version: 1,
      status: "draft",
      activeContacts: 0,
      successRate: 0,
      lastExecuted: "—"
    };

    setWorkflows(prev => [...prev, nextWorkflow]);
    toast.success("Workflow de automação criado como Rascunho!");
    setOpenCreate(false);
    setNewName("");
  };

  const handleToggleStatus = (id: string, currentStatus: "active" | "paused" | "draft") => {
    const nextStatus = currentStatus === "active" ? "paused" : "active";
    setWorkflows(prev =>
      prev.map(w => (w.id === id ? { ...w, status: nextStatus } : w))
    );
    toast.success(`Automação alterada para ${nextStatus}!`);
  };

  const columns: ColumnDef<any>[] = [
    {
      id: "name",
      header: "Automação",
      cell: (row) => (
        <div className="space-y-0.5">
          <div className="font-bold text-foreground">{row.name}</div>
          <div className="text-[10px] text-muted-foreground">Gatilho: {row.triggerType} • v{row.version}</div>
        </div>
      ),
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "contacts",
      header: "Contatos Ativos",
      cell: (row) => <span>{row.activeContacts} em jornada</span>
    },
    {
      id: "conversao",
      header: "Taxa Sucesso",
      cell: (row) => <span className="font-bold text-emerald-500">{row.successRate}%</span>
    },
    {
      id: "status",
      header: "Status",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.status === "active" && "bg-emerald-500/10 text-emerald-500",
          row.status === "paused" && "bg-amber-500/10 text-amber-500",
          row.status === "draft" && "bg-muted text-muted-foreground"
        )}>
          {row.status}
        </span>
      )
    },
    {
      id: "acoes",
      header: "",
      cell: (row) => (
        <div className="flex gap-2" onClick={(e) => e.stopPropagation()}>
          <Button
            size="xs"
            variant="outline"
            onClick={() => handleToggleStatus(row.id, row.status)}
            className="rounded-full h-7 px-3 text-[10px] font-semibold flex items-center gap-1"
          >
            {row.status === "active" ? <Pause className="h-3.5 w-3.5" /> : <Play className="h-3.5 w-3.5" />}
            {row.status === "active" ? "Pausar" : "Ativar"}
          </Button>
          <Button
            size="xs"
            variant="outline"
            onClick={() => window.location.href = `/crm/jornadas?id=${row.id}`}
            className="rounded-full h-7 px-3 text-[10px] font-semibold flex items-center gap-1"
          >
            <GitBranch className="h-3.5 w-3.5" />
            Editar
          </Button>
        </div>
      )
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Automações e Réguas"
        description="Configure fluxos automatizados de contato, follow-ups de orçamentos e lembretes de exames."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "CRM", href: "/crm/dashboard" },
          { label: "Automações" }
        ]}
        pageKey="crm-automacoes"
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
              Novo Workflow
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={workflows}
      />

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Workflow de Automação</DialogTitle>
              <DialogDescription className="text-xs">Configure o gatilho inicial para ativar a régua de relacionamento.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-1">
              <div>
                <label className="text-muted-foreground block mb-1">Nome do Workflow</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Lembrete de Retorno 12 Meses..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Gatilho de Início</label>
                <select
                  value={newTrigger}
                  onChange={(e) => setNewTrigger(e.target.value)}
                  className="w-full h-9 rounded-xl border border-border bg-card px-3 text-xs"
                >
                  <option value="quotation_abandoned">Orçamento Abandonado</option>
                  <option value="customer_birthday">Aniversário do Cliente</option>
                  <option value="service_order_ready">OS Pronta no Laboratório</option>
                </select>
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Criar Workflow</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
