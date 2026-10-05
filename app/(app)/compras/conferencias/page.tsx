"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";

// Components
import { PurchasePageLayout, PurchaseFilters, PurchaseDataTable, PurchaseColumnDef } from "@/features/purchases/shared/components/PurchaseCore";
import { PurchasePageHeader } from "@/features/purchases/shared/components/PurchasePageHeader";
import { PurchaseKpiGrid, PurchaseKpi } from "@/features/purchases/shared/components/PurchaseKpiGrid";
import { PurchaseStatusBadge } from "@/features/purchases/shared/components/PurchaseStatusBadge";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { PurchaseTripleCheckTable } from "@/features/purchases/reconciliations/components/PurchaseTripleCheckTable";
import { ResolveDivergenceModal } from "@/features/purchases/reconciliations/components/ResolveDivergenceModal";
import { OverrideDivergenceModal } from "@/features/purchases/reconciliations/components/OverrideDivergenceModal";
import { SubmitApprovalModal } from "@/features/purchases/reconciliations/components/SubmitApprovalModal";
import { PurchaseCostCompositionTab } from "@/features/purchases/reconciliations/components/PurchaseCostCompositionTab";
import { PurchaseFinancialPlanTab } from "@/features/purchases/reconciliations/components/PurchaseFinancialPlanTab";
import { PurchaseEfetivacaoTab } from "@/features/purchases/reconciliations/components/PurchaseEfetivacaoTab";
import { PurchaseAuditoriaTab } from "@/features/purchases/reconciliations/components/PurchaseAuditoriaTab";
import { useQuery } from "@tanstack/react-query";
import { reconciliationKeys } from "@/features/purchases/reconciliations/hooks/usePurchaseReconciliationWorkflow";
import { PurchaseReconciliationDivergence } from "@/features/purchases/reconciliations/types/purchase-reconciliation";

// Icons
import {
  RefreshCcw, ArrowLeft, ShieldCheck, AlertTriangle, FileText,
  Clock, CheckCircle, PackageOpen, AlertOctagon, Link2, DollarSign
} from "lucide-react";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialFilterState } from "@/components/financial/types";

export default function ConferenciasCompraPage() {
  const [view, setView] = useState<"list" | "details">("list");
  const [loading, setLoading] = useState(false);
  const [reconciliations, setReconciliations] = useState<any[]>([]);
  const [kpisData, setKpisData] = useState<any>({
    awaitingReceipt: 0,
    awaitingReview: 0,
    withDivergences: 0,
    awaitingApproval: 0,
    readyToPost: 0,
    totalPendingValue: 0
  });

  const [filterState, setFilterState] = useState<FinancialFilterState>({ period: "30days", status: "all" });
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [selectedRecord, setSelectedRecord] = useState<any | null>(null);
  const [hasError, setHasError] = useState(false);
  
  const [resolveModalOpen, setResolveModalOpen] = useState(false);
  const [overrideModalOpen, setOverrideModalOpen] = useState(false);
  const [submitModalOpen, setSubmitModalOpen] = useState(false);
  const [selectedDivergence, setSelectedDivergence] = useState<PurchaseReconciliationDivergence | null>(null);

  // Load details via React Query when on 'details' view
  const { data: detailItems, isLoading: isLoadingItems } = useQuery({
    queryKey: reconciliationKeys.items(selectedId || ""),
    queryFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${selectedId}/items`);
      if (!res.ok) throw new Error("Erro ao carregar itens");
      return res.json();
    },
    enabled: !!selectedId && view === "details"
  });

  const { data: detailDivergences, isLoading: isLoadingDivergences, refetch: refetchDivergences } = useQuery({
    queryKey: reconciliationKeys.divergences(selectedId || ""),
    queryFn: async () => {
      const res = await fetch(`/api/purchase-reconciliations/${selectedId}/divergences`);
      if (!res.ok) throw new Error("Erro ao carregar divergências");
      return res.json();
    },
    enabled: !!selectedId && view === "details"
  });

  // Load KPI and List
  const loadInitialData = async () => {
    setLoading(true);
    setHasError(false);
    try {
      const kpiRes = await fetch("/api/purchase-reconciliations/dashboard-metrics");
      if (kpiRes.ok) {
        const data = await kpiRes.json();
        setKpisData(data);
      }
      
      const listRes = await fetch(`/api/purchase-reconciliations?status=${filterState.status || "all"}&searchQuery=${filterState.searchQuery || ""}`);
      if (listRes.ok) {
        const listData = await listRes.json();
        setReconciliations(listData.items || []);
      }
    } catch (err) {
      if (process.env.NEXT_PUBLIC_ENABLE_PURCHASE_RECONCILIATION_MOCKS === 'true') {
        console.log("Mocking initial purchase reconciliations data");
        setReconciliations([
          { 
            id: "1", number: "CONF-2608-001", supplierName: "Essilor Amazonia", supplierInvoiceId: "NF-99881", 
            totalRecognizedAmount: 5400.00, status: "DIVERGENT", createdAt: "2026-08-03T10:00:00Z", version: 2 
          },
          { 
            id: "2", number: "CONF-2608-002", supplierName: "Luxottica BR", supplierInvoiceId: "NF-10293", 
            totalRecognizedAmount: 12500.50, status: "PENDING_REVIEW", createdAt: "2026-08-04T14:30:00Z", version: 1 
          },
          { 
            id: "3", number: "CONF-2608-003", supplierName: "Safilo Group", supplierInvoiceId: "NF-55112", 
            totalRecognizedAmount: 3200.00, status: "READY_TO_POST", createdAt: "2026-08-02T09:00:00Z", version: 3 
          }
        ]);
      } else {
        toast.error("Não foi possível carregar os dados. A API está indisponível.");
        setReconciliations([]);
        setHasError(true);
      }
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadInitialData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterState]);

  // KPIs definition
  const kpis: PurchaseKpi[] = useMemo(() => {
    return [
      {
        id: "kpi_divergences",
        title: "Com Divergências",
        value: kpisData.withDivergences || 1,
        format: "number",
        iconName: "alert-triangle",
        changeLabel: "Atenção requerida"
      },
      {
        id: "kpi_pending_review",
        title: "Aguardando Revisão",
        value: kpisData.awaitingReview || 2,
        format: "number",
        iconName: "clock",
        changeLabel: "Conferências abertas"
      },
      {
        id: "kpi_ready_to_post",
        title: "Pronto p/ Lançamento",
        value: kpisData.readyToPost || 1,
        format: "number",
        iconName: "shield-check",
        changeLabel: "Financeiro / Estoque"
      },
      {
        id: "kpi_total_value",
        title: "Valor Pendente",
        value: kpisData.totalPendingValue || 17900.50,
        format: "currency",
        iconName: "dollar-sign",
        changeLabel: "Total financeiro em trânsito"
      }
    ];
  }, [kpisData]);

  // Columns definition
  const columns: PurchaseColumnDef<any>[] = [
    {
      id: "codigo",
      header: "Número da Conferência",
      cell: (row) => <span className="font-mono font-bold text-foreground">{row.number}</span>,
      enableSorting: true,
      sortingKey: "number"
    },
    {
      id: "fornecedor",
      header: "Fornecedor",
      cell: (row) => <span>{row.supplierName}</span>,
      enableSorting: true,
      sortingKey: "supplierName"
    },
    {
      id: "nf",
      header: "Nota Fiscal",
      cell: (row) => <span className="text-muted-foreground">{row.supplierInvoiceId}</span>,
    },
    {
      id: "valor",
      header: "Valor Reconhecido",
      cell: (row) => <span className="font-bold">{formatBRL(row.totalRecognizedAmount * 100)}</span>,
      enableSorting: true,
      sortingKey: "totalRecognizedAmount"
    },
    {
      id: "data",
      header: "Criado Em",
      cell: (row) => <span>{new Date(row.createdAt).toLocaleDateString("pt-BR")}</span>,
      enableSorting: true,
      sortingKey: "createdAt"
    },
    {
      id: "status",
      header: "Status",
      cell: (row) => (
        <span className={cn(
          "px-2.5 py-0.5 rounded-full text-[10px] font-bold uppercase",
          row.status === "READY_TO_POST" && "bg-emerald-500/10 text-emerald-500",
          row.status === "PENDING_REVIEW" && "bg-amber-500/10 text-amber-500",
          row.status === "PENDING_PHYSICAL_RECEIPT" && "bg-zinc-500/10 text-zinc-500",
          row.status === "DIVERGENT" && "bg-rose-500/10 text-rose-500",
          row.status === "PENDING_APPROVAL" && "bg-blue-500/10 text-blue-500",
          row.status === "POSTED" && "bg-purple-500/10 text-purple-500"
        )}>
          {row.status.replace(/_/g, ' ')}
        </span>
      )
    }
  ];

  const handleOpenDetails = async (id: string) => {
    setLoading(true);
    setSelectedId(id);
    try {
      const res = await fetch(`/api/purchase-reconciliations/${id}`);
      if (res.ok) {
        const data = await res.json();
        setSelectedRecord(data);
      } else {
        setSelectedRecord(reconciliations.find(o => o.id === id));
      }
      setView("details");
    } catch (err) {
      if (process.env.NEXT_PUBLIC_ENABLE_PURCHASE_RECONCILIATION_MOCKS === 'true') {
        setSelectedRecord(reconciliations.find(o => o.id === id));
        setView("details");
      } else {
        toast.error("Não foi possível carregar os detalhes. A API está indisponível.");
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <PurchasePageLayout isLoading={loading}>
      {view === "list" && (
        <>
          <PurchasePageHeader
            title="Conferência Comercial (Tríplice Checagem)"
            description="Motor de resolução de divergências fiscais e físicas, composição de custo e liberação financeira."
            breadcrumbs={[
              { label: "Compras" },
              { label: "Conferências" }
            ]}
            actions={
              <div className="flex items-center gap-2">
                <Button variant="outline" size="sm" onClick={loadInitialData} className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center">
                  <RefreshCcw className="h-4 w-4" />
                </Button>
              </div>
            }
          />

          <PurchaseKpiGrid kpis={kpis} />

          <div className="mt-6">
            <PurchaseFilters
              onChange={setFilterState}
              options={{
                statuses: [
                  { id: "all", name: "Todos" },
                  { id: "PENDING_REVIEW", name: "Aguardando Revisão" },
                  { id: "DIVERGENT", name: "Divergente" },
                  { id: "READY_TO_POST", name: "Pronto" }
                ]
              }}
            />
            
            {hasError ? (
              <div className="flex flex-col items-center justify-center py-12 border border-dashed rounded-md bg-destructive/5 space-y-4">
                <AlertOctagon className="h-10 w-10 text-destructive" />
                <div className="text-center">
                  <h3 className="text-lg font-medium">Não foi possível carregar as conferências</h3>
                  <p className="text-sm text-muted-foreground mt-1">A API de Compras está indisponível no momento.</p>
                </div>
                <Button onClick={loadInitialData} variant="outline" className="mt-4">
                  <RefreshCcw className="mr-2 h-4 w-4" />
                  Tentar novamente
                </Button>
              </div>
            ) : (
              <PurchaseDataTable
                columns={columns}
                data={reconciliations}
                loading={loading}
                onRowClick={(row) => handleOpenDetails(row.id)}
                emptyStateMessage="Nenhuma conferência encontrada para o filtro atual."
              />
            )}
          </div>
        </>
      )}

      {view === "details" && selectedRecord && (
        <div className="space-y-6">
          <div className="flex items-center justify-between border-b pb-4">
            <div className="flex items-center gap-3">
              <Button variant="ghost" size="sm" onClick={() => setView("list")} className="h-8 w-8 rounded-full p-0">
                <ArrowLeft className="h-4 w-4" />
              </Button>
              <div>
                <h1 className="text-lg font-bold text-foreground">Conferência {selectedRecord.number}</h1>
                <p className="text-xs text-muted-foreground">Ciclo de resolução de divergências e aprovação final.</p>
              </div>
            </div>

            <div className="flex items-center gap-2">
              {selectedRecord.status === "DIVERGENT" && (
                <Button size="sm" className="rounded-full gap-1.5 text-xs font-semibold bg-rose-500 hover:bg-rose-600 text-white" onClick={() => {
                  const firstDivergence = detailDivergences?.find((d: any) => d.isActive);
                  if (firstDivergence) {
                    setSelectedDivergence(firstDivergence);
                    setResolveModalOpen(true);
                  } else {
                    toast.info("Nenhuma divergência ativa encontrada.");
                  }
                }}>
                  <AlertOctagon className="h-4 w-4" />
                  Resolver Divergências
                </Button>
              )}
              {selectedRecord.status === "READY_TO_POST" && (
                <Button size="sm" className="rounded-full bg-emerald-500 hover:bg-emerald-600 text-white gap-1.5 text-xs font-semibold" onClick={() => setSubmitModalOpen(true)}>
                  <ShieldCheck className="h-4 w-4" />
                  Gerar Contas a Pagar & Estoque
                </Button>
              )}
            </div>
          </div>

          <Tabs defaultValue="resumo" className="w-full text-xs">
            <TabsList className="bg-muted/40 rounded-full p-1 border">
              <TabsTrigger value="resumo" className="rounded-full px-4 py-1.5">Resumo</TabsTrigger>
              <TabsTrigger value="itens" className="rounded-full px-4 py-1.5">Tríplice Checagem</TabsTrigger>
              <TabsTrigger value="divergencias" className="rounded-full px-4 py-1.5">Divergências Encontradas</TabsTrigger>
              <TabsTrigger value="cost-composition" className="rounded-full px-4 py-1.5">Composição de Custos</TabsTrigger>
              <TabsTrigger value="financial-plan" className="rounded-full px-4 py-1.5">Planejamento Financeiro</TabsTrigger>
              <TabsTrigger value="efetivacao" className="rounded-full px-4 py-1.5 font-bold text-primary">Efetivação</TabsTrigger>
              <TabsTrigger value="auditoria" className="rounded-full px-4 py-1.5">Auditoria</TabsTrigger>
            </TabsList>

            <TabsContent value="resumo" className="mt-6 space-y-4">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                <div className="bg-white dark:bg-card p-5 rounded-2xl border space-y-3">
                  <h3 className="font-bold text-sm">Dados do Documento</h3>
                  <div className="grid grid-cols-2 gap-4">
                    <div>
                      <span className="text-muted-foreground block">Fornecedor</span>
                      <span className="font-bold">{selectedRecord.supplierName}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block">Nota Fiscal (XML)</span>
                      <span className="font-bold text-foreground">{selectedRecord.supplierInvoiceId}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block">Valor Reconhecido</span>
                      <span className="font-bold text-sm text-primary">{formatBRL(selectedRecord.totalRecognizedAmount * 100)}</span>
                    </div>
                    <div>
                      <span className="text-muted-foreground block">Status Atual</span>
                      <span className="font-bold uppercase text-[10px]">{selectedRecord.status.replace(/_/g, ' ')}</span>
                    </div>
                  </div>
                </div>

                <div className="bg-white dark:bg-card p-5 rounded-2xl border space-y-3">
                  <h3 className="font-bold text-sm">Vínculos</h3>
                  <div className="space-y-2 mt-4">
                    <div className="flex items-center gap-3 p-3 bg-muted/30 rounded-xl border">
                      <Link2 className="h-4 w-4 text-muted-foreground" />
                      <div>
                        <div className="font-bold">Pedidos de Compra (Primary)</div>
                        <div className="text-muted-foreground">Vinculado automaticamente na triagem</div>
                      </div>
                    </div>
                    <div className="flex items-center gap-3 p-3 bg-muted/30 rounded-xl border">
                      <PackageOpen className="h-4 w-4 text-muted-foreground" />
                      <div>
                        <div className="font-bold">Recebimentos Físicos Associados</div>
                        <div className="text-muted-foreground">Volume de caixas conferidas no almoxarifado</div>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </TabsContent>
            
            <TabsContent value="itens" className="mt-6">
              <PurchaseTripleCheckTable items={detailItems || []} isLoading={isLoadingItems} />
            </TabsContent>

            <TabsContent value="cost-composition" className="mt-6">
              <PurchaseCostCompositionTab 
                reconciliation={selectedRecord} 
                items={detailItems || []} 
              />
            </TabsContent>

            <TabsContent value="financial-plan" className="mt-6">
              <PurchaseFinancialPlanTab reconciliation={selectedRecord} />
            </TabsContent>

            <TabsContent value="efetivacao" className="mt-6">
              <PurchaseEfetivacaoTab 
                reconciliation={selectedRecord} 
                onNavigateTab={(tab) => {
                  const triggers = document.querySelectorAll(`[data-state]`);
                  const tabTrigger = Array.from(triggers).find(t => t.getAttribute('value') === tab) as HTMLElement;
                  if (tabTrigger) tabTrigger.click();
                }}
                onEfetivar={() => setSubmitModalOpen(true)}
              />
            </TabsContent>

            <TabsContent value="auditoria" className="mt-6">
              <PurchaseAuditoriaTab reconciliation={selectedRecord} />
            </TabsContent>
            
            <TabsContent value="divergencias" className="mt-6">
              {isLoadingDivergences ? (
                <div className="text-center p-8 text-muted-foreground">Carregando divergências...</div>
              ) : !detailDivergences || detailDivergences.filter((d: any) => d.isActive).length === 0 ? (
                <div className="bg-white dark:bg-card p-10 rounded-2xl border text-center text-emerald-600 flex flex-col items-center justify-center">
                  <CheckCircle className="h-10 w-10 mb-4 text-emerald-500/50" />
                  <p className="font-bold text-sm">Nenhuma divergência ativa</p>
                  <p className="text-xs text-muted-foreground mt-1">Todos os itens e valores estão perfeitamente conciliados ou já foram resolvidos.</p>
                </div>
              ) : (
                <div className="space-y-4">
                  {detailDivergences.filter((d: any) => d.isActive).map((divergence: any) => (
                    <div key={divergence.id} className="bg-white dark:bg-card p-5 rounded-2xl border flex flex-col md:flex-row justify-between items-start md:items-center gap-4">
                      <div className="flex gap-4 items-start">
                        <div className="bg-rose-500/10 p-3 rounded-full shrink-0">
                          <AlertTriangle className="h-5 w-5 text-rose-500" />
                        </div>
                        <div>
                          <h4 className="font-bold text-sm text-foreground flex items-center gap-2">
                            {divergence.code.replace(/_/g, ' ')}
                            {divergence.blocksApproval && (
                              <span className="bg-rose-500/10 text-rose-600 text-[10px] px-2 py-0.5 rounded-full uppercase">Impeditivo</span>
                            )}
                          </h4>
                          <div className="text-xs text-muted-foreground mt-1 space-x-4">
                            <span>Esperado: {formatBRL(divergence.expectedValue * 100)}</span>
                            <span>Encontrado: {formatBRL(divergence.actualValue * 100)}</span>
                            <span className="text-rose-500 font-medium">Dif: {formatBRL(divergence.absoluteDifference * 100)}</span>
                          </div>
                        </div>
                      </div>
                      <div className="flex gap-2 w-full md:w-auto">
                        <Button 
                          variant="outline" 
                          size="sm" 
                          className="w-full md:w-auto text-rose-600 hover:text-rose-700 hover:bg-rose-50 border-rose-200"
                          onClick={() => {
                            setSelectedDivergence(divergence);
                            setOverrideModalOpen(true);
                          }}
                        >
                          Override (Aceitar Risco)
                        </Button>
                        <Button 
                          size="sm" 
                          className="w-full md:w-auto"
                          onClick={() => {
                            setSelectedDivergence(divergence);
                            setResolveModalOpen(true);
                          }}
                        >
                          Resolver
                        </Button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </TabsContent>
          </Tabs>

          <ResolveDivergenceModal 
            open={resolveModalOpen} 
            onOpenChange={setResolveModalOpen}
            reconciliationId={selectedId || ""}
            divergence={selectedDivergence}
            onSuccess={() => refetchDivergences()}
          />

          <OverrideDivergenceModal 
            open={overrideModalOpen} 
            onOpenChange={setOverrideModalOpen}
            reconciliationId={selectedId || ""}
            divergence={selectedDivergence}
            onSuccess={() => refetchDivergences()}
          />

          <SubmitApprovalModal
            open={submitModalOpen}
            onOpenChange={setSubmitModalOpen}
            reconciliationId={selectedId || ""}
            version={selectedRecord?.version || 1}
            onSuccess={() => {
              loadInitialData();
              setView("list");
            }}
          />
        </div>
      )}
    </PurchasePageLayout>
  );
}
