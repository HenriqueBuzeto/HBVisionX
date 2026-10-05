"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Progress } from "@/components/ui/progress";
import { Target, TrendingUp, DollarSign, Award, Plus, Users, Search } from "lucide-react";
import { toast } from "sonner";

interface SellerGoalItem {
  id: string;
  sellerName: string;
  targetAmount: number;
  achievedAmount: number;
  ticketAverage: number;
  salesCount: number;
  percentage: number;
}

const MOCK_GOALS: SellerGoalItem[] = [
  {
    id: "1",
    sellerName: "Carlos Eduardo",
    targetAmount: 45000.00,
    achievedAmount: 38250.00,
    ticketAverage: 1275.00,
    salesCount: 30,
    percentage: 85.0
  },
  {
    id: "2",
    sellerName: "Fernanda Lima",
    targetAmount: 40000.00,
    achievedAmount: 42800.00,
    ticketAverage: 1426.66,
    salesCount: 30,
    percentage: 107.0
  },
  {
    id: "3",
    sellerName: "Roberto Santos",
    targetAmount: 35000.00,
    achievedAmount: 21000.00,
    ticketAverage: 1050.00,
    salesCount: 20,
    percentage: 60.0
  }
];

export default function MetasPage() {
  const [goals, setGoals] = useState<SellerGoalItem[]>(MOCK_GOALS);
  const [searchTerm, setSearchTerm] = useState("");

  const totalTarget = goals.reduce((acc, g) => acc + g.targetAmount, 0);
  const totalAchieved = goals.reduce((acc, g) => acc + g.achievedAmount, 0);
  const overallPercentage = (totalAchieved / totalTarget) * 100;

  const filteredGoals = goals.filter((g) =>
    g.sellerName.toLowerCase().includes(searchTerm.toLowerCase())
  );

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
            Performance executiva de vendas por equipe e atingimento mensal de alvos
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button className="flex items-center gap-2" onClick={() => toast.info("Definição de nova meta comercial ativada.")}>
            <Plus className="h-4 w-4" /> Definir Nova Meta
          </Button>
        </div>
      </div>

      {/* KPI Cards Executivos */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Meta Global da Filial</CardTitle>
            <Target className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">R$ {totalTarget.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</div>
            <p className="text-xs text-muted-foreground mt-1">Competência Setembro/2026</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Realizado Efetivo</CardTitle>
            <DollarSign className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">R$ {totalAchieved.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</div>
            <p className="text-xs text-muted-foreground mt-1">Vendas homologadas no caixa</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">% Atingimento Geral</CardTitle>
            <TrendingUp className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold font-mono text-indigo-500">{overallPercentage.toFixed(1)}%</div>
            <Progress value={overallPercentage} className="h-2 mt-2" />
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Restante para Alvo</CardTitle>
            <Award className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-amber-500">
              R$ {(totalTarget - totalAchieved).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Diferença para 100% da meta</p>
          </CardContent>
        </Card>
      </div>

      {/* Tabela de Ranking e Vendedores */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Performance por Vendedor</CardTitle>
              <CardDescription>
                Acompanhamento individual de atingimento, ticket médio e volume de vendas.
              </CardDescription>
            </div>
            <div className="relative flex-1 max-w-sm">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por vendedor..."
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
                  <TableHead>Vendedor</TableHead>
                  <TableHead className="text-right">Meta (R$)</TableHead>
                  <TableHead className="text-right">Realizado (R$)</TableHead>
                  <TableHead className="text-right">Ticket Médio</TableHead>
                  <TableHead className="text-right">Progresso</TableHead>
                  <TableHead className="text-right">Status Meta</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredGoals.map((g) => (
                  <TableRow key={g.id}>
                    <TableCell className="font-medium">{g.sellerName}</TableCell>
                    <TableCell className="text-right">R$ {g.targetAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</TableCell>
                    <TableCell className="text-right font-semibold text-emerald-600">
                      R$ {g.achievedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </TableCell>
                    <TableCell className="text-right font-mono">R$ {g.ticketAverage.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</TableCell>
                    <TableCell className="text-right w-48">
                      <div className="space-y-1">
                        <div className="text-xs font-mono font-bold">{g.percentage.toFixed(1)}%</div>
                        <Progress value={g.percentage} className="h-1.5" />
                      </div>
                    </TableCell>
                    <TableCell className="text-right">
                      {g.percentage >= 100 ? (
                        <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">SUPERADA</Badge>
                      ) : g.percentage >= 80 ? (
                        <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">NO CAMINHO</Badge>
                      ) : (
                        <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">ATENÇÃO</Badge>
                      )}
                    </TableCell>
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
