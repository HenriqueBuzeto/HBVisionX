"use client";

import { useState, useMemo } from "react";
import { toast } from "sonner";

// Core UI & Layout Components
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialFilters } from "@/components/financial/FinancialFilters";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";
import { FinancialDataTable, ColumnDef } from "@/components/financial/FinancialDataTable";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";

import { Plus, RefreshCcw } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { ResponsiveContainer, PieChart, Pie, Cell, Tooltip as RechartsTooltip, Legend } from "recharts";

type CostCenter = {
  id: string;
  name: string;
  code: string;
  budgeted: number;
  actual: number;
  responsible: string;
};

const COLORS = ["#06b6d4", "#3b82f6", "#10b981", "#f59e0b", "#ef4444"];

export default function CentroCustosPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [newName, setNewName] = useState("");
  const [newCode, setNewCode] = useState("");
  const [newBudget, setNewBudget] = useState("");
  const [newResp, setNewResp] = useState("");

  const [centers, setCenters] = useState<CostCenter[]>([
    { id: "1", code: "CC-ADMIN", name: "Administração Geral", budgeted: 15000, actual: 13400, responsible: "Clara Reis" },
    { id: "2", code: "CC-LAB", name: "Laboratório de Lentes", budgeted: 25000, actual: 26100, responsible: "Gabriel Souza" },
    { id: "3", code: "CC-MKT", name: "Marketing e Comercial", budgeted: 8000, actual: 7200, responsible: "Mariana Dias" },
    { id: "4", code: "CC-LOG", name: "Logística e Distribuição", budgeted: 5000, actual: 4800, responsible: "Pedro Lemos" }
  ]);

  const handleCreate = () => {
    if (!newName || !newCode || !newBudget || !newResp) {
      toast.error("Por favor, preencha todos os campos obrigatórios.");
      return;
    }

    const nextCenter: CostCenter = {
      id: Math.random().toString(),
      code: newCode,
      name: newName,
      budgeted: parseFloat(newBudget),
      actual: 0,
      responsible: newResp
    };

    setCenters((prev) => [...prev, nextCenter]);
    toast.success("Centro de custo adicionado!");
    setOpenCreate(false);
    setNewName("");
    setNewCode("");
    setNewBudget("");
    setNewResp("");
  };

  // Pie Chart Data
  const pieData = useMemo(() => {
    return centers.map((c) => ({
      name: c.name,
      value: c.actual
    }));
  }, [centers]);

  // Columns definition
  const columns: ColumnDef<CostCenter>[] = [
    {
      id: "codigo",
      header: "Código",
      cell: (row) => <span className="font-mono text-muted-foreground">{row.code}</span>,
      enableSorting: true,
      sortingKey: "code"
    },
    {
      id: "nome",
      header: "Nome do Centro",
      cell: (row) => <span className="font-bold">{row.name}</span>,
      enableSorting: true,
      sortingKey: "name"
    },
    {
      id: "orcado",
      header: "Orçado",
      cell: (row) => <span>{formatBRL(row.budgeted * 100)}</span>,
      enableSorting: true,
      sortingKey: "budgeted"
    },
    {
      id: "realizado",
      header: "Realizado",
      cell: (row) => (
        <span className={row.actual > row.budgeted ? "text-rose-500 font-bold" : "text-foreground font-semibold"}>
          {formatBRL(row.actual * 100)}
        </span>
      ),
      enableSorting: true,
      sortingKey: "actual"
    },
    {
      id: "responsavel",
      header: "Responsável",
      cell: (row) => <span>{row.responsible}</span>,
      enableSorting: true,
      sortingKey: "responsible"
    }
  ];

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="Centro de Custos"
        description="Distribuição orçamentária e acompanhamento de limites de despesas por setor."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Centro de Custos" }
        ]}
        pageKey="centro-custos"
        actions={
          <div className="flex items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setLoading(true)}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button
              onClick={() => setOpenCreate(true)}
              size="sm"
              className="h-9 rounded-full px-4 font-semibold gap-1.5"
            >
              <Plus className="h-4 w-4" />
              Novo Centro
            </Button>
          </div>
        }
      />

      <div className="grid gap-6 grid-cols-1 lg:grid-cols-3">
        {/* Left Side: Cost distribution donut chart */}
        <div className="lg:col-span-1">
          <FinancialChartCard title="Distribuição de Custos" description="Proporção de despesas consolidadas por departamento.">
            <ResponsiveContainer width="100%" height={240}>
              <PieChart>
                <Pie data={pieData} dataKey="value" nameKey="name" cx="50%" cy="50%" innerRadius={60} outerRadius={80} paddingAngle={4}>
                  {pieData.map((entry, index) => (
                    <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                  ))}
                </Pie>
                <RechartsTooltip formatter={(v: any) => formatBRL(v * 100)} />
                <Legend iconType="circle" wrapperStyle={{ fontSize: "10px" }} />
              </PieChart>
            </ResponsiveContainer>
          </FinancialChartCard>
        </div>

        {/* Right Side: Data table list */}
        <div className="lg:col-span-2 space-y-4">
          <FinancialFilters onChange={setFilterState} />

          <FinancialDataTable
            columns={columns}
            data={centers}
          />
        </div>
      </div>

      {/* Dialog: Create Cost Center */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-md rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Novo Centro de Custo</DialogTitle>
              <DialogDescription className="text-xs">Registre um novo agrupador de despesas departamentais.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Código</label>
                <Input className="h-9 rounded-xl text-xs" value={newCode} onChange={(e) => setNewCode(e.target.value)} placeholder="Ex.: CC-ESTOQUE" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Nome</label>
                <Input className="h-9 rounded-xl text-xs" value={newName} onChange={(e) => setNewName(e.target.value)} placeholder="Ex.: Almoxarifado / Estoque" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Teto Orçado (R$)</label>
                <Input className="h-9 rounded-xl text-xs" value={newBudget} onChange={(e) => setNewBudget(e.target.value)} placeholder="0.00" />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Responsável</label>
                <Input className="h-9 rounded-xl text-xs" value={newResp} onChange={(e) => setNewResp(e.target.value)} placeholder="Nome do gestor..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">
                Confirmar
              </Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </FinancialPageLayout>
  );
}
