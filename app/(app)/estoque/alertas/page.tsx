"use client";

import React, { useState, useMemo } from "react";
import { 
  AlertTriangle, 
  Clock, 
  ArrowRight, 
  ShieldAlert, 
  Search, 
  RefreshCcw, 
  PackageMinus, 
  TrendingUp, 
  Layers,
  Building2,
  UserCheck
} from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { useStockAlerts, StockAlertItem } from "@/hooks/useStockAlerts";
import { AlertDetailDrawer } from "./_components/AlertDetailDrawer";

export default function AlertasEstoquePage() {
  const [search, setSearch] = useState("");
  const [severityFilter, setSeverityFilter] = useState("all");
  const [categoryFilter, setCategoryFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState("all");
  const [pageIndex, setPageIndex] = useState(0);
  const pageSize = 20;

  const [selectedAlert, setSelectedAlert] = useState<StockAlertItem | null>(null);

  const {
    alerts,
    totalCount,
    kpis,
    isLoading,
    refetch,
    executeAction,
    isActionLoading
  } = useStockAlerts({
    search: search || undefined,
    severity: severityFilter !== "all" ? severityFilter : undefined,
    category: categoryFilter !== "all" ? categoryFilter : undefined,
    status: statusFilter !== "all" ? statusFilter : undefined,
    page: pageIndex + 1,
    pageSize
  });

  const getSeverityBadgeClass = (severity: string) => {
    switch (severity) {
      case "CRITICAL":
        return "bg-rose-500/10 text-rose-600 dark:text-rose-400 border-rose-500/20";
      case "HIGH":
        return "bg-amber-500/10 text-amber-600 dark:text-amber-400 border-amber-500/20";
      case "MEDIUM":
        return "bg-yellow-500/10 text-yellow-600 dark:text-yellow-400 border-yellow-500/20";
      default:
        return "bg-blue-500/10 text-blue-600 dark:text-blue-400 border-blue-500/20";
    }
  };

  const getStatusBadgeClass = (status: string) => {
    switch (status) {
      case "RESOLVED":
        return "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border-emerald-500/20";
      case "ACKNOWLEDGED":
      case "IN_PROGRESS":
        return "bg-blue-500/10 text-blue-600 dark:text-blue-400 border-blue-500/20";
      case "REOPENED":
        return "bg-purple-500/10 text-purple-600 dark:text-purple-400 border-purple-500/20";
      default:
        return "bg-zinc-500/10 text-zinc-600 dark:text-zinc-400 border-zinc-500/20";
    }
  };

  const getAlertIcon = (category: string, severity: string) => {
    if (severity === "CRITICAL") return <ShieldAlert className="w-4 h-4 text-rose-500" />;
    switch (category) {
      case "STOCK":
        return <PackageMinus className="w-4 h-4 text-amber-500" />;
      case "TRANSFER":
        return <TrendingUp className="w-4 h-4 text-blue-500" />;
      case "CONDITIONAL":
      case "CONSIGNMENT":
        return <Clock className="w-4 h-4 text-orange-500" />;
      case "INVENTORY":
        return <Layers className="w-4 h-4 text-purple-500" />;
      default:
        return <AlertTriangle className="w-4 h-4 text-yellow-500" />;
    }
  };

  const kpiItems: KpiItem[] = useMemo(() => {
    return [
      {
        id: "critical",
        label: "Alertas Críticos",
        value: String(kpis?.criticalCount ?? 0),
        trend: (kpis?.criticalCount ?? 0) > 0 ? "negative" : "positive",
        comparisonLabel: "Risco operacional",
        comparisonValue: "Ação Imediata"
      },
      {
        id: "open",
        label: "Alertas Abertos",
        value: String(kpis?.openCount ?? 0),
        trend: "neutral",
        comparisonLabel: "Fila operacional",
        comparisonValue: "Não tratados"
      },
      {
        id: "pending",
        label: "Aguardando Ação",
        value: String(kpis?.awaitingActionCount ?? 0),
        trend: "neutral",
        comparisonLabel: "Em tratamento",
        comparisonValue: "Reconhecidos"
      },
      {
        id: "delayed",
        label: "Atrasados",
        value: String(kpis?.overdueCount ?? 0),
        trend: (kpis?.overdueCount ?? 0) > 0 ? "negative" : "neutral",
        comparisonLabel: "Prazos vencidos",
        comparisonValue: "Crítico"
      },
      {
        id: "resolved",
        label: "Resolvidos no Período",
        value: String(kpis?.resolvedInPeriodCount ?? 0),
        trend: "positive",
        comparisonLabel: "Eficiência",
        comparisonValue: "Resolvidos"
      },
      {
        id: "discrepancies",
        label: "Divergências Integridade",
        value: String(kpis?.integrityDiscrepanciesCount ?? 0),
        trend: (kpis?.integrityDiscrepanciesCount ?? 0) > 0 ? "negative" : "positive",
        comparisonLabel: "Ledger vs Saldo",
        comparisonValue: (kpis?.integrityDiscrepanciesCount ?? 0) > 0 ? "Inconsistente" : "Íntegro"
      }
    ];
  }, [kpis]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Alertas de Estoque"
          subtitle="Monitoramento em tempo real de anomalias, vencimentos, rupturas e integridade operacional do Ledger."
          actions={
            <Button variant="outline" className="h-10 gap-2" onClick={() => refetch()}>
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
            {kpiItems.map((item, i) => (
              <KpiCard key={item.id} item={item} compact index={i} />
            ))}
          </section>

          {/* Filtros operacionais */}
          <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm flex flex-col gap-3 lg:flex-row lg:items-center">
            <div className="relative flex-1 max-w-md">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                type="text"
                placeholder="Buscar por título, produto ou documento..."
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPageIndex(0);
                }}
                className="pl-9 h-10 bg-background/50"
              />
            </div>
            <div className="flex flex-wrap gap-2.5 sm:w-auto">
              <Select
                value={categoryFilter}
                onValueChange={(val) => {
                  setCategoryFilter(val);
                  setPageIndex(0);
                }}
              >
                <SelectTrigger className="h-10 w-[160px] bg-background/50 text-xs">
                  <SelectValue placeholder="Categoria" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas Categorias</SelectItem>
                  <SelectItem value="STOCK">Estoque Físico</SelectItem>
                  <SelectItem value="TRANSFER">Transferências</SelectItem>
                  <SelectItem value="CONDITIONAL">Condicional</SelectItem>
                  <SelectItem value="CONSIGNMENT">Consignação</SelectItem>
                  <SelectItem value="INVENTORY">Inventário</SelectItem>
                </SelectContent>
              </Select>

              <Select
                value={severityFilter}
                onValueChange={(val) => {
                  setSeverityFilter(val);
                  setPageIndex(0);
                }}
              >
                <SelectTrigger className="h-10 w-[140px] bg-background/50 text-xs">
                  <SelectValue placeholder="Severidade" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todas Severidades</SelectItem>
                  <SelectItem value="CRITICAL">Crítico</SelectItem>
                  <SelectItem value="HIGH">Alto</SelectItem>
                  <SelectItem value="MEDIUM">Médio</SelectItem>
                  <SelectItem value="LOW">Baixo</SelectItem>
                </SelectContent>
              </Select>

              <Select
                value={statusFilter}
                onValueChange={(val) => {
                  setStatusFilter(val);
                  setPageIndex(0);
                }}
              >
                <SelectTrigger className="h-10 w-[140px] bg-background/50 text-xs">
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="all">Todos Status</SelectItem>
                  <SelectItem value="OPEN">Aberto</SelectItem>
                  <SelectItem value="ACKNOWLEDGED">Reconhecido</SelectItem>
                  <SelectItem value="IN_PROGRESS">Em Andamento</SelectItem>
                  <SelectItem value="RESOLVED">Resolvido</SelectItem>
                  <SelectItem value="REOPENED">Reaberto</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </div>
        </div>
      }
    >
      <div className="relative min-h-[400px]">
        <RegistryListTable
          rowKey={(row: StockAlertItem) => row.id}
          columns={[
            {
              key: "severity",
              header: "Severidade",
              render: (row: StockAlertItem) => (
                <Badge variant="outline" className={`font-semibold uppercase tracking-wider text-[11px] ${getSeverityBadgeClass(row.severity)}`}>
                  {row.severity}
                </Badge>
              )
            },
            {
              key: "alerta",
              header: "Alerta & Descrição",
              render: (row: StockAlertItem) => (
                <div className="flex items-start gap-3 py-1">
                  <div className="p-2 rounded-lg bg-muted/40 shrink-0 mt-0.5 border border-border/40">
                    {getAlertIcon(row.category, row.severity)}
                  </div>
                  <div className="flex flex-col">
                    <span className="font-semibold text-foreground text-sm leading-tight">{row.title}</span>
                    <span className="text-xs text-muted-foreground line-clamp-1 mt-0.5">{row.description}</span>
                    <span className="text-[11px] text-primary/80 font-medium mt-1">Ação recomendada: {row.recommendedAction}</span>
                  </div>
                </div>
              )
            },
            {
              key: "origem",
              header: "Origem / Documento",
              render: (row: StockAlertItem) => (
                <div className="flex flex-col text-xs font-mono">
                  <span className="font-semibold text-foreground">{row.referenceType || "Geral"}</span>
                  <span className="text-muted-foreground text-[11px]">{row.referenceNumber || row.referenceId || "-"}</span>
                </div>
              )
            },
            {
              key: "filial",
              header: "Filial",
              render: (row: StockAlertItem) => (
                <div className="flex items-center gap-1.5 text-xs text-muted-foreground">
                  <Building2 className="w-3.5 h-3.5 shrink-0" />
                  <span className="truncate max-w-[120px]">{row.branchName || "Rede / Geral"}</span>
                </div>
              )
            },
            {
              key: "produto",
              header: "Produto",
              render: (row: StockAlertItem) => (
                row.productName ? (
                  <span className="text-xs font-medium text-foreground truncate max-w-[140px] block" title={row.productName}>
                    {row.productName}
                  </span>
                ) : (
                  <span className="text-xs text-muted-foreground italic">N/A</span>
                )
              )
            },
            {
              key: "detectedAt",
              header: "Detectado em",
              render: (row: StockAlertItem) => (
                <div className="flex items-center gap-1 text-xs text-muted-foreground font-mono">
                  <Clock className="w-3 h-3 shrink-0" />
                  {new Date(row.detectedAt).toLocaleDateString("pt-BR", {
                    day: "2-digit",
                    month: "2-digit",
                    hour: "2-digit",
                    minute: "2-digit"
                  })}
                </div>
              )
            },
            {
              key: "assignedTo",
              header: "Responsável",
              render: (row: StockAlertItem) => (
                row.acknowledgedByName ? (
                  <div className="flex items-center gap-1 text-xs text-foreground font-medium">
                    <UserCheck className="w-3.5 h-3.5 text-blue-500" />
                    <span>{row.acknowledgedByName}</span>
                  </div>
                ) : (
                  <span className="text-xs text-muted-foreground italic">Não atribuído</span>
                )
              )
            },
            {
              key: "status",
              header: "Status",
              render: (row: StockAlertItem) => (
                <Badge variant="outline" className={`font-semibold uppercase tracking-wider text-[11px] ${getStatusBadgeClass(row.status)}`}>
                  {row.status}
                </Badge>
              )
            },
            {
              key: "acoes",
              header: "Ações",
              render: (row: StockAlertItem) => (
                <div className="flex items-center gap-2" onClick={(e) => e.stopPropagation()}>
                  <Button
                    variant="ghost"
                    size="sm"
                    className="h-8 px-2.5 text-xs gap-1"
                    onClick={() => setSelectedAlert(row)}
                  >
                    Detalhes
                    <ArrowRight className="w-3 h-3" />
                  </Button>
                </div>
              )
            }
          ]}
          data={alerts}
          isLoading={isLoading}
          emptyMessage="Nenhuma anomalia crítica ou pendência foi encontrada no estoque no momento."
          onRowClick={(row: StockAlertItem) => setSelectedAlert(row)}
          pageIndex={pageIndex}
          pageSize={pageSize}
          totalCount={totalCount}
          onPaginationChange={(pagination: any) => {
            const next = typeof pagination === "function" ? pagination({ pageIndex, pageSize }) : pagination;
            setPageIndex(next.pageIndex);
          }}
        />
      </div>

      {/* Drawer de Detalhes e Ações Operacionais */}
      <AlertDetailDrawer
        alert={selectedAlert}
        open={Boolean(selectedAlert)}
        onOpenChange={(open) => !open && setSelectedAlert(null)}
        onAction={async (alertId, action) => {
          await executeAction({ alertId, action });
          refetch();
          setSelectedAlert(null);
        }}
        isActionLoading={isActionLoading}
      />
    </RegistryPageLayout>
  );
}
