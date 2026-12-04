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
import { 
  DollarSign, 
  Award, 
  Percent, 
  RefreshCcw, 
  Search, 
  UserCheck, 
  TrendingUp, 
  AlertCircle, 
  CheckCircle2, 
  ShieldCheck, 
  ArrowDownLeft, 
  Receipt 
} from "lucide-react";
import { toast } from "sonner";
import { useSecurity } from "@/components/providers/SecurityProvider";

interface CommissionAdjustment {
  id: string;
  adjustmentType: string;
  amount: number;
  reason: string | null;
  sourceReturnId: string | null;
  createdAt: string;
}

interface CommissionEntry {
  id: string;
  branchId: string;
  branchName: string;
  sellerId: string;
  sellerName: string;
  saleId: string;
  saleNumber: string;
  saleItemId: string;
  productName: string;
  eligibleNetValue: number;
  appliedPercentage: number;
  originalCommissionAmount: number;
  adjustedAmount: number;
  netCommissionAmount: number;
  paidAmount: number;
  status: "PENDING" | "APPROVED" | "PAID" | "REVERSED" | string;
  competencyPeriod: string;
  soldAt: string;
  adjustments: CommissionAdjustment[];
}

interface CommissionSummaryKpis {
  totalEarned: number;
  totalPending: number;
  totalApproved: number;
  totalPaid: number;
  totalAdjusted: number;
  totalNetPayable: number;
  totalEntries: number;
}

export default function CommissionsPage() {
  const { user, branches } = useSecurity();
  const currentBranchId = user?.primaryBranchId || (branches && branches.length > 0 ? branches[0].id : undefined);

  // States
  const [commissions, setCommissions] = useState<CommissionEntry[]>([]);
  const [kpis, setKpis] = useState<CommissionSummaryKpis>({
    totalEarned: 0,
    totalPending: 0,
    totalApproved: 0,
    totalPaid: 0,
    totalAdjusted: 0,
    totalNetPayable: 0,
    totalEntries: 0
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

  // Modal / Detail state
  const [selectedCommission, setSelectedCommission] = useState<CommissionEntry | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);
  const [actionProcessing, setActionProcessing] = useState(false);

  // Fetch real commissions from BFF
  const fetchCommissions = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      if (competencyFilter) params.set("competencyPeriod", competencyFilter);
      if (statusFilter !== "ALL") params.set("status", statusFilter);
      if (searchTerm) params.set("search", searchTerm);
      if (currentBranchId) params.set("branchId", currentBranchId);

      const res = await fetch(`/api/commissions?${params.toString()}`);
      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || `Erro ${res.status} ao carregar comissões`);
      }
      const data = await res.json();
      setCommissions(data.items || []);
      if (data.kpis) {
        setKpis(data.kpis);
      }
    } catch (err: any) {
      setError(err?.message || "Falha na comunicação com o servidor de comissões.");
      toast.error("Erro ao carregar comissões");
    } finally {
      setLoading(false);
    }
  }, [competencyFilter, statusFilter, searchTerm, currentBranchId]);

  useEffect(() => {
    fetchCommissions();
  }, [fetchCommissions]);

  // Handle Approve Batch
  const handleApproveBatch = async () => {
    setActionProcessing(true);
    try {
      const res = await fetch("/api/commissions/approve", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          branchId: currentBranchId,
          competencyPeriod: competencyFilter
        })
      });

      if (!res.ok) {
        const data = await res.json().catch(() => ({}));
        throw new Error(data.message || "Erro ao aprovar comissões.");
      }

      const data = await res.json();
      toast.success(`${data.approvedCount || 0} comissões aprovadas com sucesso!`);
      await fetchCommissions();
    } catch (err: any) {
      toast.error(err.message || "Falha ao aprovar comissões");
    } finally {
      setActionProcessing(false);
    }
  };

  // Badge helper
  const getStatusBadge = (s: string) => {
    switch (s) {
      case "PENDING":
        return <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">Pendente de Conferência</Badge>;
      case "APPROVED":
        return <Badge variant="outline" className="border-blue-500 text-blue-500 bg-blue-500/10">Aprovada para Pagamento</Badge>;
      case "PAID":
        return <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">Liquidada / Paga</Badge>;
      case "REVERSED":
        return <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">Estornada / Cancelada</Badge>;
      default:
        return <Badge variant="outline">{s}</Badge>;
    }
  };

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Comissões" }
            ]}
          />
          <PageTitle title="Cockpit de Comissões Comerciais" />
          <p className="text-sm text-muted-foreground mt-1">
            Apuração determinística por margem de venda e regras de comissionamento de filiais
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button 
            variant="outline" 
            size="sm" 
            onClick={fetchCommissions} 
            disabled={loading}
          >
            <RefreshCcw className={`mr-2 h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            Recarregar
          </Button>
          <Button 
            size="sm" 
            onClick={handleApproveBatch} 
            disabled={actionProcessing || loading || kpis.totalPending === 0}
            className="bg-primary text-primary-foreground"
          >
            <ShieldCheck className="mr-2 h-4 w-4" />
            Aprovar Competência ({competencyFilter})
          </Button>
        </div>
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-destructive flex items-center gap-3">
          <AlertCircle className="h-5 w-5 shrink-0" />
          <div className="text-sm font-medium">{error}</div>
        </div>
      )}

      {/* KPIs Cards - Aggregated Real Values */}
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        <Card className="border-l-4 border-l-blue-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Comissão Total Gerada</CardTitle>
            <Award className="h-4 w-4 text-blue-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">
              {loading ? "..." : `R$ ${kpis.totalEarned.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Base bruta de vendas elegíveis
            </p>
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-amber-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Pendente de Conferência</CardTitle>
            <Percent className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-amber-600">
              {loading ? "..." : `R$ ${kpis.totalPending.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Aguardando aprovação do gestor
            </p>
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-rose-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Estornos e Devoluções</CardTitle>
            <ArrowDownLeft className="h-4 w-4 text-rose-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-rose-600">
              {loading ? "..." : `R$ ${kpis.totalAdjusted.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Ajustes de devoluções acumulados
            </p>
          </CardContent>
        </Card>

        <Card className="border-l-4 border-l-emerald-500">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Líquido a Pagar</CardTitle>
            <DollarSign className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-600">
              {loading ? "..." : `R$ ${kpis.totalNetPayable.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Total consolidado com deduções
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Filters and Search */}
      <Card>
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Extrato Detalhado de Comissões</CardTitle>
              <CardDescription>
                Rastreabilidade de vendas, comissões originais, percentuais e estornos de devoluções
              </CardDescription>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              {/* Competency Filter */}
              <div className="flex items-center gap-2">
                <span className="text-xs font-medium text-muted-foreground">Competência:</span>
                <Input
                  type="month"
                  value={competencyFilter}
                  onChange={(e) => setCompetencyFilter(e.target.value)}
                  className="w-40 h-9 text-xs"
                />
              </div>

              {/* Status Filter */}
              <Select value={statusFilter} onValueChange={setStatusFilter}>
                <SelectTrigger className="w-[180px] h-9">
                  <SelectValue placeholder="Status" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="ALL">Todos os Status</SelectItem>
                  <SelectItem value="PENDING">Pendentes</SelectItem>
                  <SelectItem value="APPROVED">Aprovadas</SelectItem>
                  <SelectItem value="PAID">Liquidadas</SelectItem>
                  <SelectItem value="REVERSED">Estornadas</SelectItem>
                </SelectContent>
              </Select>

              {/* Search */}
              <div className="relative w-full md:w-64">
                <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Venda ou Vendedor..."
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
                  <TableHead>Venda / Data</TableHead>
                  <TableHead>Vendedor</TableHead>
                  <TableHead>Filial</TableHead>
                  <TableHead className="text-right">Base Líquida</TableHead>
                  <TableHead className="text-center">% Aplicada</TableHead>
                  <TableHead className="text-right">Comissão Original</TableHead>
                  <TableHead className="text-right">Ajustes / Estornos</TableHead>
                  <TableHead className="text-right font-semibold">Comissão Líquida</TableHead>
                  <TableHead className="text-center">Status</TableHead>
                  <TableHead className="text-right">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={10} className="h-32 text-center text-muted-foreground">
                      <RefreshCcw className="h-6 w-6 animate-spin mx-auto mb-2" />
                      Consultando comissões no servidor...
                    </TableCell>
                  </TableRow>
                ) : commissions.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={10} className="h-32 text-center text-muted-foreground">
                      Nenhuma comissão encontrada para a competência {competencyFilter} com os filtros aplicados.
                    </TableCell>
                  </TableRow>
                ) : (
                  commissions.map((comm) => (
                    <TableRow key={comm.id}>
                      <TableCell>
                        <div className="font-medium">{comm.saleNumber}</div>
                        <div className="text-xs text-muted-foreground">
                          {new Date(comm.soldAt).toLocaleDateString("pt-BR")}
                        </div>
                      </TableCell>
                      <TableCell>
                        <div className="flex items-center gap-1.5 font-medium">
                          <UserCheck className="h-3.5 w-3.5 text-muted-foreground" />
                          {comm.sellerName}
                        </div>
                      </TableCell>
                      <TableCell className="text-xs text-muted-foreground">
                        {comm.branchName}
                      </TableCell>
                      <TableCell className="text-right">
                        R$ {comm.eligibleNetValue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-center">
                        <Badge variant="secondary" className="font-mono">
                          {comm.appliedPercentage.toFixed(2)}%
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right">
                        R$ {comm.originalCommissionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-right">
                        {comm.adjustedAmount > 0 ? (
                          <span className="text-rose-600 font-medium">
                            - R$ {comm.adjustedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                          </span>
                        ) : (
                          <span className="text-muted-foreground">—</span>
                        )}
                      </TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600">
                        R$ {comm.netCommissionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-center">
                        {getStatusBadge(comm.status)}
                      </TableCell>
                      <TableCell className="text-right">
                        <Button 
                          variant="ghost" 
                          size="sm"
                          onClick={() => {
                            setSelectedCommission(comm);
                            setDetailOpen(true);
                          }}
                        >
                          Detalhes
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>

      {/* Detail Dialog */}
      <Dialog open={detailOpen} onOpenChange={setDetailOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Receipt className="h-5 w-5 text-primary" />
              Detalhamento de Comissão — {selectedCommission?.saleNumber}
            </DialogTitle>
            <DialogDescription>
              Comprovante e rastreabilidade analítica de cálculo por item de venda
            </DialogDescription>
          </DialogHeader>

          {selectedCommission && (
            <div className="space-y-4 py-2">
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4 p-4 rounded-lg bg-muted/40 border">
                <div>
                  <div className="text-xs text-muted-foreground">Vendedor</div>
                  <div className="font-medium text-sm">{selectedCommission.sellerName}</div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Filial</div>
                  <div className="font-medium text-sm">{selectedCommission.branchName}</div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Competência</div>
                  <div className="font-medium text-sm">{selectedCommission.competencyPeriod}</div>
                </div>
                <div>
                  <div className="text-xs text-muted-foreground">Status Atual</div>
                  <div className="mt-0.5">{getStatusBadge(selectedCommission.status)}</div>
                </div>
              </div>

              <div className="rounded-lg border p-4 space-y-3">
                <h4 className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">
                  Cálculo e Composição Financeira
                </h4>
                <div className="grid grid-cols-2 gap-y-2 text-sm">
                  <span className="text-muted-foreground">Base Elegível Líquida:</span>
                  <span className="text-right font-medium">
                    R$ {selectedCommission.eligibleNetValue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>

                  <span className="text-muted-foreground">Alíquota Aplicada:</span>
                  <span className="text-right font-medium">
                    {selectedCommission.appliedPercentage.toFixed(2)}%
                  </span>

                  <span className="text-muted-foreground">Comissão Bruta Original:</span>
                  <span className="text-right font-medium">
                    R$ {selectedCommission.originalCommissionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>

                  <span className="text-muted-foreground">Deduções / Estornos de Devolução:</span>
                  <span className="text-right font-medium text-rose-600">
                    - R$ {selectedCommission.adjustedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                  </span>

                  <div className="col-span-2 border-t pt-2 mt-1 flex justify-between font-semibold text-base">
                    <span>Comissão Líquida a Receber:</span>
                    <span className="text-emerald-600">
                      R$ {selectedCommission.netCommissionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </span>
                  </div>
                </div>
              </div>

              {/* Adjustments Trail */}
              {selectedCommission.adjustments.length > 0 && (
                <div className="rounded-lg border p-4 space-y-2">
                  <h4 className="text-xs font-semibold uppercase tracking-wider text-rose-600 flex items-center gap-1.5">
                    <ArrowDownLeft className="h-4 w-4" />
                    Histórico de Estornos e Ajustes Registrados
                  </h4>
                  <div className="space-y-2 text-xs">
                    {selectedCommission.adjustments.map((adj) => (
                      <div key={adj.id} className="p-2.5 rounded bg-rose-500/10 border border-rose-500/20 flex justify-between items-center">
                        <div>
                          <span className="font-semibold">{adj.adjustmentType}</span> — {adj.reason || "Estorno operacional"}
                          <div className="text-[11px] text-muted-foreground mt-0.5">
                            {new Date(adj.createdAt).toLocaleString("pt-BR")}
                          </div>
                        </div>
                        <span className="font-mono font-bold text-rose-600">
                          - R$ {adj.amount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                        </span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          )}

          <DialogFooter>
            <Button variant="outline" onClick={() => setDetailOpen(false)}>
              Fechar
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
