"use client";

import { useEffect, useState, useTransition } from "react";
import Link from "next/link";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Building2,
  Users,
  DollarSign,
  Plus,
  Search,
  ShieldCheck,
  RefreshCw,
  ExternalLink,
  Tag,
  CreditCard,
  AlertCircle
} from "lucide-react";
import { toast } from "sonner";

interface CommercialAgreementItem {
  id: string;
  name: string;
  code?: string | null;
  description?: string | null;
  discountType: string;
  discountValue: number;
  maxDiscountPercentage?: number | null;
  activeBeneficiariesCount: number;
  totalDiscountGrantedAmount: number;
  salesUsageCount: number;
  requiresAuthorization: boolean;
  requiresCardNumber: boolean;
  validityStart?: string | null;
  validityEnd?: string | null;
  status: "ACTIVE" | "EXPIRED" | "INACTIVE";
}

interface CommercialAgreementsSummary {
  totalAgreements: number;
  activeAgreementsCount: number;
  totalBeneficiaries: number;
  totalDiscountGrantedAmount: number;
  totalSalesUtilized: number;
  pricingIntegrationStatus: string;
  items: CommercialAgreementItem[];
}

interface BeneficiaryItem {
  linkId: string;
  customerId: string;
  customerName: string;
  customerDocument?: string | null;
  cardNumber?: string | null;
  validUntil?: string | null;
  isPrimary: boolean;
  active: boolean;
  createdAt: string;
}

export default function ConventionsCommercialPage() {
  const [data, setData] = useState<CommercialAgreementsSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState<"ALL" | "ACTIVE" | "EXPIRED" | "INACTIVE">("ALL");

  // Beneficiaries inspection dialog
  const [selectedAgreement, setSelectedAgreement] = useState<CommercialAgreementItem | null>(null);
  const [beneficiaries, setBeneficiaries] = useState<BeneficiaryItem[]>([]);
  const [loadingBeneficiaries, setLoadingBeneficiaries] = useState(false);
  const [isPending, startTransition] = useTransition();

  const loadSummary = async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await fetch("/api/comercial/convenios");
      if (!res.ok) {
        const payload = await res.json().catch(() => null);
        throw new Error(payload?.message || `Erro HTTP ${res.status}`);
      }
      const json: CommercialAgreementsSummary = await res.json();
      setData(json);
    } catch (err: any) {
      setError(err?.message || "Falha ao carregar dados de convênios comerciais.");
      toast.error("Erro ao carregar convênios", { description: err?.message });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadSummary();
  }, []);

  const openBeneficiariesModal = async (agreement: CommercialAgreementItem) => {
    setSelectedAgreement(agreement);
    setLoadingBeneficiaries(true);
    setBeneficiaries([]);
    try {
      const res = await fetch(`/api/comercial/convenios/${agreement.id}/beneficiarios`);
      if (res.ok) {
        const items = await res.json();
        setBeneficiaries(Array.isArray(items) ? items : []);
      } else {
        toast.error("Falha ao obter beneficiários do convênio.");
      }
    } catch (e: any) {
      toast.error("Erro ao buscar beneficiários", { description: e?.message });
    } finally {
      setLoadingBeneficiaries(false);
    }
  };

  const agreements = data?.items || [];

  const filteredAgreements = agreements.filter((a) => {
    const matchesSearch =
      a.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
      (a.code && a.code.toLowerCase().includes(searchTerm.toLowerCase())) ||
      (a.description && a.description.toLowerCase().includes(searchTerm.toLowerCase()));

    const matchesStatus =
      statusFilter === "ALL" || a.status === statusFilter;

    return matchesSearch && matchesStatus;
  });

  const totalActive = data?.activeAgreementsCount ?? 0;
  const totalBeneficiaries = data?.totalBeneficiaries ?? 0;
  const totalDiscounts = data?.totalDiscountGrantedAmount ?? 0;
  const totalSalesCount = data?.totalSalesUtilized ?? 0;

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      {/* Cabeçalho */}
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Convênios Comerciais" }
            ]}
          />
          <PageTitle title="Cockpit Comercial de Convênios & Parcerias" />
          <p className="text-sm text-muted-foreground mt-1">
            Monitoramento de utilização comercial, parcerias corporativas e elegibilidade de descontos vinculada ao Pricing.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button
            variant="outline"
            size="sm"
            onClick={loadSummary}
            disabled={loading}
            className="flex items-center gap-1.5"
          >
            <RefreshCw className={`h-4 w-4 ${loading ? "animate-spin" : ""}`} />
            Atualizar
          </Button>
          <Button asChild className="flex items-center gap-2">
            <Link href="/cadastros/clientes/convenios">
              <Plus className="h-4 w-4" /> Novo / Gerenciar no Cadastros
            </Link>
          </Button>
        </div>
      </div>

      {error && (
        <div className="rounded-lg border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive flex items-center justify-between">
          <div className="flex items-center gap-2">
            <AlertCircle className="h-4 w-4" />
            <span>{error}</span>
          </div>
          <Button variant="outline" size="sm" onClick={loadSummary}>
            Tentar novamente
          </Button>
        </div>
      )}

      {/* KPIs Reais */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Convênios Vigentes</CardTitle>
            <Building2 className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">
              {loading ? "..." : `${totalActive} Ativos`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              De {data?.totalAgreements ?? 0} contratos registrados
            </p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Beneficiários Vinculados</CardTitle>
            <Users className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">
              {loading ? "..." : `${totalBeneficiaries} Clientes`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Elegíveis a descontos corporativos</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Total Descontos em Vendas</CardTitle>
            <DollarSign className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-500">
              {loading
                ? "..."
                : `R$ ${totalDiscounts.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}`}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              Em {totalSalesCount} transações comerciais auditadas
            </p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Tabelas de Margem / Pricing</CardTitle>
            <ShieldCheck className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">
              {data?.pricingIntegrationStatus === "CONFIGURED"
                ? "CONFIGURADAS"
                : data?.pricingIntegrationStatus === "NOT_CONFIGURED"
                ? "NÃO VINCULADAS"
                : "CONSULTANDO"}
            </div>
            <p className="text-xs text-muted-foreground mt-1">
              {data?.pricingIntegrationStatus === "CONFIGURED"
                ? "Tabelas de desconto ativas no motor"
                : "Sem tabelas vinculadas aos convênios"}
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Lista Principal com Filtros */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Painel Comercial de Parcerias e Convênios</CardTitle>
              <CardDescription>
                Regras comerciais aplicadas na identificação do cliente no Balcão ou PDV. Fonte da verdade em Cadastros.
              </CardDescription>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              <div className="flex items-center gap-1 border rounded-md p-1 bg-muted/20">
                <Button
                  variant={statusFilter === "ALL" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("ALL")}
                  className="h-7 text-xs"
                >
                  Todos
                </Button>
                <Button
                  variant={statusFilter === "ACTIVE" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("ACTIVE")}
                  className="h-7 text-xs"
                >
                  Vigentes
                </Button>
                <Button
                  variant={statusFilter === "EXPIRED" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("EXPIRED")}
                  className="h-7 text-xs"
                >
                  Expirados
                </Button>
                <Button
                  variant={statusFilter === "INACTIVE" ? "default" : "ghost"}
                  size="sm"
                  onClick={() => setStatusFilter("INACTIVE")}
                  className="h-7 text-xs"
                >
                  Inativos
                </Button>
              </div>
              <div className="relative w-64">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Buscar por convênio ou código..."
                  className="pl-9 h-9"
                  value={searchTerm}
                  onChange={(e) => setSearchTerm(e.target.value)}
                />
              </div>
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <div className="rounded-md border border-border">
            <Table>
              <TableHeader>
                <TableRow className="bg-muted/40">
                  <TableHead>Convênio / Entidade</TableHead>
                  <TableHead>Código / Regra</TableHead>
                  <TableHead className="text-right">Desconto Comercial</TableHead>
                  <TableHead className="text-right">Beneficiários</TableHead>
                  <TableHead className="text-right">Vendas Concluídas</TableHead>
                  <TableHead className="text-right">Total Descontos</TableHead>
                  <TableHead className="text-right">Vigência</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                  <TableHead className="text-center">Ações</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={9} className="text-center py-8 text-muted-foreground">
                      Carregando convênios comerciais...
                    </TableCell>
                  </TableRow>
                ) : filteredAgreements.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={9} className="text-center py-8 text-muted-foreground">
                      Nenhum convênio encontrado com os filtros selecionados.
                    </TableCell>
                  </TableRow>
                ) : (
                  filteredAgreements.map((a) => (
                    <TableRow key={a.id}>
                      <TableCell className="font-medium">
                        <div className="flex flex-col">
                          <span>{a.name}</span>
                          {a.description && (
                            <span className="text-xs text-muted-foreground line-clamp-1">{a.description}</span>
                          )}
                        </div>
                      </TableCell>
                      <TableCell className="font-mono text-xs text-muted-foreground">
                        <div className="flex items-center gap-1.5">
                          {a.code ? <Badge variant="secondary" className="font-mono text-xs">{a.code}</Badge> : "—"}
                          {a.requiresCardNumber && <span title="Exige Carteirinha"><CreditCard className="h-3 w-3 text-muted-foreground" /></span>}
                          {a.requiresAuthorization && <span title="Exige Autorização"><Tag className="h-3 w-3 text-amber-500" /></span>}
                        </div>
                      </TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600">
                        {a.discountType === "percentage"
                          ? `${a.discountValue}%`
                          : a.discountType === "fixed_value"
                          ? `R$ ${a.discountValue.toFixed(2)}`
                          : a.discountType}
                        {a.maxDiscountPercentage && (
                          <span className="text-xs block text-muted-foreground">
                            teto: {a.maxDiscountPercentage}%
                          </span>
                        )}
                      </TableCell>
                      <TableCell className="text-right">
                        <Button
                          variant="ghost"
                          size="sm"
                          className="h-7 px-2 font-mono text-sky-600 hover:text-sky-700"
                          onClick={() => openBeneficiariesModal(a)}
                        >
                          <Users className="h-3.5 w-3.5 mr-1" />
                          {a.activeBeneficiariesCount}
                        </Button>
                      </TableCell>
                      <TableCell className="text-right font-mono text-muted-foreground">
                        {a.salesUsageCount}
                      </TableCell>
                      <TableCell className="text-right font-mono text-indigo-600">
                        R$ {a.totalDiscountGrantedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-right text-xs">
                        {a.validityEnd
                          ? new Date(a.validityEnd).toLocaleDateString("pt-BR")
                          : "Indeterminada"}
                      </TableCell>
                      <TableCell className="text-right">
                        {a.status === "ACTIVE" && (
                          <Badge variant="outline" className="border-emerald-500 text-emerald-600 bg-emerald-500/10">
                            VIGENTE
                          </Badge>
                        )}
                        {a.status === "EXPIRED" && (
                          <Badge variant="outline" className="border-amber-500 text-amber-600 bg-amber-500/10">
                            EXPIRADO
                          </Badge>
                        )}
                        {a.status === "INACTIVE" && (
                          <Badge variant="outline" className="border-muted text-muted-foreground bg-muted/20">
                            INATIVO
                          </Badge>
                        )}
                      </TableCell>
                      <TableCell className="text-center">
                        <Button asChild variant="ghost" size="sm" className="h-7 px-2" title="Editar no Cadastro Oficial">
                          <Link href="/cadastros/clientes/convenios">
                            <ExternalLink className="h-3.5 w-3.5" />
                          </Link>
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

      {/* Diálogo de Inspeção de Beneficiários */}
      <Dialog open={!!selectedAgreement} onOpenChange={(open) => !open && setSelectedAgreement(null)}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Users className="h-5 w-5 text-sky-600" />
              Beneficiários Cadastrados — {selectedAgreement?.name}
            </DialogTitle>
            <DialogDescription>
              Clientes vinculados com autorização para utilização do convênio e tabela de desconto comercial.
            </DialogDescription>
          </DialogHeader>

          <div className="py-2">
            {loadingBeneficiaries ? (
              <div className="py-8 text-center text-sm text-muted-foreground">
                Carregando beneficiários do convênio...
              </div>
            ) : beneficiaries.length === 0 ? (
              <div className="py-8 text-center text-sm text-muted-foreground">
                Nenhum beneficiário vinculado a este convênio até o momento.
              </div>
            ) : (
              <div className="rounded-md border max-h-80 overflow-y-auto">
                <Table>
                  <TableHeader>
                    <TableRow className="bg-muted/30">
                      <TableHead>Beneficiário</TableHead>
                      <TableHead>CPF / Documento</TableHead>
                      <TableHead>Carteirinha</TableHead>
                      <TableHead>Validade</TableHead>
                      <TableHead className="text-right">Status</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {beneficiaries.map((b) => (
                      <TableRow key={b.linkId}>
                        <TableCell className="font-medium text-sm">
                          {b.customerName}
                          {b.isPrimary && (
                            <Badge variant="outline" className="ml-2 text-[10px] py-0 border-sky-400 text-sky-600">
                              Principal
                            </Badge>
                          )}
                        </TableCell>
                        <TableCell className="text-xs font-mono text-muted-foreground">
                          {b.customerDocument || "—"}
                        </TableCell>
                        <TableCell className="text-xs font-mono">
                          {b.cardNumber || "—"}
                        </TableCell>
                        <TableCell className="text-xs">
                          {b.validUntil ? new Date(b.validUntil).toLocaleDateString("pt-BR") : "Indeterminada"}
                        </TableCell>
                        <TableCell className="text-right">
                          <Badge
                            variant="outline"
                            className={
                              b.active
                                ? "border-emerald-500 text-emerald-600 bg-emerald-500/10 text-xs"
                                : "border-muted text-muted-foreground text-xs"
                            }
                          >
                            {b.active ? "Ativo" : "Inativo"}
                          </Badge>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </div>
            )}
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
