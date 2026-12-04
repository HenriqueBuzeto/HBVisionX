"use client";

import { useState, useMemo } from "react";
import { format } from "date-fns";
import { 
  RefreshCcw, 
  ArrowRightLeft, 
  ShieldAlert, 
  FileText, 
  ShoppingCart, 
  Activity, 
  Search, 
  Scale, 
  Building2, 
  AlertTriangle,
  ArrowRight
} from "lucide-react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogDescription, DialogTitle } from "@/components/ui/dialog";
import { cn } from "@/lib/utils";
import { useStockAudit, OperationalAuditItem, StockIntegrityReconciliation } from "@/hooks/useStockAudit";

export default function AuditoriaPage() {
  const [activeTab, setActiveTab] = useState<"audit" | "reconciliation">("audit");
  const [search, setSearch] = useState("");
  const [operationFilter, setOperationFilter] = useState("all");
  const [discrepancyOnly, setDiscrepancyOnly] = useState(false);
  const [pageIndex, setPageIndex] = useState(0);
  const pageSize = 20;

  const [selectedAudit, setSelectedAudit] = useState<OperationalAuditItem | null>(null);

  const {
    items: auditItems,
    totalCount: auditTotalCount,
    kpis,
    reconciliations,
    reconciliationTotalCount,
    isLoading: isLoadingAudit,
    isReconciliationLoading,
    refetchAll
  } = useStockAudit({
    search: search || undefined,
    operationType: operationFilter !== "all" ? operationFilter : undefined,
    page: pageIndex + 1,
    pageSize,
    onlyDiscrepancies: discrepancyOnly
  });

  const kpisItems: KpiItem[] = useMemo(() => {
    return [
      {
        id: "events",
        label: "Eventos no Período",
        value: String(kpis?.totalEventsInPeriod ?? 0),
        trend: "neutral",
        comparisonLabel: "Trilha imutável",
        comparisonValue: "Auditável"
      },
      {
        id: "critical",
        label: "Operações Críticas",
        value: String(kpis?.criticalOperationsCount ?? 0),
        trend: (kpis?.criticalOperationsCount ?? 0) > 0 ? "negative" : "neutral",
        comparisonLabel: "Risco/Impacto",
        comparisonValue: "Atenção"
      },
      {
        id: "approvals",
        label: "Aprovações",
        value: String(kpis?.approvalsCount ?? 0),
        trend: "positive",
        comparisonLabel: "Governança",
        comparisonValue: "Aprovados"
      },
      {
        id: "reversals",
        label: "Estornos & Reversões",
        value: String(kpis?.reversalsCount ?? 0),
        trend: (kpis?.reversalsCount ?? 0) > 0 ? "negative" : "neutral",
        comparisonLabel: "Retificações",
        comparisonValue: "Estornos"
      },
      {
        id: "manual",
        label: "Ajustes Manuais",
        value: String(kpis?.adjustmentsCount ?? 0),
        trend: "neutral",
        comparisonLabel: "Inventário & Balanço",
        comparisonValue: "Manuais"
      },
      {
        id: "integrity",
        label: "Divergências Integridade",
        value: String(kpis?.integrityEventsCount ?? 0),
        trend: (kpis?.integrityEventsCount ?? 0) > 0 ? "negative" : "positive",
        comparisonLabel: "Ledger vs Saldo",
        comparisonValue: (kpis?.integrityEventsCount ?? 0) > 0 ? "Detectado" : "Zero Erros"
      }
    ];
  }, [kpis]);

  const getOperationIcon = (type: string) => {
    if (type.includes("INVENTORY")) return <ShieldAlert className="w-4 h-4 text-purple-500" />;
    if (type.includes("SALE")) return <ShoppingCart className="w-4 h-4 text-emerald-500" />;
    if (type.includes("TRANSFER")) return <ArrowRightLeft className="w-4 h-4 text-blue-500" />;
    if (type.includes("ADJUSTMENT")) return <Activity className="w-4 h-4 text-amber-500" />;
    return <FileText className="w-4 h-4 text-zinc-500" />;
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Auditoria de Estoque Enterprise"
          subtitle="Governança, trilha imutável de operações e conferência entre o Ledger e os saldos de estoque."
          actions={
            <Button variant="outline" className="h-10 gap-2" onClick={refetchAll}>
              <RefreshCcw className="w-4 h-4" />
              Atualizar
            </Button>
          }
        />
      }
      statusCard={
        <div className="space-y-5">
          {/* 6 KPIs Enterprise */}
          <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6">
            {kpisItems.map((item, i) => (
              <KpiCard key={item.id} item={item} compact index={i} />
            ))}
          </section>

          {/* Abas e Filtros */}
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
            <Tabs
              value={activeTab}
              onValueChange={(v) => {
                setActiveTab(v as any);
                setPageIndex(0);
              }}
              className="w-full sm:w-auto"
            >
              <TabsList className="bg-card border border-border/50">
                <TabsTrigger value="audit" className="gap-2 text-xs">
                  <Activity className="w-3.5 h-3.5" />
                  Trilha Operacional
                </TabsTrigger>
                <TabsTrigger value="reconciliation" className="gap-2 text-xs">
                  <Scale className="w-3.5 h-3.5" />
                  Reconciliação Ledger vs Saldo
                </TabsTrigger>
              </TabsList>
            </Tabs>

            <div className="flex flex-col sm:flex-row items-center gap-2.5">
              <div className="relative w-full sm:w-72">
                <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  type="text"
                  placeholder="Buscar por produto ou documento..."
                  value={search}
                  onChange={(e) => {
                    setSearch(e.target.value);
                    setPageIndex(0);
                  }}
                  className="pl-9 h-9 bg-background/50 text-xs"
                />
              </div>

              {activeTab === "audit" && (
                <Select
                  value={operationFilter}
                  onValueChange={(v) => {
                    setOperationFilter(v);
                    setPageIndex(0);
                  }}
                >
                  <SelectTrigger className="h-9 w-[180px] bg-background/50 text-xs">
                    <SelectValue placeholder="Todas Operações" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Todas as Operações</SelectItem>
                    <SelectItem value="INVENTORY">Ajustes & Inventários</SelectItem>
                    <SelectItem value="SALE">Vendas (PDV)</SelectItem>
                    <SelectItem value="TRANSFER">Transferências</SelectItem>
                    <SelectItem value="CONDITIONAL">Condicional</SelectItem>
                    <SelectItem value="CONSIGNMENT">Consignação</SelectItem>
                  </SelectContent>
                </Select>
              )}

              {activeTab === "reconciliation" && (
                <Button
                  variant={discrepancyOnly ? "destructive" : "outline"}
                  size="sm"
                  className="h-9 text-xs gap-1.5"
                  onClick={() => setDiscrepancyOnly(!discrepancyOnly)}
                >
                  <AlertTriangle className="w-3.5 h-3.5" />
                  {discrepancyOnly ? "Mostrando Apenas Divergências" : "Filtrar Somente Divergências"}
                </Button>
              )}
            </div>
          </div>
        </div>
      }
    >
      <div className="relative min-h-[400px]">
        {activeTab === "audit" ? (
          <RegistryListTable
            columns={[
              {
                key: "data",
                header: "Data / Hora",
                render: (row: OperationalAuditItem) => (
                  <div className="flex flex-col font-mono text-xs">
                    <span className="font-semibold text-foreground">
                      {format(new Date(row.date), "dd/MM/yyyy")}
                    </span>
                    <span className="text-[11px] text-muted-foreground">
                      {format(new Date(row.date), "HH:mm:ss")}
                    </span>
                  </div>
                )
              },
              {
                key: "usuario",
                header: "Usuário / Processo",
                render: (row: OperationalAuditItem) => (
                  <span className="text-foreground text-xs font-medium">
                    {row.userName || "Sistema"}
                  </span>
                )
              },
              {
                key: "operacao",
                header: "Operação",
                render: (row: OperationalAuditItem) => (
                  <div className="flex items-center gap-2">
                    {getOperationIcon(row.operationType)}
                    <span className="text-xs font-semibold uppercase tracking-wide">
                      {row.operationType}
                    </span>
                  </div>
                )
              },
              {
                key: "produto",
                header: "Entidade / Produto",
                render: (row: OperationalAuditItem) => (
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground text-xs truncate max-w-[200px]" title={row.productName}>
                      {row.productName}
                    </span>
                    {row.variantName && (
                      <span className="text-[11px] text-muted-foreground">{row.variantName}</span>
                    )}
                  </div>
                )
              },
              {
                key: "filial",
                header: "Filial",
                render: (row: OperationalAuditItem) => (
                  <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                    <Building2 className="w-3 h-3 shrink-0" />
                    <span>{row.branchName}</span>
                  </div>
                )
              },
              {
                key: "movimentacao",
                header: "Saldo Físico (Antes → Depois)",
                render: (row: OperationalAuditItem) => (
                  <div className="flex items-center gap-2 font-mono text-xs">
                    <span className="text-muted-foreground">{row.physicalBefore}</span>
                    <ArrowRightLeft className="w-3 h-3 text-muted-foreground/40" />
                    <span
                      className={cn(
                        "font-bold px-1.5 py-0.5 rounded",
                        row.physicalDelta > 0
                          ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400"
                          : row.physicalDelta < 0
                          ? "bg-rose-500/10 text-rose-600 dark:text-rose-400"
                          : "bg-muted text-muted-foreground"
                      )}
                    >
                      {row.physicalDelta > 0 ? "+" : ""}
                      {row.physicalDelta}
                    </span>
                    <ArrowRightLeft className="w-3 h-3 text-muted-foreground/40" />
                    <span className="font-bold text-foreground">{row.physicalAfter}</span>
                  </div>
                )
              },
              {
                key: "documento",
                header: "Documento Origem",
                render: (row: OperationalAuditItem) => (
                  <div className="flex flex-col font-mono text-xs">
                    <span className="font-semibold text-foreground">{row.referenceType || "Avulso"}</span>
                    <span className="text-[11px] text-muted-foreground truncate max-w-[130px]">{row.documentNumber || "-"}</span>
                  </div>
                )
              },
              {
                key: "acoes",
                header: "Ações",
                render: (row: OperationalAuditItem) => (
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2 text-xs gap-1"
                    onClick={(e) => {
                      e.stopPropagation();
                      setSelectedAudit(row);
                    }}
                  >
                    Auditar
                    <ArrowRight className="w-3 h-3" />
                  </Button>
                )
              }
            ]}
            data={auditItems}
            rowKey={(row: OperationalAuditItem) => String(row.movementId || row.id || Math.random())}
            isLoading={isLoadingAudit}
            onRowClick={(row: OperationalAuditItem) => setSelectedAudit(row)}
            emptyMessage="Nenhum registro de auditoria operacional encontrado."
            pageIndex={pageIndex}
            pageSize={pageSize}
            totalCount={auditTotalCount}
            onPaginationChange={(pagination: any) => {
              const next = typeof pagination === "function" ? pagination({ pageIndex, pageSize }) : pagination;
              setPageIndex(next.pageIndex);
            }}
          />
        ) : (
          <RegistryListTable
            columns={[
              {
                key: "status",
                header: "Integridade",
                render: (row: StockIntegrityReconciliation) => (
                  <Badge
                    variant="outline"
                    className={cn(
                      "font-semibold text-xs",
                      !row.hasDiscrepancy
                        ? "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border-emerald-500/20"
                        : "bg-rose-500/10 text-rose-600 dark:text-rose-400 border-rose-500/20"
                    )}
                  >
                    {!row.hasDiscrepancy ? "Íntegro" : "Divergente"}
                  </Badge>
                )
              },
              {
                key: "produto",
                header: "Produto & SKU",
                render: (row: StockIntegrityReconciliation) => (
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground text-xs">{row.productName}</span>
                    <span className="text-[11px] text-muted-foreground font-mono">SKU: {row.sku || "N/A"}</span>
                  </div>
                )
              },
              {
                key: "filial",
                header: "Filial",
                render: (row: StockIntegrityReconciliation) => (
                  <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                    <Building2 className="w-3 h-3 shrink-0" />
                    <span>{row.branchName}</span>
                  </div>
                )
              },
              {
                key: "fisico",
                header: "Físico (Saldo vs Ledger)",
                render: (row: StockIntegrityReconciliation) => (
                  <div className="flex flex-col font-mono text-xs">
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-muted-foreground">Saldo: {row.currentStockBalancePhysical}</span>
                      <span className="text-muted-foreground">Ledger: {row.reconciledLedgerSumPhysical}</span>
                    </div>
                    {row.discrepancyPhysical !== 0 && (
                      <span className="text-rose-500 font-bold text-[11px] mt-0.5">
                        Dif: {row.discrepancyPhysical > 0 ? "+" : ""}{row.discrepancyPhysical} un
                      </span>
                    )}
                  </div>
                )
              },
              {
                key: "reservado",
                header: "Reservado (Saldo vs Ativas)",
                render: (row: StockIntegrityReconciliation) => (
                  <div className="flex flex-col font-mono text-xs">
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-muted-foreground">Saldo: {row.currentStockBalanceReserved}</span>
                      <span className="text-muted-foreground">Ativas: {row.activeReservationsSum}</span>
                    </div>
                    {row.discrepancyReserved !== 0 && (
                      <span className="text-rose-500 font-bold text-[11px] mt-0.5">
                        Dif: {row.discrepancyReserved > 0 ? "+" : ""}{row.discrepancyReserved} un
                      </span>
                    )}
                  </div>
                )
              },
              {
                key: "diagnostico",
                header: "Diagnóstico",
                render: (row: StockIntegrityReconciliation) => (
                  <div className="flex flex-col text-xs">
                    <span className="text-foreground">{row.diagnosis}</span>
                    <span className="text-[11px] text-primary/80 mt-0.5 font-medium">{row.recommendedAction}</span>
                  </div>
                )
              }
            ]}
            data={reconciliations}
            rowKey={(row: StockIntegrityReconciliation) => `${row.productId}-${row.branchId}`}
            isLoading={isReconciliationLoading}
            emptyMessage="Nenhuma inconsistência de reconciliação encontrada no estoque."
            pageIndex={pageIndex}
            pageSize={pageSize}
            totalCount={reconciliationTotalCount}
            onPaginationChange={(pagination: any) => {
              const next = typeof pagination === "function" ? pagination({ pageIndex, pageSize }) : pagination;
              setPageIndex(next.pageIndex);
            }}
          />
        )}
      </div>

      {/* Drawer Substituição - Dialog for selected audit item */}
      {selectedAudit && (
        <Dialog open={Boolean(selectedAudit)} onOpenChange={(open) => !open && setSelectedAudit(null)}>
          <DialogContent className="max-w-[640px] rounded-2xl p-0 overflow-hidden">
            <div className="relative border-b bg-card px-6 py-5">
              <DialogTitle className="text-xl font-bold">
                Auditoria de Movimentação {selectedAudit.documentNumber || selectedAudit.movementId}
              </DialogTitle>
              <DialogDescription className="mt-1.5 text-sm text-muted-foreground">
                Executada por <span className="font-semibold text-foreground">{selectedAudit.userName || "Sistema"}</span> em{" "}
                {format(new Date(selectedAudit.date), "dd/MM/yyyy 'às' HH:mm:ss")}
              </DialogDescription>
            </div>

            <div className="px-6 py-5 space-y-4 max-h-[60vh] overflow-auto">
              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">
                    Produto
                  </div>
                  <div className="font-bold text-sm text-foreground">{selectedAudit.productName}</div>
                  {selectedAudit.variantName && (
                    <div className="text-xs text-muted-foreground mt-1">{selectedAudit.variantName}</div>
                  )}
                </div>
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">
                    Filial / Depósito
                  </div>
                  <div className="font-bold text-sm text-foreground">{selectedAudit.branchName}</div>
                </div>
              </div>

              {/* Rastreabilidade Antes / Depois */}
              <div className="p-5 bg-muted/10 dark:bg-muted/5 rounded-xl border border-border/50">
                <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-4 text-center">
                  Impacto Físico no Ledger
                </div>
                <div className="flex items-center justify-between font-mono">
                  <div className="text-center flex-1">
                    <div className="text-[10px] text-muted-foreground uppercase mb-1">Saldo Anterior</div>
                    <div className="text-xl">{selectedAudit.physicalBefore}</div>
                  </div>
                  <div className="flex-1 flex justify-center items-center gap-2">
                    <ArrowRightLeft className="w-4 h-4 text-muted-foreground/30" />
                    <div
                      className={cn(
                        "px-4 py-1.5 rounded-full font-bold text-xl border",
                        selectedAudit.physicalDelta > 0
                          ? "bg-emerald-500/10 border-emerald-500/20 text-emerald-600 dark:text-emerald-400"
                          : selectedAudit.physicalDelta < 0
                          ? "bg-rose-500/10 border-rose-500/20 text-rose-600 dark:text-rose-400"
                          : "bg-muted border-border text-muted-foreground"
                      )}
                    >
                      {selectedAudit.physicalDelta > 0 ? "+" : ""}
                      {selectedAudit.physicalDelta}
                    </div>
                    <ArrowRightLeft className="w-4 h-4 text-muted-foreground/30" />
                  </div>
                  <div className="text-center flex-1">
                    <div className="text-[10px] text-muted-foreground uppercase mb-1">Saldo Resultante</div>
                    <div className="text-xl font-bold">{selectedAudit.physicalAfter}</div>
                  </div>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">
                    Tipo de Operação
                  </div>
                  <div className="font-mono text-xs font-semibold">{selectedAudit.operationType}</div>
                </div>
                <div className="p-4 bg-muted/20 rounded-xl border border-border/50">
                  <div className="text-xs font-semibold uppercase tracking-wider text-muted-foreground mb-1">
                    Documento de Referência
                  </div>
                  <div className="font-mono text-xs font-bold">{selectedAudit.documentNumber || "-"}</div>
                </div>
              </div>

              <div className="p-4 bg-muted/10 rounded-xl border border-border/40 text-xs text-muted-foreground space-y-1">
                <div className="font-semibold text-foreground">Garantia de Imutabilidade</div>
                <div>ID do Movimento Ledger: <span className="font-mono text-[11px]">{selectedAudit.movementId}</span></div>
                <div>Esta transação foi consolidada no Ledger e não pode ser editada nem excluída.</div>
              </div>
            </div>

            <div className="border-t bg-muted/30 px-6 py-4 flex items-center justify-end">
              <Button variant="ghost" onClick={() => setSelectedAudit(null)}>
                Fechar
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      )}
    </RegistryPageLayout>
  );
}
