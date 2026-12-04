"use client";

import { useEffect, useState, useCallback, useMemo } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogFooter } from "@/components/ui/dialog";
import { Progress } from "@/components/ui/progress";
import { 
  Target, 
  TrendingUp, 
  DollarSign, 
  Award, 
  Plus, 
  Users, 
  Search, 
  RefreshCcw, 
  AlertCircle, 
  CheckCircle2, 
  History, 
  ArrowUpRight, 
  ArrowDownRight 
} from "lucide-react";
import { toast } from "sonner";
import { useSecurity } from "@/components/providers/SecurityProvider";

interface SalesGoalEventLog {
  id: string;
  eventType: string;
  previousRealized: number;
  newRealized: number;
  reason: string | null;
  sourceSaleId: string | null;
  sourceReturnId: string | null;
  createdAt: string;
}

interface SalesGoalItem {
  id: string;
  branchId: string | null;
  branchName: string;
  sellerId: string | null;
  sellerName: string;
  competencyPeriod: string;
  targetAmount: number;
  realizedAmount: number;
  achievedPercentage: number;
  status: "ACTIVE" | "CLOSED" | "CANCELED" | string;
  validFrom: string | null;
  validUntil: string | null;
  version: number;
  createdAt: string;
  events: SalesGoalEventLog[];
}

interface SalesGoalKpis {
  totalTargetAmount: number;
  totalRealizedAmount: number;
  overallAchievedPercentage: number;
  totalGoalsCount: number;
  achievedGoalsCount: number;
}

export default function MetasPage() {
  const { user, branches } = useSecurity();
  const currentBranchId = user?.primaryBranchId || (branches && branches.length > 0 ? branches[0].id : undefined);

  // States
  const [goals, setGoals] = useState<SalesGoalItem[]>([]);
  const [kpis, setKpis] = useState<SalesGoalKpis>({
    totalTargetAmount: 0,
    totalRealizedAmount: 0,
    overallAchievedPercentage: 0,
    totalGoalsCount: 0,
    achievedGoalsCount: 0
  });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Filters
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [competencyFilter, setCompetencyFilter] = useState(() => {
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
  });

  // Modals
  const [selectedGoal, setSelectedGoal] = useState<SalesGoalItem | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);
  const [createModalOpen, setCreateModalOpen] = useState(false);

  // Form state for creating goal
  const [newTargetAmount, setNewTargetAmount] = useState<string>("");
  const [newSellerId, setNewSellerId] = useState<string>("");
  const [isCreating, setIsCreating] = useState(false);

  // Fetch real goals from BFF
  const fetchGoals = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      if (competencyFilter) params.set("competencyPeriod", competencyFilter);
      if (statusFilter !== "ALL") params.set("status", statusFilter);
      if (searchTerm) params.set("search", searchTerm);
      if (currentBranchId) params.set("branchId", currentBranchId);

      const res = await fetch(`/api/sales-goals?${params.toString()}`);
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || `Erro ${res.status} ao carregar metas de vendas`);
      }
      const data = await res.json();
      setGoals(data.items || []);
      if (data.kpis) {
        setKpis(data.kpis);
      }
    } catch (err: any) {
      setError(err?.message || "Falha na comunicação com o servidor de metas.");
      toast.error("Erro ao carregar metas comerciais");
    } finally {
      setLoading(false);
    }
  }, [competencyFilter, statusFilter, searchTerm, currentBranchId]);

  useEffect(() => {
    fetchGoals();
  }, [fetchGoals]);

  // Create Goal Handler
  const handleCreateGoal = async (e: React.FormEvent) => {
    e.preventDefault();
    const target = parseFloat(newTargetAmount);
    if (isNaN(target) || target <= 0) {
      toast.error("Informe um valor de meta válido superior a zero.");
      return;
    }

    setIsCreating(true);
    try {
      const res = await fetch("/api/sales-goals", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          branchId: currentBranchId,
          sellerId: newSellerId ? newSellerId : null,
          competencyPeriod: competencyFilter,
          targetAmount: target
        })
      });

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || "Erro ao cadastrar meta comercial.");
      }

      toast.success("Meta comercial cadastrada com sucesso!");
      setCreateModalOpen(false);
      setNewTargetAmount("");
      setNewSellerId("");
      await fetchGoals();
    } catch (err: any) {
      toast.error(err.message || "Falha ao criar meta");
    } finally {
      setIsCreating(false);
    }
  };

  const getStatusBadge = (status: string) => {
    switch (status) {
      case "ACTIVE":
        return <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">Vigente</Badge>;
      case "CLOSED":
        return <Badge variant="outline" className="border-muted text-muted-foreground">Encerrada</Badge>;
      case "CANCELED":
        return <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">Cancelada</Badge>;
      default:
        return <Badge variant="outline">{status}</Badge>;
    }
  };

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Metas de Vendedores" }
            ]}
          />
          <PageTitle title="Gestão e Acompanhamento de Metas Comerciais" />
          <p className="text-sm text-muted-foreground mt-1">
            Performance executiva apurada em tempo real a partir de vendas concluídas e ajustes de devoluções
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button 
            variant="outline" 
            size="sm" 
            onClick={fetchGoals} 
            disabled={loading}
          >
            <RefreshCcw className={`mr-2 h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            Recarregar
          </Button>
          <Button 
            size="sm" 
            onClick={() => setCreateModalOpen(true)}
            className="flex items-center gap-2"
          >
            <Plus className="h-4 w-4" /> Definir Nova Meta
          </Button>
        </div>
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-destructive flex items-center gap-3">
          <AlertCircle className="h-5 w-5 shrink-0" />
          <div className="text-sm font-medium">{error}</div>
        </div>
      )}

      {/* KPI Cards Executivos - Dados Reais Agregados */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-l-4 border-l-sky-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Meta Global Consolidada</CardTitle>
            <Target className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">
              {loading ? "..." : `R$ ${kpis.totalTargetAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Competência {competencyFilter}</p>
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-emerald-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Faturamento Realizado</CardTitle>
            <TrendingUp className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-600">
              {loading ? "..." : `R$ ${kpis.totalRealizedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Vendas líquidas deduzidas de devoluções</p>
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-indigo-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Taxa de Atingimento Médio</CardTitle>
            <Award className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-600">
              {loading ? "..." : `${kpis.overallAchievedPercentage.toFixed(1)}%`}
            </div>
            <Progress value={Math.min(100, kpis.overallAchievedPercentage)} className="h-2 mt-2" />
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-amber-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Metas Superadas</CardTitle>
            <Users className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">
              {loading ? "..." : `${kpis.achievedGoalsCount} / ${kpis.totalGoalsCount}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Metas com atingimento ≥ 100%</p>
          </CardContent>
        </Card>
      </div>

      {/* Tabela de Metas */}
      <Card>
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Quadro Operacional de Metas</CardTitle>
              <CardDescription>
                Acompanhamento analítico por vendedor e filiais com linha de tempo de auditoria de vendas
              </CardDescription>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              <div className="flex items-center gap-2">
                <span className="text-xs font-medium text-muted-foreground">Competência:</span>
                <Input
                  type="month"
                  value={competencyFilter}
                  onChange={(e) => setCompetencyFilter(e.target.value)}
                  className="w-40 h-9 text-xs"
                />
              </div>

              <Select value={statusFilter} onValueChange={setStatusFilter}>
                <SelectTrigger className="w-[160px] h-9">
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="ALL">Todos os Status</SelectItem>
                  <SelectItem value="ACTIVE">Vigentes</SelectItem>
                  <SelectItem value="CLOSED">Encerradas</SelectItem>
                  <SelectItem value="CANCELED">Canceladas</SelectItem>
                </SelectContent>
              </Select>

              <div className="relative w-full md:w-64">
                <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Vendedor ou Filial..."
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                  className="pl-8 h-9 text-sm"
                />
              </div>
            </div>
          </div>
        </CardHeader>
        <CardContent>
          <div className="rounded-md border">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Vendedor / Escopo</TableHead>
                  <TableHead>Filial</TableHead>
                  <TableHead>Competência</TableHead>
                  <TableHead className="text-right">Meta Alvo</TableHead>
                  <TableHead className="text-right">Realizado Líquido</TableHead>
                  <TableHead className="w-48 text-center">% Atingimento</TableHead>
                  <TableHead className="text-center">Status</TableHead>
                  <TableHead className="text-right">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={8} className="h-32 text-center text-muted-foreground">
                      <RefreshCcw className="h-6 w-6 animate-spin mx-auto mb-2" />
                      Consultando metas no servidor...
                    </TableCell>
                  </TableRow>
                ) : goals.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={8} className="h-32 text-center text-muted-foreground">
                      Nenhuma meta comercial encontrada para a competência {competencyFilter}.
                    </TableCell>
                  </TableRow>
                ) : (
                  goals.map((goal) => {
                    const isSuperada = goal.achievedPercentage >= 100;
                    return (
                      <TableRow key={goal.id}>
                        <TableCell>
                          <div className="font-medium">{goal.sellerName}</div>
                          <div className="text-xs text-muted-foreground">
                            {goal.sellerId ? "Meta Individual" : "Meta de Equipe / Loja"}
                          </div>
                        </TableCell>
                        <TableCell className="text-xs text-muted-foreground">
                          {goal.branchName}
                        </TableCell>
                        <TableCell className="font-mono text-xs">
                          {goal.competencyPeriod}
                        </TableCell>
                        <TableCell className="text-right font-medium">
                          R$ {goal.targetAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                        </TableCell>
                        <TableCell className="text-right font-bold text-emerald-600">
                          R$ {goal.realizedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                        </TableCell>
                        <TableCell>
                          <div className="space-y-1">
                            <div className="flex items-center justify-between text-xs">
                              <span className={isSuperada ? "text-emerald-600 font-bold" : "font-medium"}>
                                {goal.achievedPercentage.toFixed(1)}%
                              </span>
                              {isSuperada && (
                                <Badge variant="secondary" className="bg-emerald-500/10 text-emerald-600 text-[10px] px-1 py-0">
                                  Bateu meta
                                </Badge>
                              )}
                            </div>
                            <Progress 
                              value={Math.min(100, goal.achievedPercentage)} 
                              className={`h-2 ${isSuperada ? "[&>div]:bg-emerald-500" : ""}`}
                            />
                          </div>
                        </TableCell>
                        <TableCell className="text-center">
                          {getStatusBadge(goal.status)}
                        </TableCell>
                        <TableCell className="text-right">
                          <Button 
                            variant="ghost" 
                            size="sm"
                            onClick={() => {
                              setSelectedGoal(goal);
                              setDetailOpen(true);
                            }}
                          >
                            Auditoria
                          </Button>
                        </TableCell>
                      </TableRow>
                    );
                  })
                )}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>

      {/* Modal de Detalhes e Trilha de Auditoria */}
      <Dialog open={detailOpen} onOpenChange={setDetailOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <History className="h-5 w-5 text-primary" />
              Auditoria de Progresso — {selectedGoal?.sellerName}
            </DialogTitle>
            <DialogDescription>
              Trilha imutável de eventos que incrementaram ou reduziram o progresso da meta
            </DialogDescription>
          </DialogHeader>

          {selectedGoal && (
            <div className="space-y-4 py-2">
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4 p-4 rounded-lg bg-muted/40 border">
                <div>
                  <div className="text-xs text-muted-foreground">Filial</div>
                  <div className="font-medium text-sm">{selectedGoal.branchName}</div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Competência</div>
                  <div className="font-medium text-sm">{selectedGoal.competencyPeriod}</div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Meta Alvo</div>
                  <div className="font-medium text-sm">
                    R$ {selectedGoal.targetAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Realizado Atual</div>
                  <div className="font-bold text-sm text-emerald-600">
                    R$ {selectedGoal.realizedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </div>
                </div>
              </div>

              {/* Event Logs Timeline */}
              <div className="rounded-lg border p-4 space-y-3">
                <h4 className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">
                  Eventos de Vendas e Ajustes Registrados ({selectedGoal.events.length})
                </h4>

                {selectedGoal.events.length === 0 ? (
                  <div className="text-xs text-muted-foreground text-center py-4">
                    Nenhum evento registrado ainda para esta meta.
                  </div>
                ) : (
                  <div className="space-y-2 max-h-60 overflow-y-auto pr-1">
                    {selectedGoal.events.map((ev) => {
                      const isPositive = ev.newRealized >= ev.previousRealized;
                      return (
                        <div key={ev.id} className="p-2.5 rounded border bg-card text-xs flex justify-between items-center">
                          <div>
                            <div className="flex items-center gap-1.5 font-semibold">
                              {isPositive ? (
                                <ArrowUpRight className="h-4 w-4 text-emerald-500" />
                              ) : (
                                <ArrowDownRight className="h-4 w-4 text-rose-500" />
                              )}
                              <span>{ev.eventType}</span>
                            </div>
                            <div className="text-muted-foreground mt-0.5">
                              {ev.reason || "Registro operacional"}
                            </div>
                            <div className="text-[11px] text-muted-foreground">
                              {new Date(ev.createdAt).toLocaleString("pt-BR")}
                            </div>
                          </div>
                          <div className="text-right">
                            <div className="font-mono text-muted-foreground line-through text-[11px]">
                              R$ {ev.previousRealized.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                            </div>
                            <div className={`font-mono font-bold ${isPositive ? "text-emerald-600" : "text-rose-600"}`}>
                              R$ {ev.newRealized.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                            </div>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                )}
              </div>
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" onClick={() => setDetailOpen(false)}>
              Fechar
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Modal de Criação de Meta */}
      <Dialog open={createModalOpen} onOpenChange={setCreateModalOpen}>
        <DialogContent className="max-w-md">
          <form onSubmit={handleCreateGoal}>
            <DialogHeader>
              <DialogTitle className="flex items-center gap-2">
                <Target className="h-5 w-5 text-primary" />
                Definir Nova Meta Comercial
              </DialogTitle>
              <DialogDescription>
                Estabeleça o alvo de faturamento para a competência {competencyFilter}
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-4 py-4">
              <div>
                <label className="text-xs font-medium text-muted-foreground">Competência</label>
                <Input
                  type="month"
                  value={competencyFilter}
                  onChange={(e) => setCompetencyFilter(e.target.value)}
                  className="mt-1"
                  required
                />
              </div>

              <div>
                <label className="text-xs font-medium text-muted-foreground">Valor Alvo (R$)</label>
                <Input
                  type="number"
                  step="0.01"
                  min="0.01"
                  placeholder="Ex: 50000.00"
                  value={newTargetAmount}
                  onChange={(e) => setNewTargetAmount(e.target.value)}
                  className="mt-1 font-mono"
                  required
                />
              </div>

              <p className="text-[11px] text-muted-foreground">
                * As metas definidas para a filial serão automaticamente incrementadas pelas vendas concluídas no PDV e deduzidas por devoluções processadas.
              </p>
            </div>

            <DialogFooter>
              <Button type="button" variant="outline" onClick={() => setCreateModalOpen(false)}>
                Cancelar
              </Button>
              <Button type="submit" disabled={isCreating}>
                {isCreating ? "Salvando..." : "Salvar Meta"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>
    </div>
  );
}
