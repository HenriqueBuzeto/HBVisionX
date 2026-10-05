"use client";

import { useEffect, useState, useMemo } from "react";
import { toast } from "sonner";
import {
  TrendingUp,
  ArrowUpRight,
  ArrowDownRight,
  RefreshCcw,
  AlertTriangle,
  Sparkles,
  Search,
  Calendar,
  Building2,
  Wallet,
  Eye,
  FileText,
  ArrowRightLeft,
  DollarSign,
  Clock,
  ExternalLink
} from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow
} from "@/components/ui/table";
import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { FinancialChartCard } from "@/components/financial/FinancialChartCard";
import { FinancialKpi } from "@/components/financial/types";
import { ResponsiveContainer, AreaChart, Area, XAxis, YAxis, CartesianGrid, Tooltip as RechartsTooltip, Legend } from "recharts";

// Tipos de Domínio do Backend
type AccountBalanceDto = {
  accountId: string;
  accountName: string;
  accountType: string;
  bankName?: string;
  accountNumber?: string;
  initialBalance: number;
  realizedInflows: number;
  realizedOutflows: number;
  currentBalance: number;
};

type CashFlowTimeSeriesDto = {
  date: string;
  realizedInflows: number;
  realizedOutflows: number;
  netRealized: number;
  projectedInflows: number;
  projectedOutflows: number;
  netProjected: number;
  accumulatedBalance: number;
};

type CashFlowSummaryDto = {
  initialOpeningBalance: number;
  realizedInflows: number;
  realizedOutflows: number;
  netRealized: number;
  currentBalance: number;
  overdueReceivables: number;
  overduePayables: number;
  projectedInflows: number;
  projectedOutflows: number;
  netProjected: number;
  projectedClosingBalance: number;
};

type ConsolidatedCashFlowDto = {
  summary: CashFlowSummaryDto;
  timeSeries: CashFlowTimeSeriesDto[];
  accountBalances: AccountBalanceDto[];
};

type CashMovementDto = {
  id: string;
  branchId: string;
  movementDate: string;
  amount: number;
  type: string; // "in" | "out"
  originType: string;
  originId?: string;
  originNumber?: string;
  description: string;
  correlationId?: string;
  accountId: string;
  accountName: string;
  createdAt: string;
};

type PagedMovementsDto = {
  items: CashMovementDto[];
  pageIndex: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};

type Branch = { id: string; name: string };

export default function FluxoCaixaConsolidadoPage() {
  const [loading, setLoading] = useState(true);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");

  // Presets de Data: "7days" | "30days" | "90days" | "custom"
  const [presetPeriod, setPresetPeriod] = useState<string>("30days");
  const [startDate, setStartDate] = useState<string>("");
  const [endDate, setEndDate] = useState<string>("");

  // Dados consolidados do backend
  const [cashFlowData, setCashFlowData] = useState<ConsolidatedCashFlowDto | null>(null);

  // Extrato Paginado
  const [movementsData, setMovementsData] = useState<PagedMovementsDto | null>(null);
  const [pageIndex, setPageIndex] = useState<number>(1);
  const [searchTerm, setSearchTerm] = useState<string>("");

  // Modal de Drill-Down
  const [selectedMovement, setSelectedMovement] = useState<CashMovementDto | null>(null);
  const [openDrillDownModal, setOpenDrillDownModal] = useState<boolean>(false);

  // Calcular datas inicial/final com base no preset
  useEffect(() => {
    const today = new Date();
    let start = new Date(today);
    let end = new Date(today);

    if (presetPeriod === "7days") {
      start.setDate(today.getDate() - 7);
      end.setDate(today.getDate() + 7);
    } else if (presetPeriod === "30days") {
      start.setDate(today.getDate() - 15);
      end.setDate(today.getDate() + 15);
    } else if (presetPeriod === "90days") {
      start.setDate(today.getDate() - 30);
      end.setDate(today.getDate() + 60);
    }

    if (presetPeriod !== "custom") {
      setStartDate(start.toISOString().split("T")[0]);
      setEndDate(end.toISOString().split("T")[0]);
    }
  }, [presetPeriod]);

  // Carregar filiais
  useEffect(() => {
    async function loadBranches() {
      try {
        const res = await fetch("/api/settings/branches");
        if (res.ok) {
          const data = await res.json();
          const list = Array.isArray(data) ? data : [];
          setBranches(list);
          if (list.length > 0) {
            setSelectedBranchId(list[0].id);
          }
        }
      } catch (err) {
        console.error("Erro ao carregar filiais", err);
      }
    }
    loadBranches();
  }, []);

  // Carregar dados de Fluxo de Caixa Consolidado e Extrato
  const loadCashFlowData = async () => {
    if (!selectedBranchId || !startDate || !endDate) return;
    setLoading(true);
    try {
      // Proxy route: /api/v1/branches/[branchId]/financial/cash-flow/consolidated
      const consolidatedUrl = `/api/v1/branches/${selectedBranchId}/financial/cash-flow/consolidated?startDate=${startDate}&endDate=${endDate}`;
      const resConsolidated = await fetch(consolidatedUrl);
      if (!resConsolidated.ok) {
        throw new Error("Falha ao carregar consolidação do Fluxo de Caixa");
      }
      const dataConsolidated: ConsolidatedCashFlowDto = await resConsolidated.json();
      setCashFlowData(dataConsolidated);

      // Proxy route: /api/v1/branches/[branchId]/financial/cash-flow/movements
      const movementsUrl = `/api/v1/branches/${selectedBranchId}/financial/cash-flow/movements?startDate=${startDate}&endDate=${endDate}&pageIndex=${pageIndex}&pageSize=15${searchTerm ? `&search=${encodeURIComponent(searchTerm)}` : ""}`;
      const resMovements = await fetch(movementsUrl);
      if (!resMovements.ok) {
        throw new Error("Falha ao carregar extrato de movimentações");
      }
      const dataMovements: PagedMovementsDto = await resMovements.json();
      setMovementsData(dataMovements);
    } catch (err: any) {
      toast.error("Erro ao carregar dados do Fluxo de Caixa", {
        description: err?.message ?? "Tente novamente mais tarde."
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (selectedBranchId && startDate && endDate) {
      loadCashFlowData();
    }
  }, [selectedBranchId, startDate, endDate, pageIndex]);

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    setPageIndex(1);
    loadCashFlowData();
  };

  // Prepara KPIs para o grid
  const kpis: FinancialKpi[] = useMemo(() => {
    if (!cashFlowData?.summary) return [];

    const summary = cashFlowData.summary;

    return [
      {
        id: "saldo_inicial",
        title: "Saldo Inicial Acumulado",
        value: summary.initialOpeningBalance,
        format: "currency",
        iconName: "piggy",
        changeLabel: "Saldo prévio às movimentações",
      },
      {
        id: "realizado_liquido",
        title: "Saldo Realizado Atual",
        value: summary.currentBalance,
        format: "currency",
        iconName: "up",
        changePercent: summary.netRealized >= 0 ? 5.2 : -5.2,
        changeLabel: `Realizado no Período: ${summary.netRealized >= 0 ? "+" : ""}${formatBRL(summary.netRealized * 100)}`,
      },
      {
        id: "vencidos_kpi",
        title: "Vencidos (Receber x Pagar)",
        value: summary.overdueReceivables - summary.overduePayables,
        format: "currency",
        iconName: "down",
        changeLabel: `Rec: ${formatBRL(summary.overdueReceivables * 100)} | Pag: ${formatBRL(summary.overduePayables * 100)}`,
      },
      {
        id: "saldo_projetado_final",
        title: "Saldo Projetado Final",
        value: summary.projectedClosingBalance,
        format: "currency",
        iconName: "piggy",
        changePercent: summary.netProjected >= 0 ? 8.4 : -8.4,
        changeLabel: `Projetado no Período: ${summary.netProjected >= 0 ? "+" : ""}${formatBRL(summary.netProjected * 100)}`,
      }
    ];
  }, [cashFlowData]);

  // Prepara dados do gráfico de Área
  const chartData = useMemo(() => {
    if (!cashFlowData?.timeSeries) return [];

    return cashFlowData.timeSeries.map((item) => {
      const dateParts = item.date.split("-");
      const formattedDate = dateParts.length === 3 ? `${dateParts[2]}/${dateParts[1]}` : item.date;

      return {
        name: formattedDate,
        "Realizado Entradas": item.realizedInflows,
        "Realizado Saídas": item.realizedOutflows,
        "Projetado Entradas": item.projectedInflows,
        "Projetado Saídas": item.projectedOutflows,
        "Saldo Acumulado": item.accumulatedBalance
      };
    });
  }, [cashFlowData]);

  const handleOpenDrillDown = (movement: CashMovementDto) => {
    setSelectedMovement(movement);
    setOpenDrillDownModal(true);
  };

  const getSourceTypeBadge = (sourceType: string) => {
    switch (sourceType?.toUpperCase()) {
      case "RECEIVABLE_PAYMENT":
        return <Badge className="bg-emerald-500/10 text-emerald-500 hover:bg-emerald-500/20 border-emerald-500/20">Recebimento de Cliente</Badge>;
      case "PAYABLE_PAYMENT":
        return <Badge className="bg-rose-500/10 text-rose-500 hover:bg-rose-500/20 border-rose-500/20">Pagamento Fornecedor</Badge>;
      case "TRANSFER":
        return <Badge className="bg-cyan-500/10 text-cyan-500 hover:bg-cyan-500/20 border-cyan-500/20">Transferência Interna</Badge>;
      case "SANGRIA":
        return <Badge className="bg-amber-500/10 text-amber-500 hover:bg-amber-500/20 border-amber-500/20">Sangria de Caixa</Badge>;
      case "SUPRIMENTO":
        return <Badge className="bg-blue-500/10 text-blue-500 hover:bg-blue-500/20 border-blue-500/20">Suprimento de Caixa</Badge>;
      case "REVERSAL":
        return <Badge className="bg-purple-500/10 text-purple-500 hover:bg-purple-500/20 border-purple-500/20">Estorno Auditável</Badge>;
      default:
        return <Badge variant="outline">{sourceType || "Movimento Efetivado"}</Badge>;
    }
  };

  return (
    <FinancialPageLayout
      isLoading={loading}
      sidebarContent={
        <div className="space-y-6 text-xs leading-relaxed">
          {/* Alertas Críticos da Filial */}
          <div className="rounded-2xl border border-rose-500/20 bg-rose-500/[0.02] p-5 space-y-3">
            <h4 className="font-bold text-rose-500 flex items-center gap-1.5 uppercase tracking-wider text-[10px]">
              <AlertTriangle className="h-4 w-4" /> Alertas de Inadimplência & Caixas
            </h4>
            <div className="space-y-2 text-muted-foreground font-medium">
              <p>
                <span className="font-bold text-rose-400">Vencidos a Pagar:</span>{" "}
                {formatBRL((cashFlowData?.summary?.overduePayables || 0) * 100)}
              </p>
              <p>
                <span className="font-bold text-emerald-400">Vencidos a Receber:</span>{" "}
                {formatBRL((cashFlowData?.summary?.overdueReceivables || 0) * 100)}
              </p>
              <p className="text-[11px] text-muted-foreground/80 pt-1">
                * Títulos vencidos anteriores à data inicial do filtro são automaticamente alocados no primeiro dia do horizonte preditivo.
              </p>
            </div>
          </div>

          {/* Resumo de Contas Bancárias / Caixas */}
          <div className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card p-5 space-y-4">
            <h4 className="font-bold text-foreground/80 uppercase tracking-widest text-[10px] flex items-center gap-1.5">
              <Wallet className="h-4 w-4 text-cyan-400" /> Disponibilidade por Conta
            </h4>
            <div className="space-y-3 border-t border-border/40 dark:border-white/[0.03] pt-3 max-h-[300px] overflow-y-auto">
              {cashFlowData?.accountBalances && cashFlowData.accountBalances.length > 0 ? (
                cashFlowData.accountBalances.map((acc) => (
                  <div key={acc.accountId} className="p-2.5 rounded-lg border border-border/40 bg-muted/20 space-y-1">
                    <div className="flex justify-between items-center">
                      <span className="font-semibold text-foreground">{acc.accountName}</span>
                      <Badge variant="outline" className="text-[9px] uppercase">{acc.accountType}</Badge>
                    </div>
                    <div className="flex justify-between text-[11px] text-muted-foreground">
                      <span>Saldo Atual:</span>
                      <span className={cn("font-bold", acc.currentBalance >= 0 ? "text-emerald-500" : "text-rose-500")}>
                        {formatBRL(acc.currentBalance * 100)}
                      </span>
                    </div>
                  </div>
                ))
              ) : (
                <p className="text-muted-foreground text-center py-2">Nenhuma conta cadastrada</p>
              )}
            </div>
          </div>
        </div>
      }
    >
      <FinancialHeader
        title="Fluxo de Caixa Consolidado"
        description="Consolidação integral Full Stack de movimentações efetuadas (CashMovement) e projeção предitiva de liquidez."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "Fluxo de Caixa Consolidado" }
        ]}
        pageKey="fluxo-caixa-consolidado"
        actions={
          <div className="flex items-center gap-3">
            <Select value={selectedBranchId} onValueChange={setSelectedBranchId}>
              <SelectTrigger className="w-[180px] h-9 bg-card border-border">
                <Building2 className="w-4 h-4 mr-2 text-cyan-400" />
                <SelectValue placeholder="Selecione a Filial" />
              </SelectTrigger>
              <SelectContent>
                {branches.map((b) => (
                  <SelectItem key={b.id} value={b.id}>
                    {b.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>

            <Button
              variant="outline"
              size="sm"
              onClick={loadCashFlowData}
              className="h-9 w-9 rounded-full border-border bg-card/65 p-0 flex items-center justify-center"
            >
              <RefreshCcw className="h-4 w-4" />
            </Button>
          </div>
        }
      />

      {/* Grid de KPIs Financeiros */}
      <FinancialKpiGrid kpis={kpis} />

      {/* Card do Gráfico com Controles de Horizonte Temp e Presets */}
      <FinancialChartCard
        title="Gráfico Consolidado: Realizado vs. Projetado"
        description="Séries temporais diárias com saldo inicial acumulado, saídas/entradas efetivas e horizonte projetado."
        actions={
          <div className="flex items-center gap-2">
            <Select value={presetPeriod} onValueChange={setPresetPeriod}>
              <SelectTrigger className="w-[140px] h-8 text-xs bg-muted/40 border-border">
                <Calendar className="w-3.5 h-3.5 mr-1 text-cyan-400" />
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="7days">Próximos 7 Dias</SelectItem>
                <SelectItem value="30days">Próximos 30 Dias</SelectItem>
                <SelectItem value="90days">Próximos 90 Dias</SelectItem>
                <SelectItem value="custom">Personalizado</SelectItem>
              </SelectContent>
            </Select>

            {presetPeriod === "custom" && (
              <div className="flex items-center gap-1.5">
                <Input
                  type="date"
                  value={startDate}
                  onChange={(e) => setStartDate(e.target.value)}
                  className="h-8 w-32 text-xs bg-muted/40 border-border"
                />
                <span className="text-muted-foreground text-xs">até</span>
                <Input
                  type="date"
                  value={endDate}
                  onChange={(e) => setEndDate(e.target.value)}
                  className="h-8 w-32 text-xs bg-muted/40 border-border"
                />
              </div>
            )}
          </div>
        }
      >
        <ResponsiveContainer width="100%" height={340}>
          <AreaChart data={chartData} margin={{ top: 10, right: 10, left: 10, bottom: 0 }}>
            <defs>
              <linearGradient id="colorRealizedIn" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#10b981" stopOpacity={0.3} />
                <stop offset="95%" stopColor="#10b981" stopOpacity={0} />
              </linearGradient>
              <linearGradient id="colorRealizedOut" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#f43f5e" stopOpacity={0.3} />
                <stop offset="95%" stopColor="#f43f5e" stopOpacity={0} />
              </linearGradient>
              <linearGradient id="colorProjectedIn" x1="0" y1="0" x2="0" y2="1">
                <stop offset="5%" stopColor="#06b6d4" stopOpacity={0.2} />
                <stop offset="95%" stopColor="#06b6d4" stopOpacity={0} />
              </linearGradient>
            </defs>
            <CartesianGrid strokeDasharray="3 3" vertical={false} strokeOpacity={0.1} />
            <XAxis dataKey="name" strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <YAxis tickFormatter={(v) => `R$ ${v}`} strokeOpacity={0.3} style={{ fontSize: "10px" }} />
            <RechartsTooltip formatter={(v: any) => [formatBRL(v * 100), ""]} />
            <Legend verticalAlign="top" height={36} iconType="circle" />

            <Area type="monotone" dataKey="RealizedInflows" name="Entradas Realizadas" stroke="#10b981" strokeWidth={2.5} fillOpacity={1} fill="url(#colorRealizedIn)" />
            <Area type="monotone" dataKey="RealizedOutflows" name="Saídas Realizadas" stroke="#f43f5e" strokeWidth={2.5} fillOpacity={1} fill="url(#colorRealizedOut)" />
            <Area type="monotone" dataKey="ProjectedInflows" name="Projetado Entradas" stroke="#06b6d4" strokeWidth={1.5} strokeDasharray="4 4" fillOpacity={1} fill="url(#colorProjectedIn)" />
            <Area type="monotone" dataKey="ProjectedOutflows" name="Projetado Saídas" stroke="#a855f7" strokeWidth={1.5} strokeDasharray="4 4" fill="none" />
          </AreaChart>
        </ResponsiveContainer>
      </FinancialChartCard>

      {/* Extrato Auditável de Movimentações (CashMovement) com Pauta de Drill-Down */}
      <Card className="rounded-2xl border border-border/50 dark:border-white/[0.04] bg-card">
        <CardHeader className="p-5 pb-3">
          <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
            <div>
              <CardTitle className="text-base font-bold flex items-center gap-2">
                <FileText className="w-4 h-4 text-cyan-400" /> Extrato Financeiro de Movimentos (CashMovement)
              </CardTitle>
              <CardDescription className="text-xs">
                Registros efetuados e auditáveis no caixa/banco. Clique em uma linha para ver o drill-down completo da origem.
              </CardDescription>
            </div>

            <form onSubmit={handleSearchSubmit} className="flex items-center gap-2">
              <div className="relative">
                <Search className="w-3.5 h-3.5 absolute left-3 top-2.5 text-muted-foreground" />
                <Input
                  placeholder="Buscar lançamentos..."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="h-8 pl-8 text-xs w-[220px] bg-muted/30 border-border"
                />
              </div>
              <Button type="submit" size="sm" variant="secondary" className="h-8 text-xs font-semibold">
                Filtrar
              </Button>
            </form>
          </div>
        </CardHeader>

        <CardContent className="p-5 pt-0">
          <div className="rounded-xl border border-border/40 overflow-hidden">
            <Table>
              <TableHeader className="bg-muted/40">
                <TableRow>
                  <TableHead className="text-[11px] font-bold">Data Efetivada</TableHead>
                  <TableHead className="text-[11px] font-bold">Descrição</TableHead>
                  <TableHead className="text-[11px] font-bold">Origem de Domínio</TableHead>
                  <TableHead className="text-[11px] font-bold">Conta Bancária / Caixa</TableHead>
                  <TableHead className="text-[11px] font-bold text-right">Valor Efetivo</TableHead>
                  <TableHead className="text-[11px] font-bold text-center">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {movementsData?.items && movementsData.items.length > 0 ? (
                  movementsData.items.map((m) => (
                    <TableRow
                      key={m.id}
                      className="cursor-pointer hover:bg-muted/30 transition-colors"
                      onClick={() => handleOpenDrillDown(m)}
                    >
                      <TableCell className="text-xs font-medium">
                        {new Date(m.movementDate).toLocaleDateString("pt-BR")}
                      </TableCell>
                      <TableCell className="text-xs font-semibold">
                        {m.description}
                        {m.originNumber && (
                          <span className="ml-2 text-[10px] text-cyan-400 font-mono">
                            #{m.originNumber}
                          </span>
                        )}
                      </TableCell>
                      <TableCell className="text-xs">
                        {getSourceTypeBadge(m.originType)}
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground">
                        {m.accountName}
                      </TableCell>
                      <TableCell className={cn(
                        "text-xs font-bold text-right",
                        m.type === "in" ? "text-emerald-500" : "text-rose-500"
                      )}>
                        {m.type === "in" ? "+" : "-"} {formatBRL(m.amount * 100)}
                      </TableCell>
                      <TableCell className="text-center">
                        <Button
                          variant="ghost"
                          size="sm"
                          className="h-7 w-7 p-0 rounded-full hover:bg-muted"
                          onClick={(e) => {
                            e.stopPropagation();
                            handleOpenDrillDown(m);
                          }}
                        >
                          <Eye className="w-3.5 h-3.5 text-muted-foreground" />
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))
                ) : (
                  <TableRow>
                    <TableCell colSpan={6} className="text-center py-6 text-muted-foreground text-xs">
                      Nenhuma movimentação financeira encontrada para o período selecionado.
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </div>

          {/* Paginação */}
          {movementsData && movementsData.totalPages > 1 && (
            <div className="flex items-center justify-between pt-4 text-xs text-muted-foreground">
              <span>
                Página {movementsData.pageIndex} de {movementsData.totalPages} ({movementsData.totalCount} registros)
              </span>
              <div className="flex items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={movementsData.pageIndex <= 1}
                  onClick={() => setPageIndex((p) => Math.max(1, p - 1))}
                  className="h-7 text-xs"
                >
                  Anterior
                </Button>
                <Button
                  variant="outline"
                  size="sm"
                  disabled={movementsData.pageIndex >= movementsData.totalPages}
                  onClick={() => setPageIndex((p) => p + 1)}
                  className="h-7 text-xs"
                >
                  Próxima
                </Button>
              </div>
            </div>
          )}
        </CardContent>
      </Card>

      {/* Modal de Drill-Down da Efetivação / Origem */}
      <Dialog open={openDrillDownModal} onOpenChange={setOpenDrillDownModal}>
        <DialogContent className="sm:max-w-[500px] rounded-2xl bg-card border-border">
          <DialogHeader>
            <DialogTitle className="text-base font-bold flex items-center gap-2">
              <Sparkles className="w-4 h-4 text-cyan-400" /> Detalhes da Origem (Drill-Down)
            </DialogTitle>
            <DialogDescription className="text-xs">
              Auditabilidade completa da movimentação financeira no `CashMovement`.
            </DialogDescription>
          </DialogHeader>

          {selectedMovement && (
            <div className="space-y-4 pt-2 text-xs">
              <div className="p-3 rounded-xl border border-border/50 bg-muted/20 space-y-2">
                <div className="flex justify-between items-center">
                  <span className="text-muted-foreground">ID do Movimento:</span>
                  <span className="font-mono text-[10px]">{selectedMovement.id}</span>
                </div>
                <div className="flex justify-between items-center">
                  <span className="text-muted-foreground">Tipo de Movimentação:</span>
                  {getSourceTypeBadge(selectedMovement.originType)}
                </div>
                <div className="flex justify-between items-center">
                  <span className="text-muted-foreground">Conta / Caixa:</span>
                  <span className="font-semibold text-foreground">{selectedMovement.accountName}</span>
                </div>
                <div className="flex justify-between items-center">
                  <span className="text-muted-foreground">Data Efetivada:</span>
                  <span className="font-medium text-foreground">
                    {new Date(selectedMovement.movementDate).toLocaleString("pt-BR")}
                  </span>
                </div>
                <div className="flex justify-between items-center pt-2 border-t border-border/30">
                  <span className="font-bold text-foreground">Valor do Movimento:</span>
                  <span className={cn(
                    "font-bold text-sm",
                    selectedMovement.type === "in" ? "text-emerald-500" : "text-rose-500"
                  )}>
                    {selectedMovement.type === "in" ? "+" : "-"} {formatBRL(selectedMovement.amount * 100)}
                  </span>
                </div>
              </div>

              <div className="space-y-2">
                <h5 className="font-bold text-foreground/80 uppercase tracking-wider text-[10px]">
                  Vínculos de Domínio Propriedade
                </h5>
                <div className="p-3 rounded-xl border border-border/40 space-y-1.5">
                  <div className="flex justify-between">
                    <span className="text-muted-foreground">ID de Origem:</span>
                    <span className="font-mono text-[10px]">{selectedMovement.originId || "N/A"}</span>
                  </div>
                  {selectedMovement.originNumber && (
                    <div className="flex justify-between">
                      <span className="text-muted-foreground">Número do Título / Doc:</span>
                      <span className="font-bold text-cyan-400 font-mono">#{selectedMovement.originNumber}</span>
                    </div>
                  )}
                  {selectedMovement.correlationId && (
                    <div className="flex justify-between border-t border-border/20 pt-1 mt-1">
                      <span className="text-muted-foreground">CorrelationId (Transferência):</span>
                      <span className="font-mono text-[10px] text-cyan-400">{selectedMovement.correlationId}</span>
                    </div>
                  )}
                </div>
              </div>

              <div className="pt-2 text-[11px] text-muted-foreground italic bg-muted/10 p-2.5 rounded-lg border border-border/20">
                * O Fluxo de Caixa Consolidado é um módulo Read-Only de auditoria financeira. Mutações e estornos devem ser realizados no módulo proprietário correspondente.
              </div>
            </div>
          )}
        </DialogContent>
      </Dialog>
    </FinancialPageLayout>
  );
}
