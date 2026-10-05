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
import { Skeleton } from "@/components/ui/skeleton";
import { Search, Plus, RotateCcw, AlertCircle, CheckCircle2, DollarSign, PackageCheck, Filter } from "lucide-react";
import { toast } from "sonner";
import Link from "next/link";

interface SaleReturnItem {
  id: string;
  returnNumber: string;
  originalSaleNumber: string;
  customerName: string;
  returnedAmount: number;
  reason: string;
  stockDestination: "RETURN_TO_STOCK" | "QUARANTINE" | "DISCARD";
  restitutionMethod: "CREDIT" | "REFUND" | "EXCHANGE";
  status: "ANALYSIS" | "COMPLETED" | "REJECTED";
  createdAt: string;
}

const MOCK_RETURNS: SaleReturnItem[] = [
  {
    id: "1",
    returnNumber: "DEV-2026-0012",
    originalSaleNumber: "VD-2026-0038",
    customerName: "Mariana Alcantara",
    returnedAmount: 490.00,
    reason: "Desistência por tamanho inadequado da armação",
    stockDestination: "RETURN_TO_STOCK",
    restitutionMethod: "CREDIT",
    status: "COMPLETED",
    createdAt: "2026-09-07T14:30:00"
  },
  {
    id: "2",
    returnNumber: "DEV-2026-0011",
    originalSaleNumber: "VD-2026-0029",
    customerName: "Lucas Mendes",
    returnedAmount: 1250.00,
    reason: "Defeito no tratamento anti-risco da lente",
    stockDestination: "QUARANTINE",
    restitutionMethod: "EXCHANGE",
    status: "ANALYSIS",
    createdAt: "2026-09-08T09:15:00"
  }
];

export default function ReturnsPage() {
  const [returns, setReturns] = useState<SaleReturnItem[]>(MOCK_RETURNS);
  const [searchTerm, setSearchTerm] = useState("");
  const [loading, setLoading] = useState(false);

  const filteredReturns = returns.filter((r) =>
    r.returnNumber.toLowerCase().includes(searchTerm.toLowerCase()) ||
    r.originalSaleNumber.toLowerCase().includes(searchTerm.toLowerCase()) ||
    r.customerName.toLowerCase().includes(searchTerm.toLowerCase())
  );

  const getStatusBadge = (status: SaleReturnItem["status"]) => {
    switch (status) {
      case "COMPLETED": return <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">Concluída</Badge>;
      case "ANALYSIS": return <Badge variant="outline" className="border-amber-500 text-amber-500 bg-amber-500/10">Em Análise</Badge>;
      case "REJECTED": return <Badge variant="outline" className="border-rose-500 text-rose-500 bg-rose-500/10">Rejeitada</Badge>;
    }
  };

  const getStockBadge = (dest: SaleReturnItem["stockDestination"]) => {
    switch (dest) {
      case "RETURN_TO_STOCK": return <Badge variant="outline">Estoque Disponível</Badge>;
      case "QUARANTINE": return <Badge variant="outline" className="border-purple-500 text-purple-500 bg-purple-500/10">Quarentena / Lab</Badge>;
      case "DISCARD": return <Badge variant="outline" className="border-slate-500 text-slate-500 bg-slate-500/10">Descarte</Badge>;
    }
  };

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Trocas & Devoluções" }
            ]}
          />
          <PageTitle title="Gestão de Trocas e Devoluções Comerciais" />
          <p className="text-sm text-muted-foreground mt-1">
            Processamento de devoluções com destinação de estoque e restituição de valores
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Link href="/comercial/trocas-devolucoes/nova">
            <Button className="flex items-center gap-2">
              <Plus className="h-4 w-4" /> Nova Devolução / Troca
            </Button>
          </Link>
        </div>
      </div>

      {/* KPIs */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Em Análise</CardTitle>
            <RotateCcw className="h-4 w-4 text-amber-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-amber-500">1 Solicitação</div>
            <p className="text-xs text-muted-foreground mt-1">Aguardando conferência técnica</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Estoque em Quarentena</CardTitle>
            <PackageCheck className="h-4 w-4 text-purple-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-purple-500">1 Item</div>
            <p className="text-xs text-muted-foreground mt-1">Defeito de fábrica em inspeção</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Créditos Gerados</CardTitle>
            <DollarSign className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">R$ 490,00</div>
            <p className="text-xs text-muted-foreground mt-1">Saldo em carteira do cliente</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Concluídas no Mês</CardTitle>
            <CheckCircle2 className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">1 Devolução</div>
            <p className="text-xs text-muted-foreground mt-1">Processadas com sucesso</p>
          </CardContent>
        </Card>
      </div>

      {/* Lista */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div className="relative flex-1 max-w-md">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por devolução, venda ou cliente..."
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
                  <TableHead>Número</TableHead>
                  <TableHead>Venda Origem</TableHead>
                  <TableHead>Cliente</TableHead>
                  <TableHead>Motivo</TableHead>
                  <TableHead>Destino Estoque</TableHead>
                  <TableHead className="text-right">Valor Restituído</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredReturns.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={7} className="text-center py-6 text-muted-foreground">
                      Nenhuma devolução encontrada.
                    </TableCell>
                  </TableRow>
                ) : (
                  filteredReturns.map((r) => (
                    <TableRow key={r.id}>
                      <TableCell className="font-mono font-medium text-primary">{r.returnNumber}</TableCell>
                      <TableCell className="font-mono text-muted-foreground">{r.originalSaleNumber}</TableCell>
                      <TableCell className="font-medium">{r.customerName}</TableCell>
                      <TableCell className="text-xs max-w-xs truncate">{r.reason}</TableCell>
                      <TableCell>{getStockBadge(r.stockDestination)}</TableCell>
                      <TableCell className="text-right font-semibold text-emerald-600">
                        R$ {r.returnedAmount.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                      </TableCell>
                      <TableCell className="text-right">{getStatusBadge(r.status)}</TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
