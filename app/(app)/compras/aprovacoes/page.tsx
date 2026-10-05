"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import { useRouter } from "next/navigation";

// Reusable Enterprise Visual Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";

// Primitives
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle, SheetFooter } from "@/components/ui/sheet";
import { Textarea } from "@/components/ui/textarea";

// Icons
import { Check, X, ArrowLeft, RotateCcw, RefreshCcw, ShieldCheck, History } from "lucide-react";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";

type PendingApproval = {
  id: string;
  code: string;
  supplierName: string;
  nfe: string;
  amount: number;
  requester: string;
  level: string;
  date: string;
  status: string;
};

export default function AprovacoesPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days", status: "PENDING_APPROVAL" });
  
  const [pending, setPending] = useState<PendingApproval[]>([
    { id: "1", code: "PC-0088", supplierName: "Sáfilo do Brasil", nfe: "92183", amount: 12500.00, requester: "Lucas Souza", level: "Gerência", date: "2026-07-07T14:30:00Z", status: "PENDING_APPROVAL" },
    { id: "2", code: "PC-0091", supplierName: "Luxottica Brasil", nfe: "14502", amount: 32000.00, requester: "Clara Reis", level: "Diretoria", date: "2026-07-08T09:00:00Z", status: "PENDING_APPROVAL" }
  ]);

  const [selectedApproval, setSelectedApproval] = useState<PendingApproval | null>(null);
  const [rejectReason, setRejectReason] = useState("");
  const [openReject, setOpenReject] = useState(false);
  const [openReturn, setOpenReturn] = useState(false);
  const [openDetails, setOpenDetails] = useState(false);

  const loadData = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 200);
  };

  useEffect(() => {
    loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterState]);

  const handleApprove = (id: string) => {
    setPending((prev) => prev.filter((p) => p.id !== id));
    toast.success("Compra aprovada com sucesso!");
    setOpenDetails(false);
  };

  const handleReject = () => {
    if (!selectedApproval) return;
    if (!rejectReason.trim()) {
      toast.error("Insira o motivo da rejeição.");
      return;
    }
    setPending((prev) => prev.filter((p) => p.id !== selectedApproval.id));
    toast.success("Compra rejeitada!");
    setOpenReject(false);
    setOpenDetails(false);
    setRejectReason("");
  };

  const handleReturn = () => {
    if (!selectedApproval) return;
    if (!rejectReason.trim()) {
      toast.error("Insira o motivo da devolução.");
      return;
    }
    setPending((prev) => prev.filter((p) => p.id !== selectedApproval.id));
    toast.success("Compra devolvida para correção!");
    setOpenReturn(false);
    setOpenDetails(false);
    setRejectReason("");
  };

  const openApprovalDrawer = (approval: PendingApproval) => {
    setSelectedApproval(approval);
    setOpenDetails(true);
  };

  const kpis: PurchaseKpi[] = useMemo(() => {
    return [
      {
        id: "kpi_pendentes",
        title: "Pendentes",
        value: pending.length,
        format: "number",
        iconName: "clock",
        color: "orange"
      },
      {
        id: "kpi_minhas",
        title: "Minhas Aprovações",
        value: pending.length,
        format: "number",
        iconName: "user",
        color: "blue"
      },
      {
        id: "kpi_aprovadas",
        title: "Aprovadas Hoje",
        value: 3,
        format: "number",
        iconName: "check-circle-2",
        color: "emerald"
      },
      {
        id: "kpi_rejeitadas",
        title: "Rejeitadas",
        value: 1,
        format: "number",
        iconName: "x-circle",
        color: "rose"
      },
      {
        id: "kpi_devolvidas",
        title: "Devolvidas",
        value: 2,
        format: "number",
        iconName: "rotate-ccw",
        color: "default"
      },
      {
        id: "kpi_valor_pendente",
        title: "Valor Aguardando",
        value: pending.reduce((acc, p) => acc + p.amount, 0),
        format: "currency",
        iconName: "dollar-sign",
        color: "default"
      }
    ];
  }, [pending]);

  const columns: PurchaseColumnDef<any>[] = [
    {
      id: "compra",
      header: "Compra",
      cell: (row) => <span className="font-mono font-bold text-foreground">{row.code}</span>
    },
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => <span>{row.supplierName}</span>
    },
    {
      id: "valor",
      header: "Valor",
      cell: (row) => <span className="font-bold text-primary">{formatBRL(row.amount * 100)}</span>,
      enableSorting: true,
      sortingKey: "amount"
    },
    {
      id: "solicitante",
      header: "Solicitante",
      cell: (row) => <span>{row.requester}</span>
    },
    {
      id: "nivel",
      header: "Nível",
      cell: (row) => <Badge variant="outline" className="font-medium">{row.level}</Badge>
    },
    {
      id: "criado_em",
      header: "Criado em",
      cell: (row) => <span>{new Date(row.date).toLocaleDateString("pt-BR")}</span>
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
        title="Aprovações de Compras"
        description="Avalie e delibere sobre conciliações que exigem alçada de aprovação gerencial ou de diretoria."
        breadcrumbs={[
          { label: "Compras" },
          { label: "Aprovações" }
        ]}
        actions={
          <Button variant="outline" size="sm" onClick={loadData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
            <RefreshCcw className="h-4 w-4" />
          </Button>
        }
      />

      <div className="space-y-6">
        <PurchaseFilters 
          onChange={setFilterState}
          options={{
            statuses: [
              { name: "Pendente de Aprovação", id: "PENDING_APPROVAL" },
              { name: "Aprovado", id: "APPROVED" },
              { name: "Rejeitado", id: "REJECTED" }
            ]
          }}
        />

        <PurchaseKpiGrid kpis={kpis} loading={loading} />

        <div className="mt-6">
          <PurchaseDataTable 
            data={pending}
            columns={columns}
            loading={loading}
            onRowClick={(row) => openApprovalDrawer(row)}
          />
        </div>
      </div>

      <Sheet open={openDetails} onOpenChange={setOpenDetails}>
        <SheetContent side="right" className="w-[400px] sm:w-[540px] border-l p-0 flex flex-col h-full bg-white dark:bg-card">
          {selectedApproval && (
            <>
              <div className="px-6 py-4 border-b shrink-0 flex justify-between items-center bg-muted/20">
                <SheetHeader className="text-left space-y-0">
                  <SheetTitle className="text-lg">Avaliação de Compra</SheetTitle>
                  <SheetDescription>
                    {selectedApproval.code} • {selectedApproval.supplierName}
                  </SheetDescription>
                </SheetHeader>
                <Badge variant="outline" className="bg-orange-50 text-orange-700 border-orange-200">
                  Pendente
                </Badge>
              </div>

              <div className="px-6 py-6 overflow-y-auto flex-1 space-y-6">
                <div className="space-y-4">
                  <h3 className="text-sm font-semibold text-muted-foreground uppercase tracking-wider">Resumo da Compra</h3>
                  
                  <div className="grid grid-cols-2 gap-4 text-sm bg-muted/10 p-4 rounded-lg border border-muted/50">
                    <div>
                      <span className="text-muted-foreground block mb-1">Fornecedor</span>
                      <span className="font-semibold">{selectedApproval.supplierName}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-1">Valor Total (NF)</span>
                      <span className="font-semibold text-base text-primary">{formatBRL(selectedApproval.amount * 100)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-1">Pedido</span>
                      <span>{selectedApproval.code}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block mb-1">NF-e Vinculada</span>
                      <span>{selectedApproval.nfe}</span>
                    </div>
                  </div>
                </div>

                <div className="space-y-4">
                  <h3 className="text-sm font-semibold text-muted-foreground uppercase tracking-wider">Análise de Divergências</h3>
                  <div className="flex items-center gap-2 text-sm p-3 bg-emerald-50 text-emerald-800 border border-emerald-200 rounded-md">
                    <ShieldCheck className="h-4 w-4" />
                    <span>Nenhuma divergência grave (Quantidade/Preço OK)</span>
                  </div>
                </div>

                <div className="space-y-4">
                  <h3 className="text-sm font-semibold text-muted-foreground uppercase tracking-wider">Composição de Custos</h3>
                  <div className="text-sm border rounded-md divide-y">
                    <div className="flex justify-between p-3">
                      <span className="text-muted-foreground">Valor dos Produtos</span>
                      <span className="font-medium">{formatBRL((selectedApproval.amount - 200) * 100)}</span>
                    </div>
                    <div className="flex justify-between p-3 bg-orange-50/50">
                      <span className="text-muted-foreground">Frete (Rateio)</span>
                      <span className="font-medium text-orange-600">+{formatBRL(200 * 100)}</span>
                    </div>
                    <div className="flex justify-between p-3 font-semibold bg-muted/20">
                      <span>Custo Efetivo Total</span>
                      <span className="text-primary">{formatBRL(selectedApproval.amount * 100)}</span>
                    </div>
                  </div>
                </div>

                <div className="space-y-4">
                  <h3 className="text-sm font-semibold text-muted-foreground uppercase tracking-wider">Histórico de Aprovações</h3>
                  <div className="text-sm p-4 border rounded-md space-y-3">
                    <div className="flex justify-between items-start">
                      <div className="flex gap-2 items-center">
                        <Check className="h-4 w-4 text-emerald-500" />
                        <span className="font-medium">João Silva (Gerência)</span>
                      </div>
                      <span className="text-muted-foreground text-xs">Ontem, 16:45</span>
                    </div>
                    <div className="flex justify-between items-start text-muted-foreground">
                      <div className="flex gap-2 items-center">
                        <History className="h-4 w-4" />
                        <span>Aguardando (Diretoria)</span>
                      </div>
                      <span className="text-xs">Agora</span>
                    </div>
                  </div>
                </div>
              </div>

              <div className="px-6 py-4 border-t shrink-0 flex flex-col sm:flex-row gap-2 bg-muted/10">
                <Button 
                  variant="outline" 
                  className="flex-1 border-rose-200 text-rose-600 hover:bg-rose-50 hover:text-rose-700 bg-white"
                  onClick={() => setOpenReject(true)}
                >
                  <X className="h-4 w-4 mr-2" /> Rejeitar
                </Button>
                <Button 
                  variant="outline" 
                  className="flex-1 border-amber-200 text-amber-600 hover:bg-amber-50 hover:text-amber-700 bg-white"
                  onClick={() => setOpenReturn(true)}
                >
                  <RotateCcw className="h-4 w-4 mr-2" /> Devolver
                </Button>
                <Button 
                  className="flex-1 bg-emerald-600 hover:bg-emerald-700 text-white"
                  onClick={() => handleApprove(selectedApproval.id)}
                >
                  <Check className="h-4 w-4 mr-2" /> Aprovar
                </Button>
              </div>
            </>
          )}
        </SheetContent>
      </Sheet>

      <Dialog open={openReject} onOpenChange={setOpenReject}>
        <DialogContent className="sm:max-w-[425px]">
          <DialogHeader>
            <DialogTitle className="text-rose-600">Rejeitar Compra</DialogTitle>
            <DialogDescription>
              A rejeição cancelará definitivamente esta conciliação de compra. Insira o motivo obrigatório.
            </DialogDescription>
          </DialogHeader>
          <div className="py-4">
            <Textarea
              placeholder="Descreva o motivo da rejeição..."
              value={rejectReason}
              onChange={(e) => setRejectReason(e.target.value)}
              className="min-h-[100px]"
            />
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenReject(false)} className="rounded-full">Cancelar</Button>
            <Button onClick={handleReject} className="rounded-full bg-rose-600 hover:bg-rose-700 text-white">Confirmar Rejeição</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <Dialog open={openReturn} onOpenChange={setOpenReturn}>
        <DialogContent className="sm:max-w-[425px]">
          <DialogHeader>
            <DialogTitle className="text-amber-600">Devolver para Correção</DialogTitle>
            <DialogDescription>
              A conciliação voltará para o status de conferência. O responsável será notificado para corrigir.
            </DialogDescription>
          </DialogHeader>
          <div className="py-4">
            <Textarea
              placeholder="O que precisa ser corrigido?"
              value={rejectReason}
              onChange={(e) => setRejectReason(e.target.value)}
              className="min-h-[100px]"
            />
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setOpenReturn(false)} className="rounded-full">Cancelar</Button>
            <Button onClick={handleReturn} className="rounded-full bg-amber-600 hover:bg-amber-700 text-white">Devolver Compra</Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </PurchasePageLayout>
  );
}
