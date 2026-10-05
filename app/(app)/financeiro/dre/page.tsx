"use client";

import React, { useState, useEffect, useMemo } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

// Layout & UI Core
import { FinancialPageLayout } from "@/components/financial/FinancialPageLayout";
import { FinancialHeader } from "@/components/financial/FinancialHeader";
import { FinancialKpiGrid } from "@/components/financial/FinancialKpiGrid";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Switch } from "@/components/ui/switch";
import { Label } from "@/components/ui/label";

import {
  ChevronRight,
  ChevronDown,
  RefreshCcw,
  Building2,
  ExternalLink,
  PieChart,
  TrendingUp,
  FileSpreadsheet,
  AlertCircle
} from "lucide-react";

import { cn } from "@/lib/utils";
import { formatBRL } from "@/lib/finance/money";
import { FinancialKpi } from "@/components/financial/types";

type DreNode = {
  id: string;
  code: string;
  name: string;
  amount: number;
  type: "positive" | "negative" | "total";
  drillDownUrl?: string | null;
  children?: DreNode[];
};

type AccrualDreStatementData = {
  year: number;
  month: number;
  periodFormatted: string;
  branchId?: string | null;
  isConsolidated: boolean;
  grossRevenueAmount: number;
  netRevenueAmount: number;
  cpvAmount: number;
  grossMarginAmount: number;
  grossMarginPercent: number;
  operatingExpensesAmount: number;
  ebitdaAmount: number;
  netFinancialAmount: number;
  netProfitAmount: number;
  netProfitPercent: number;
  treeNodes: DreNode[];
};

import { RouteGuard } from "@/components/security/RouteGuard";

export default function AccrualDrePage() {
  return (
    <RouteGuard permission="finance.dre.view">
      <AccrualDreContent />
    </RouteGuard>
  );
}

function AccrualDreContent() {
  const router = useRouter();
  const [loading, setLoading] = useState(false);
  const [year, setYear] = useState("2026");
  const [month, setMonth] = useState("9");
  const [includeAllBranches, setIncludeAllBranches] = useState(false);

  const [expandedNodes, setExpandedNodes] = useState<Record<string, boolean>>({
    "1": true,
    "2": true,
    "4": true,
    "6": true
  });

  const [statement, setStatement] = useState<AccrualDreStatementData>({
    year: 2026,
    month: 9,
    periodFormatted: "09/2026",
    isConsolidated: false,
    grossRevenueAmount: 150000.00,
    netRevenueAmount: 141000.00,
    cpvAmount: 45000.00,
    grossMarginAmount: 96000.00,
    grossMarginPercent: 68.09,
    operatingExpensesAmount: 36000.00,
    ebitdaAmount: 60000.00,
    netFinancialAmount: 0.00,
    netProfitAmount: 60000.00,
    netProfitPercent: 42.55,
    treeNodes: [
      { id: "1", code: "1", name: "RECEITA OPERACIONAL BRUTA", amount: 150000.00, type: "total", drillDownUrl: "/vendas?status=completed", children: [
        { id: "1.1", code: "1.1", name: "Vendas de Armações & Lentes (Produtos)", amount: 150000.00, type: "positive", drillDownUrl: "/vendas" }
      ]},
      { id: "2", code: "2", name: "(-) DEDUÇÕES E IMPOSTOS DA RECEITA BRUTA", amount: 9000.00, type: "negative", drillDownUrl: "/fiscal/documentos", children: [
        { id: "2.1", code: "2.1", name: "Impostos Estimados / Simples Nacional", amount: 9000.00, type: "negative", drillDownUrl: "/fiscal/documentos" }
      ]},
      { id: "3", code: "3", name: "(=) RECEITA OPERACIONAL LÍQUIDA", amount: 141000.00, type: "total" },
      { id: "4", code: "4", name: "(-) CUSTO DOS PRODUTOS VENDIDOS (CPV/CMV)", amount: 45000.00, type: "negative", drillDownUrl: "/estoque/movimentacoes", children: [
        { id: "4.1", code: "4.1", name: "Custo Real dos Produtos Efetivamente Baixados", amount: 45000.00, type: "negative", drillDownUrl: "/estoque/movimentacoes" }
      ]},
      { id: "5", code: "5", name: "(=) MARGEM BRUTA OPERACIONAL", amount: 96000.00, type: "total" },
      { id: "6", code: "6", name: "(-) DESPESAS OPERACIONAIS FIXAS & VARIÁVEIS", amount: 36000.00, type: "negative", drillDownUrl: "/financeiro/pagar", children: [
        { id: "6.1", code: "6.1", name: "Despesas de Pessoal & Comissões de Vendas", amount: 12000.00, type: "negative", drillDownUrl: "/comissoes" },
        { id: "6.2", code: "6.2", name: "Outras Despesas Operacionais / Fornecedores", amount: 24000.00, type: "negative", drillDownUrl: "/financeiro/pagar" }
      ]},
      { id: "7", code: "7", name: "(=) RESULTADO OPERACIONAL (EBITDA)", amount: 60000.00, type: "total" },
      { id: "8", code: "8", name: "(+/-) RESULTADO FINANCEIRO LÍQUIDO", amount: 0.00, type: "total" },
      { id: "9", code: "9", name: "(=) RESULTADO LÍQUIDO DO EXERCÍCIO (RLE)", amount: 60000.00, type: "total" }
    ]
  });

  const toggleNode = (id: string) => {
    setExpandedNodes(prev => ({ ...prev, [id]: !prev[id] }));
  };

  const loadDre = async () => {
    setLoading(true);
    try {
      const res = await fetch(`/api/v1/branches/00000000-0000-0000-0000-000000000000/financial/dre/accrual-statement?year=${year}&month=${month}&includeAllBranches=${includeAllBranches}`).catch(() => null);
      if (res?.ok) {
        const data = await res.json();
        setStatement(data);
      }
    } catch (err) {
      toast.error("Erro ao carregar DRE Gerencial por Competência.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadDre();
  }, [year, month, includeAllBranches]);

  // KPIs da DRE
  const kpis: FinancialKpi[] = useMemo(() => {
    return [
      { id: "d1", title: "Receita Bruta", value: statement.grossRevenueAmount * 100, format: "currency", iconName: "wallet" },
      { id: "d2", title: "Receita Líquida", value: statement.netRevenueAmount * 100, format: "currency", iconName: "verify" },
      { id: "d3", title: "CPV / CMV Real", value: statement.cpvAmount * 100, format: "currency", iconName: "warning" },
      { id: "d4", title: "Margem Bruta (%)", value: statement.grossMarginPercent, format: "percent", iconName: "percent" },
      { id: "d5", title: "Resultado Líquido (RLE)", value: statement.netProfitAmount * 100, format: "currency", iconName: "verify" }
    ];
  }, [statement]);

  // Renderer Hierárquico dos Nós da DRE
  const renderNodeRows = (node: DreNode, depth = 0) => {
    const isExpanded = !!expandedNodes[node.id];
    const hasChildren = node.children && node.children.length > 0;

    return (
      <React.Fragment key={node.id}>
        <TableRow
          onClick={() => hasChildren && toggleNode(node.id)}
          className={cn(
            "border-b border-border/30 hover:bg-muted/20 transition-colors",
            hasChildren ? "cursor-pointer" : "",
            node.type === "total" ? "bg-muted/40 font-extrabold text-foreground" : "font-medium"
          )}
        >
          <TableCell className="text-xs py-3 flex items-center gap-1.5" style={{ paddingLeft: `${depth * 18 + 14}px` }}>
            {hasChildren ? (
              isExpanded ? <ChevronDown className="h-4 w-4 text-muted-foreground" /> : <ChevronRight className="h-4 w-4 text-muted-foreground" />
            ) : (
              <span className="w-4" />
            )}
            <span className="font-mono text-muted-foreground/70 mr-2">{node.code}</span>
            <span>{node.name}</span>
            {node.drillDownUrl && (
              <Button
                size="xs"
                variant="ghost"
                className="h-5 px-1 text-[10px] text-muted-foreground hover:text-primary ml-2 gap-0.5"
                onClick={(e) => {
                  e.stopPropagation();
                  router.push(node.drillDownUrl!);
                }}
              >
                Drill-down <ExternalLink className="h-2.5 w-2.5" />
              </Button>
            )}
          </TableCell>
          <TableCell className={cn(
            "text-xs text-right font-bold py-3 pr-6 tabular-nums font-mono",
            node.type === "negative" ? "text-rose-500" : node.type === "positive" ? "text-emerald-500" : "text-foreground"
          )}>
            {formatBRL(node.amount * 100)}
          </TableCell>
        </TableRow>
        {hasChildren && isExpanded && node.children!.map(child => renderNodeRows(child, depth + 1))}
      </React.Fragment>
    );
  };

  return (
    <FinancialPageLayout isLoading={loading}>
      <FinancialHeader
        title="DRE Gerencial por Competência (Regime Econômico)"
        description="Demonstrativo contábil por fato gerador com apuração real de CPV/CMV e deduções."
        breadcrumbs={[
          { label: "Dashboard", href: "/dashboard" },
          { label: "Financeiro", href: "/financeiro" },
          { label: "DRE por Competência" }
        ]}
        pageKey="dre"
        actions={
          <div className="flex items-center gap-3">
            <div className="flex items-center space-x-2 bg-card/60 border border-border px-3 py-1.5 rounded-full">
              <Switch id="all-branches-dre" checked={includeAllBranches} onCheckedChange={setIncludeAllBranches} />
              <Label htmlFor="all-branches-dre" className="text-xs font-bold cursor-pointer flex items-center gap-1">
                <Building2 className="h-3.5 w-3.5 text-primary" /> Consolidar Filiais
              </Label>
            </div>
            <Select value={month} onValueChange={setMonth}>
              <SelectTrigger className="w-[120px] h-9 rounded-full text-xs font-semibold">
                <SelectValue placeholder="Mês" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="1">Janeiro</SelectItem>
                <SelectItem value="2">Fevereiro</SelectItem>
                <SelectItem value="3">Março</SelectItem>
                <SelectItem value="4">Abril</SelectItem>
                <SelectItem value="5">Maio</SelectItem>
                <SelectItem value="6">Junho</SelectItem>
                <SelectItem value="7">Julho</SelectItem>
                <SelectItem value="8">Agosto</SelectItem>
                <SelectItem value="9">Setembro</SelectItem>
                <SelectItem value="10">Outubro</SelectItem>
                <SelectItem value="11">Novembro</SelectItem>
                <SelectItem value="12">Dezembro</SelectItem>
              </SelectContent>
            </Select>
            <Select value={year} onValueChange={setYear}>
              <SelectTrigger className="w-[90px] h-9 rounded-full text-xs font-semibold">
                <SelectValue placeholder="Ano" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="2026">2026</SelectItem>
                <SelectItem value="2025">2025</SelectItem>
              </SelectContent>
            </Select>
            <Button variant="outline" size="sm" onClick={loadDre} className="h-9 w-9 rounded-full p-0 flex items-center justify-center">
              <RefreshCcw className="h-4 w-4" />
            </Button>
          </div>
        }
      />

      <FinancialKpiGrid kpis={kpis} />

      {/* Árvore Hierárquica DRE */}
      <div className="rounded-2xl border border-border bg-card overflow-hidden shadow-sm">
        <Table>
          <TableHeader className="bg-muted/50">
            <TableRow>
              <TableHead className="text-xs font-bold text-muted-foreground uppercase tracking-wider py-3 pl-6">Estrutura Contábil / Fato Gerador</TableHead>
              <TableHead className="text-xs font-bold text-muted-foreground uppercase tracking-wider py-3 text-right pr-6">Competência (R$)</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {statement.treeNodes.map(node => renderNodeRows(node))}
          </TableBody>
        </Table>
      </div>
    </FinancialPageLayout>
  );
}
