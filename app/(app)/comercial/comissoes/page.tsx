"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { DollarSign, Award, Percent, RefreshCcw, Search, UserCheck, TrendingUp } from "lucide-react";
import { toast } from "sonner";

interface CommissionEntry {
  id: string;
  saleNumber: string;
  sellerName: string;
  soldAt: string;
  calculationBaseAmount: number;
  ratePercent: number;
  commissionAmount: number;
  status: "CALCULATED" | "PAID" | "REVERSED";
  ruleSource: string;
}

const MOCK_COMMISSIONS: CommissionEntry[] = [
  {
    id: "1",
    saleNumber: "VD-2026-0042",
    sellerName: "Carlos Eduardo",
    soldAt: "2026-09-08T10:30:00",
    calculationBaseAmount: 1250.00,
    ratePercent: 3.5,
    commissionAmount: 43.75,
    status: "CALCULATED",
    ruleSource: "Regra Padrão Armações & Lentes 3.5%"
  },
  {
    id: "2",
    saleNumber: "VD-2026-0041",
    sellerName: "Fernanda Lima",
    soldAt: "2026-09-08T09:15:00",
    calculationBaseAmount: 680.50,
    ratePercent: 3.0,
    commissionAmount: 20.41,
    status: "CALCULATED",
    ruleSource: "Regra Padrão Solares 3.0%"
  },
  {
    id: "3",
    saleNumber: "VD-2026-0035",
    sellerName: "Carlos Eduardo",
    soldAt: "2026-09-05T16:00:00",
    calculationBaseAmount: 2450.00,
    ratePercent: 4.0,
    commissionAmount: 98.00,
    status: "PAID",
    ruleSource: "Bônus Meta Superada 4.0%"
  }
];

export default function CommissionsPage() {
  const [commissions, setCommissions] = useState<CommissionEntry[]>(MOCK_COMMISSIONS);
  const [searchTerm, setSearchTerm] = useState("");

  const filteredCommissions = commissions.filter((c) =>
    c.saleNumber.toLowerCase().includes(searchTerm.toLowerCase()) ||
    c.sellerName.toLowerCase().includes(searchTerm.toLowerCase())
  );

  const totalCommission = commissions.reduce((acc, curr) => acc + curr.commissionAmount, 0);
  const totalBase = commissions.reduce((acc, curr) => acc + curr.calculationBaseAmount, 0);

  const getStatusBadge = (s: CommissionEntry["status"]) => {
    switch (s) {
      case "CALCULATED": return <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">Aprovada / Prevista</Badge>;
      case "PAID": return <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">Paga no Fechamento</Badge>;
      case "REVERSED": return <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">Estornada</Badge>;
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
            Apuração transparente com rastreabilidade de cálculo por margem e regras de vendedores
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button variant="outline" size="sm" onClick={() => toast.success("Fechamento de comissão gerado com sucesso!")}>
            Gerar Fechamento Mensal
          </Button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Vendas Elegíveis no Período</CardTitle>
            <DollarSign className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">R$ {totalBase.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</div>
            <p className="text-xs text-muted-foreground mt-1">Base de cálculo apurada</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Comissão Total Prevista</CardTitle>
            <Award className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">R$ {totalCommission.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</div>
            <p className="text-xs text-muted-foreground mt-1">Lançamentos validados</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Alíquota Média Efetiva</CardTitle>
            <Percent className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-500">3.5%</div>
            <p className="text-xs text-muted-foreground mt-1">Conforme mix de produtos</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Estornos / Ajustes</CardTitle>
            <TrendingUp className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">R$ 0,00</div>
            <p className="text-xs text-muted-foreground mt-1">Sem estornos pendentes</p>
          </CardContent>
        </Card>
      </div>

      {/* Extrato com Explicabilidade */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Extrato Detalhado de Comissões</CardTitle>
              <CardDescription>
                Rastreabilidade completa do cálculo da comissão de cada venda.
              </CardDescription>
            </div>
            <div className="relative flex-1 max-w-sm">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por venda ou vendedor..."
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
                  <TableHead>Venda Origem</TableHead>
                  <TableHead>Vendedor</TableHead>
                  <TableHead>Regra de Comissão Aplicada</TableHead>
                  <TableHead className="text-right">Base (R$)</TableHead>
                  <TableHead className="text-right">Taxa (%)</TableHead>
                  <TableHead className="text-right">Comissão (R$)</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredCommissions.map((c) => (
                  <TableRow key={c.id}>
                    <TableCell className="font-mono font-medium text-primary">{c.saleNumber}</TableCell>
                    <TableCell className="font-medium">{c.sellerName}</TableCell>
                    <TableCell className="text-xs text-muted-foreground">{c.ruleSource}</TableCell>
                    <TableCell className="text-right">R$ {c.calculationBaseAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</TableCell>
                    <TableCell className="text-right font-mono">{c.ratePercent.toFixed(1)}%</TableCell>
                    <TableCell className="text-right font-semibold text-emerald-600">
                      R$ {c.commissionAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </TableCell>
                    <TableCell className="text-right">{getStatusBadge(c.status)}</TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
