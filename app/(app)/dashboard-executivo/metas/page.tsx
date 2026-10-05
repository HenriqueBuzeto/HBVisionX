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
import { Plus, RefreshCcw, Save, Settings } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type ExecGoal = {
  id: string;
  metricName: string;
  targetValue: number;
  currentValue: number;
  period: string;
  status: "draft" | "active" | "achieved" | "at_risk" | "missed";
};

export default function MetasPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [goals, setGoals] = useState<ExecGoal[]>([
    { id: "1", metricName: "Receita Bruta (Faturamento)", targetValue: 150000.00, currentValue: 128500.00, period: "Julho 2026", status: "active" },
    { id: "2", metricName: "Margem de Contribuição Geral", targetValue: 45.0, currentValue: 42.8, period: "Julho 2026", status: "active" }
  ]);

  const [openCreate, setOpenCreate] = useState(false);
  const [newMetric, setNewMetric] = useState("gross_revenue");
  const [newVal, setNewVal] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  const handleCreate = () => {
    if (!newVal) {
      toast.error("Por favor, preencha o valor da meta.");
      return;
    }

    const nextGoal: ExecGoal = {
      id: Math.random().toString(),
      metricName: newMetric === "gross_revenue" ? "Receita Bruta" : "Margem de Contribuição",
      targetValue: parseFloat(newVal),
      currentValue: 0,
      period: "Agosto 2026",
      status: "draft"
    };

    setGoals(prev => [...prev, nextGoal]);
    toast.success("Meta financeira criada com sucesso!");
    setOpenCreate(false);
    setNewVal("");
  };

  const columns: ColumnDef<ExecGoal>[] = [
    {
      id: "indicador",
      header: "Indicador / Métrica",
      cell: (row) => <span className="font-bold">{row.metricName}</span>
    },
    {
      id: "meta",
      header: "Meta Definida",
      cell: (row) => (
        <span>
          {row.metricName.includes("Margem") ? `${row.targetValue}%` : formatBRL(row.targetValue * 100)}
        </span>
      )
    },
    {
      id: "realizado",
      header: "Realizado Atual",
      cell: (row) => (
        <span>
          {row.metricName.includes("Margem") ? `${row.currentValue}%` : formatBRL(row.currentValue * 100)}
        </span>
      )
    },
    {
      id: "progresso",
      header: "% Atingido",
      cell: (row) => {
        const pct = Math.round((row.currentValue / row.targetValue) * 100);
        return <span className="font-bold">{pct}%</span>;
      }
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Planejamento de Metas Executivas"
        description="Definição de objetivos comerciais, financeiros e orçamentos operacionais por filial."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Executivo", href: "/dashboard-executivo/visao-geral" },
          { label: "Metas" }
        ]}
        pageKey="executivo-metas"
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
              Nova Meta
            </Button>
          </div>
        }
      />

      <FinancialFilters onChange={setFilterState} />

      <FinancialDataTable
        columns={columns}
        data={goals}
      />

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Definir Meta Corporativa</DialogTitle>
              <DialogDescription className="text-xs">Configure o objetivo e a tolerância de desvio do período.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Métrica</label>
                <select
                  value={newMetric}
                  onChange={(e) => setNewMetric(e.target.value)}
                  className="w-full h-9 rounded-xl border border-border bg-card px-3 text-xs"
                >
                  <option value="gross_revenue">Receita Bruta</option>
                  <option value="contribution_margin">Margem de Contribuição</option>
                </select>
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Valor Alvo</label>
                <Input className="h-9 rounded-xl text-xs" value={newVal} onChange={(e) => setNewVal(e.target.value)} placeholder="Ex.: 150000 ou 45" />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Salvar Objetivo</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
