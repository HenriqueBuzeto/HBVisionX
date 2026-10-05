"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";
import { FinancialDrawer } from "@/components/financial/FinancialDrawer";

// Primitives
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";

// Icons
import { Plus, RefreshCcw } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";
import { cn } from "@/lib/utils";

type ReturnOrder = {
  id: string;
  code: string;
  supplierName: string;
  amount: number;
  reason: string;
  status: "pending" | "shipped" | "credited" | "canceled";
  date: string;
};

export default function DevolucoesPage() {
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days" });
  const [returns, setReturns] = useState<ReturnOrder[]>([
    { id: "1", code: "DEV-0012", supplierName: "Luxottica Brasil", amount: 2100.00, reason: "5x Armações Ray-Ban danificadas no transporte", status: "credited", date: "2026-07-08T11:00:00Z" },
    { id: "2", code: "DEV-0013", supplierName: "Sáfilo do Brasil", amount: 1500.00, reason: "Modelos incorretos entregues", status: "pending", date: "2026-07-09T09:30:00Z" }
  ]);

  const [selectedReturn, setSelectedReturn] = useState<ReturnOrder | null>(null);
  const [isDrawerOpen, setIsDrawerOpen] = useState(false);
  const [openCreate, setOpenCreate] = useState(false);

  // Form States
  const [supplierName, setSupplierName] = useState("");
  const [amountVal, setAmountVal] = useState("");
  const [reasonVal, setReasonVal] = useState("");

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterState]);

  const handleCreate = () => {
    if (!supplierName || !amountVal || !reasonVal) {
      toast.error("Por favor, preencha todos os campos obrigatórios.");
      return;
    }

    const nextDev: ReturnOrder = {
      id: Math.random().toString(),
      code: `DEV-00${14 + returns.length}`,
      supplierName,
      amount: parseFloat(amountVal) || 0,
      reason: reasonVal,
      status: "pending",
      date: new Date().toISOString()
    };

    setReturns(prev => [nextDev, ...prev]);
    toast.success("Ordem de devolução aberta!");
    setOpenCreate(false);
    setSupplierName("");
    setAmountVal("");
    setReasonVal("");
  };

  const filteredReturns = useMemo(() => {
    const q = (filterState.searchQuery || "").trim().toLowerCase();
    return returns.filter(r => {
      if (q) {
        return r.supplierName.toLowerCase().includes(q) || r.reason.toLowerCase().includes(q);
      }
      return true;
    });
  }, [returns, filterState.searchQuery]);

  const kpis: PurchaseKpi[] = useMemo(() => {
    const totalReturned = returns.reduce((acc, r) => acc + r.amount, 0);
    const pendingCred = returns.filter(r => r.status === "pending").length;

    return [
      {
        id: "total_devolvido_val",
        title: "Total Devolvido",
        value: totalReturned,
        format: "currency",
        iconName: "down"
      },
      {
        id: "creditos_pendentes_count",
        title: "Créditos Pendentes",
        value: pendingCred,
        format: "number",
        iconName: "warning",
        changeLabel: "Crédito a receber do fornecedor"
      }
    ];
  }, [returns]);

  const columns: PurchaseColumnDef<any>[] = [
    {
      id: "codigo",
      header: "Ordem",
      cell: (row) => <span className="font-mono font-bold">{row.code}</span>
    },
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => <span className="font-semibold">{row.supplierName}</span>
    },
    {
      id: "valor",
      header: "Valor",
      cell: (row) => <span className="font-bold">{formatBRL(row.amount * 100)}</span>,
      enableSorting: true,
      sortingKey: "amount"
    },
    {
      id: "motivo",
      header: "Motivo",
      cell: (row) => <span className="text-muted-foreground truncate max-w-[200px] block">{row.reason}</span>
    },
    {
      id: "status",
      header: "Status",
      cell: (row) => <PurchaseStatusBadge status={row.status} />
    }
  ];

  return (
    <PurchasePageLayout isLoading={loading}>
      <PurchasePageHeader
        title="Devoluções"
        description="Gestão de retorno de mercadorias para fornecedores e acompanhamento de crédito."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Devoluções" }
        ]}
        actions={
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={loadData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
            <Button size="sm" onClick={() => setOpenCreate(true)} className="h-9 rounded-full bg-orange-600 hover:bg-orange-700 text-white">
              <Plus className="mr-2 h-4 w-4" /> Nova Devolução
            </Button>
          </div>
        }
      />

      <div className="space-y-6">
        <PurchaseFilters 
          onChange={setFilterState}
          options={{
            statuses: [
              { name: "Pendente", id: "pending" },
              { name: "Enviado", id: "shipped" },
              { name: "Creditado", id: "credited" },
              { name: "Cancelado", id: "canceled" }
            ]
          }}
        />

        <PurchaseKpiGrid kpis={kpis} loading={loading} />

        <div className="mt-6">
          <PurchaseDataTable 
            data={filteredReturns}
            columns={columns}
            loading={loading}
            onRowClick={(row: any) => {
              setSelectedReturn(row);
              setIsDrawerOpen(true);
            }}
          />
        </div>
      </div>

      {/* Detail Drawer */}
      {selectedReturn && (
        <FinancialDrawer
          open={isDrawerOpen}
          onOpenChange={setIsDrawerOpen}
          title={`Ordem ${selectedReturn.code}`}
          description="Acompanhamento e abatimento financeiro de mercadorias devolvidas."
          tabs={[
            {
              value: "resumo",
              label: "Resumo",
              content: (
                <div className="space-y-4 text-xs">
                  <div className="grid grid-cols-2 gap-3 bg-muted/20 dark:bg-white/[0.01] p-4 rounded-xl border border-border/40">
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Fornecedor</span>
                      <span className="font-bold">{selectedReturn.supplierName}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Valor Abatido</span>
                      <span className="font-bold text-foreground text-sm">{formatBRL(selectedReturn.amount * 100)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-0.5">Data Registro</span>
                      <span className="font-bold">{new Date(selectedReturn.date).toLocaleDateString("pt-BR")}</span>
                    </div>
                  </div>
                  <div>
                    <span className="text-muted-foreground block mb-1">Motivo do Retorno</span>
                    <p className="p-3 bg-muted/10 dark:bg-white/[0.01] rounded-xl border border-border/40 italic">
                      {selectedReturn.reason}
                    </p>
                  </div>
                </div>
              )
            }
          ]}
        />
      )}

      {/* Dialog: Create */}
      {openCreate && (
        <Dialog open={openCreate} onOpenChange={setOpenCreate}>
          <DialogContent className="sm:max-w-lg rounded-2xl text-xs">
            <DialogHeader>
              <DialogTitle className="text-base font-bold">Lançar Devolução de Mercadoria</DialogTitle>
              <DialogDescription className="text-xs">Registre a saída de itens defeituosos e solicite abatimento contábil do contas a pagar correspondente.</DialogDescription>
            </DialogHeader>

            <div className="grid gap-3 sm:grid-cols-2">
              <div>
                <label className="text-muted-foreground block mb-1">Fornecedor</label>
                <Input className="h-9 rounded-xl text-xs" value={supplierName} onChange={(e) => setSupplierName(e.target.value)} placeholder="Ex.: Luxottica..." />
              </div>
              <div>
                <label className="text-muted-foreground block mb-1">Valor do Abatimento (R$)</label>
                <Input className="h-9 rounded-xl text-xs" value={amountVal} onChange={(e) => setAmountVal(e.target.value)} placeholder="0.00" />
              </div>
              <div className="sm:col-span-2">
                <label className="text-muted-foreground block mb-1">Motivo detalhado / Itens</label>
                <Input className="h-9 rounded-xl text-xs" value={reasonVal} onChange={(e) => setReasonVal(e.target.value)} placeholder="Ex.: Lentes trincadas no lote 10..." />
              </div>
            </div>

            <DialogFooter className="mt-4 gap-2">
              <Button variant="outline" onClick={() => setOpenCreate(false)} className="rounded-full text-xs font-semibold h-9 px-4">Cancelar</Button>
              <Button onClick={handleCreate} className="rounded-full text-xs font-semibold h-9 px-4">Confirmar</Button>
            </DialogFooter>
          </DialogContent>
        </Dialog>
      )}
    </PurchasePageLayout>
  );
}
