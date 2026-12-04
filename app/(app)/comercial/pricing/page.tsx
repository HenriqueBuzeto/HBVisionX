"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import { TrendingUp, DollarSign, Percent, ShieldCheck, ShieldAlert, RefreshCcw, Layers, Search, Plus, Filter, Building2 } from "lucide-react";
import { toast } from "sonner";
import { useSecurity } from "@/components/providers/SecurityProvider";

type PolicyDto = {
  policyName: string;
  scope: string;
  priority: number;
  minimumContributionPercent: number;
  maximumAutomaticDiscountPercent: number;
  allowBelowCost: boolean;
  requiresApprovalBelowMargin: boolean;
  latestRevisionVersion: string;
};

export default function PricingCockpitPage() {
  const { user, branches, isLoading: securityLoading } = useSecurity();
  const [loading, setLoading] = useState(true);
  const [policy, setPolicy] = useState<PolicyDto | null>(null);
  const [searchTerm, setSearchTerm] = useState("");
  const [selectedBranchId, setSelectedBranchId] = useState<string>("");

  useEffect(() => {
    if (user?.primaryBranchId) {
      setSelectedBranchId(user.primaryBranchId);
    } else if (branches && branches.length > 0) {
      setSelectedBranchId(branches[0].id);
    }
  }, [user, branches]);

  const activeBranchId = selectedBranchId || user?.primaryBranchId || (branches?.[0]?.id ?? "");

  const fetchPricingData = async (branchId: string) => {
    if (!branchId) return;
    setLoading(true);
    try {
      const res = await fetch(`/api/v1/branches/${branchId}/pricing/policy/effective`);
      if (res.ok) {
        const json = await res.json();
        setPolicy(json);
      } else {
        setPolicy(null);
        toast.error("Política de pricing não encontrada para a filial selecionada.");
      }
    } catch (err) {
      toast.error("Erro ao carregar governança de pricing.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (activeBranchId) {
      fetchPricingData(activeBranchId);
    }
  }, [activeBranchId]);

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Pricing & Margem" }
            ]}
          />
          <PageTitle title="Governança de Pricing & Alçadas de Desconto" />
          <p className="text-sm text-muted-foreground mt-1">
            Parâmetros de margem bruta, simulação real-time no PDV e governança de alçadas comerciais
          </p>
        </div>
        <div className="flex items-center gap-3">
          {branches && branches.length > 1 && (
            <div className="flex items-center gap-2 mr-2">
              <Building2 className="h-4 w-4 text-muted-foreground" />
              <Select value={activeBranchId} onValueChange={(val) => setSelectedBranchId(val)}>
                <SelectTrigger className="w-[180px] h-9">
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
            </div>
          )}
          <Button variant="outline" size="sm" onClick={() => fetchPricingData(activeBranchId)} className="flex items-center gap-2">
            <RefreshCcw className="h-4 w-4" /> Atualizar
          </Button>
          <Button size="sm" className="flex items-center gap-2">
            <Plus className="h-4 w-4" /> Nova Regra de Pricing
          </Button>
        </div>
      </div>

      {/* KPI Cards Standard UI */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Margem de Contribuição Mínima</CardTitle>
            <Percent className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            {loading ? (
              <Skeleton className="h-8 w-24" />
            ) : (
              <div className="text-2xl font-bold text-emerald-500">
                {policy?.minimumContributionPercent.toFixed(1)}%
              </div>
            )}
            <p className="text-xs text-muted-foreground mt-1">Piso comercial aprovado</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Desconto Automático Máximo</CardTitle>
            <DollarSign className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            {loading ? (
              <Skeleton className="h-8 w-24" />
            ) : (
              <div className="text-2xl font-bold text-sky-500">
                {policy?.maximumAutomaticDiscountPercent.toFixed(1)}%
              </div>
            )}
            <p className="text-xs text-muted-foreground mt-1">Limite sem alçada gerencial</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Venda Abaixo do Custo</CardTitle>
            <ShieldAlert className="h-4 w-4 text-rose-500" />
          </CardHeader>
          <CardContent>
            {loading ? (
              <Skeleton className="h-8 w-24" />
            ) : (
              <div className="text-2xl font-bold">
                {policy?.allowBelowCost ? (
                  <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">PERMITIDO</Badge>
                ) : (
                  <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">BLOQUEADO</Badge>
                )}
              </div>
            )}
            <p className="text-xs text-muted-foreground mt-1">Proteção contra prejuízo direto</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Revisão Ativa</CardTitle>
            <Layers className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            {loading ? (
              <Skeleton className="h-8 w-24" />
            ) : (
              <div className="text-2xl font-bold font-mono text-amber-500">
                v{policy?.latestRevisionVersion}
              </div>
            )}
            <p className="text-xs text-muted-foreground mt-1">Vigência oficial do tenant</p>
          </CardContent>
        </Card>
      </div>

      {/* Regras e Simulação */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Alçadas e Parâmetros Vigentes</CardTitle>
              <CardDescription>
                Diretrizes ativas aplicadas na simulação do PDV e digitação de pedidos.
              </CardDescription>
            </div>
            <div className="relative flex-1 max-w-sm">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por política ou grupo..."
                className="pl-9"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <div className="rounded-md border border-border">
            <Table>
              <TableHeader>
                <TableRow className="bg-muted/40">
                  <TableHead>Política Comercial</TableHead>
                  <TableHead>Escopo</TableHead>
                  <TableHead className="text-right">Prioridade</TableHead>
                  <TableHead className="text-right">Margem Mínima (%)</TableHead>
                  <TableHead className="text-right">Desc. Automático (%)</TableHead>
                  <TableHead>Exige Alçada</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {loading ? (
                  <TableRow>
                    <TableCell colSpan={7} className="text-center py-6">
                      <Skeleton className="h-6 w-full" />
                    </TableCell>
                  </TableRow>
                ) : (
                  <TableRow>
                    <TableCell className="font-medium">{policy?.policyName}</TableCell>
                    <TableCell>
                      <Badge variant="outline">{policy?.scope}</Badge>
                    </TableCell>
                    <TableCell className="text-right font-mono">{policy?.priority}</TableCell>
                    <TableCell className="text-right font-semibold text-emerald-600">
                      {policy?.minimumContributionPercent.toFixed(1)}%
                    </TableCell>
                    <TableCell className="text-right font-semibold text-sky-600">
                      {policy?.maximumAutomaticDiscountPercent.toFixed(1)}%
                    </TableCell>
                    <TableCell>
                      {policy?.requiresApprovalBelowMargin ? (
                        <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">SIM (Diretoria/Gerência)</Badge>
                      ) : (
                        <Badge variant="outline">NÃO</Badge>
                      )}
                    </TableCell>
                    <TableCell className="text-right">
                      <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">VIGENTE</Badge>
                    </TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
