"use client";

import { useState, useMemo } from "react";
import { Search, RefreshCcw, TrendingUp } from "lucide-react";
import { useQuery } from "@tanstack/react-query";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";

export default function EstoqueGiroPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [isNewModalOpen, setIsNewModalOpen] = useState(false);
  const [period, setPeriod] = useState("30");

  const { data: reportData, isLoading, refetch } = useQuery({
    queryKey: ["reports", "stock", period],
    queryFn: async () => {
      const end = new Date();
      const start = new Date();
      start.setDate(start.getDate() - parseInt(period));
      
      const res = await fetch(`/api/reports/stock?startDate=${start.toISOString()}&endDate=${end.toISOString()}`);
      if (!res.ok) throw new Error("Failed to fetch stock report");
      return res.json();
    }
  });

  const handleRefresh = () => {
    refetch();
  };

  const { items, top5Cobertura, kpis, statsABC, custoC, velocidadeGeral } = useMemo(() => {
    const giroList = reportData?.giro || [];
    const abcList = reportData?.abc || [];

    // Tabela Items
    const mappedItems = giroList.map((g: any) => {
      const abcInfo = abcList.find((a: any) => a.productId === g.productId);
      return {
        id: g.productId,
        product: g.productName,
        sales: g.quantitySold,
        currentStock: g.currentStock,
        coverage: g.daysWithoutSale || 0,
        turnoverRate: g.quantitySold > 0 ? (g.quantitySold / parseInt(period)).toFixed(2) + " unid/dia" : "0",
        curve: abcInfo ? `Curva ${abcInfo.classCategory}` : "N/A"
      };
    });

    const filteredItems = mappedItems.filter((i: any) => 
      !search || i.product.toLowerCase().includes(search.toLowerCase())
    );

    // Kpis
    const curvaA = abcList.filter((a: any) => a.classCategory === "A").length;
    const curvaC = abcList.filter((a: any) => a.classCategory === "C").length;
    
    const avgGiro = giroList.length > 0 
      ? Math.round(giroList.reduce((acc: number, g: any) => acc + (g.daysWithoutSale || 0), 0) / giroList.length)
      : 0;

    const mappedKpis: KpiItem[] = [
      {
        id: "giro-medio",
        label: "Giro Médio (Dias sem venda)",
        value: avgGiro.toString(),
        trend: "neutral",
        comparisonLabel: "Geral",
        comparisonValue: "Ciclo de renovação"
      },
      {
        id: "giro-alto",
        label: "Produtos de Alto Giro",
        value: curvaA.toString(),
        trend: "up",
        comparisonLabel: "Na página atual",
        comparisonValue: "Curva A"
      },
      {
        id: "giro-baixo",
        label: "Produtos de Baixo Giro",
        value: curvaC.toString(),
        trend: "down",
        comparisonLabel: "Na página atual",
        comparisonValue: "Curva C"
      }
    ];

    // Curva ABC Donut
    const totalRevA = abcList.filter((a: any) => a.classCategory === "A").reduce((acc: number, a: any) => acc + (a.percentage || 0), 0);
    const curvaB = abcList.filter((a: any) => a.classCategory === "B").length;
    const totalItemsCount = abcList.length;

    const pctA = totalItemsCount > 0 ? Math.round((curvaA / totalItemsCount) * 100) : 0;
    const pctB = totalItemsCount > 0 ? Math.round((curvaB / totalItemsCount) * 100) : 0;
    const pctC = totalItemsCount > 0 ? Math.round((curvaC / totalItemsCount) * 100) : 0;

    // Top 5 Maior Cobertura
    const sortedGiro = [...giroList].sort((a: any, b: any) => (b.daysWithoutSale || 0) - (a.daysWithoutSale || 0));
    const top5 = sortedGiro.slice(0, 5);
    const maxDias = top5.length > 0 && top5[0].daysWithoutSale > 0 ? top5[0].daysWithoutSale : 1;

    // Custo Curva C
    const costC = abcList.filter((a: any) => a.classCategory === "C").reduce((acc: number, a: any) => acc + ((a.currentStock || 0) * (a.cost || 0)), 0);

    // Velocidade Geral
    let vel = "Normal";
    if (avgGiro > 90) vel = "Lenta";
    else if (avgGiro < 30) vel = "Alta";

    return {
      items: filteredItems,
      top5Cobertura: top5.map((item: any) => ({
        name: item.productName,
        days: item.daysWithoutSale || 0,
        pct: Math.min(100, Math.max(0, ((item.daysWithoutSale || 0) / maxDias) * 100)) + "%"
      })),
      kpis: mappedKpis,
      statsABC: { pctA, pctB, pctC, revA: Math.round(totalRevA) },
      custoC: costC,
      velocidadeGeral: vel
    };
  }, [reportData, period, search]);

  const totalItems = items.length;
  // Paginacao simples no cliente
  const paginatedItems = items.slice((page - 1) * 20, page * 20);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Giro de Estoque"
          description="Análise de velocidade de venda, cobertura de estoque e classificação curva ABC."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Giro de Estoque" }
          ]}
          actions={
            <Button variant="outline" onClick={() => setIsNewModalOpen(true)}>
              <TrendingUp className="mr-2 h-4 w-4" />
              Ver Gráficos
            </Button>
          }
        />
      }
      statusCard={
        <div className="space-y-4">
          <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <div className="relative max-w-md flex-1">
                <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                <Input
                  placeholder="Buscar produto, marca ou categoria..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-9 bg-background/50"
                />
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" size="sm" onClick={handleRefresh} disabled={isLoading}>
                  <RefreshCcw className={`h-4 w-4 mr-2 ${isLoading ? "animate-spin" : ""}`} />
                  Atualizar
                </Button>
              </div>
            </div>
          </div>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
            {kpis.map((kpi) => (
              <KpiCard key={kpi.id} item={kpi} />
            ))}
          </div>
        </div>
      }
    >
      <div className="min-h-[400px]">
        <RegistryListTable
          rowKey={(row: any) => row.id}
          columns={[
            { key: "product", label: "Produto", sortable: true },
            { key: "sales", label: "Vendas (últimos " + period + "d)", sortable: true },
            { key: "currentStock", label: "Estoque Atual", sortable: true },
            { key: "coverage", label: "Cobertura (Dias)", sortable: true },
            { key: "turnoverRate", label: "Índice de Giro" },
            { 
              key: "curve", 
              label: "Classificação (ABC)",
              render: (row: any) => (
                <span className={`px-2 py-1 rounded-full text-xs font-medium ${
                  row.curve === "Curva A" ? "bg-primary/10 text-primary" :
                  row.curve === "Curva B" ? "bg-amber-500/10 text-amber-500" :
                  row.curve === "Curva C" ? "bg-rose-500/10 text-rose-500" :
                  "bg-muted text-muted-foreground"
                }`}>
                  {row.curve}
                </span>
              )
            }
          ]}
          data={paginatedItems}
          emptyMessage={
            search
              ? "Nenhum resultado encontrado para a sua busca."
              : "Não há dados de movimentação recentes suficientes para calcular o giro."
          }
          isLoading={isLoading}
          pageIndex={page}
          pageSize={20}
          totalCount={totalItems}
          onPaginationChange={setPage}
        />
      </div>

      {/* MODAL 16:9: Dashboard de Giro e Curva ABC */}
      <Dialog open={isNewModalOpen} onOpenChange={setIsNewModalOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30 flex flex-row items-center justify-between">
            <DialogTitle className="text-xl">Dashboard de Giro & Curva ABC</DialogTitle>
            <div className="flex items-center gap-2 pr-8">
              <Select value={period} onValueChange={setPeriod}>
                <SelectTrigger className="w-32 bg-white dark:bg-zinc-950 h-10">
                  <SelectValue placeholder="Período" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="30">Últimos 30 dias</SelectItem>
                  <SelectItem value="90">Últimos 90 dias</SelectItem>
                  <SelectItem value="365">Último ano</SelectItem>
                </SelectContent>
              </Select>
            </div>
          </DialogHeader>
          <div className="flex-1 overflow-auto p-6 bg-muted/5 relative">
            {isLoading && (
              <div className="absolute inset-0 z-10 flex items-center justify-center bg-background/50 backdrop-blur-sm">
                <RefreshCcw className="h-8 w-8 animate-spin text-primary" />
              </div>
            )}
            <div className="grid grid-cols-1 lg:grid-cols-2 xl:grid-cols-3 gap-6 h-full">
              {/* Painel Curva ABC (Esquerda) */}
              <div className="xl:col-span-1 border rounded-xl bg-card p-6 shadow-sm flex flex-col">
                <h3 className="font-semibold text-lg text-foreground mb-4">Distribuição Curva ABC</h3>
                <div className="flex-1 flex flex-col items-center justify-center gap-8">
                  {/* Real Donut Chart */}
                  <div className="relative w-48 h-48 rounded-full border-[16px] border-primary flex items-center justify-center">
                    <div className="absolute inset-[-16px] rounded-full border-[16px] border-l-transparent border-b-transparent border-amber-500 rotate-45 opacity-80" />
                    <div className="absolute inset-[-16px] rounded-full border-[16px] border-l-transparent border-t-transparent border-r-transparent border-rose-500 -rotate-45 opacity-80" />
                    <div className="text-center">
                      <div className="text-3xl font-bold text-foreground">{statsABC.revA}%</div>
                      <div className="text-sm text-muted-foreground">da Receita</div>
                    </div>
                  </div>
                  
                  <div className="w-full space-y-3">
                    <div className="flex items-center justify-between p-3 rounded-lg bg-primary/10 border border-primary/20">
                      <div className="flex items-center gap-2">
                        <div className="w-3 h-3 rounded-full bg-primary" />
                        <span className="font-medium text-primary">Curva A</span>
                      </div>
                      <span className="text-sm">{statsABC.pctA}% dos itens (Alto giro)</span>
                    </div>
                    <div className="flex items-center justify-between p-3 rounded-lg bg-amber-500/10 border border-amber-500/20">
                      <div className="flex items-center gap-2">
                        <div className="w-3 h-3 rounded-full bg-amber-500" />
                        <span className="font-medium text-amber-500">Curva B</span>
                      </div>
                      <span className="text-sm">{statsABC.pctB}% dos itens (Giro médio)</span>
                    </div>
                    <div className="flex items-center justify-between p-3 rounded-lg bg-rose-500/10 border border-rose-500/20">
                      <div className="flex items-center gap-2">
                        <div className="w-3 h-3 rounded-full bg-rose-500" />
                        <span className="font-medium text-rose-500">Curva C</span>
                      </div>
                      <span className="text-sm">{statsABC.pctC}% dos itens (Baixo giro)</span>
                    </div>
                  </div>
                </div>
              </div>

              {/* Painéis Direita: Top Produtos */}
              <div className="xl:col-span-2 flex flex-col gap-6">
                <div className="border rounded-xl bg-card p-6 shadow-sm flex-1">
                  <h3 className="font-semibold text-lg text-foreground mb-4">Top 5 - Maior Cobertura (Dias para zerar)</h3>
                  <div className="space-y-4 mt-8">
                    {top5Cobertura.length === 0 && !isLoading && (
                      <p className="text-muted-foreground text-center py-4">Sem dados suficientes para o período.</p>
                    )}
                    {top5Cobertura.map((item, i) => (
                      <div key={i} className="flex flex-col gap-1">
                        <div className="flex justify-between text-sm">
                          <span className="font-medium">{item.name}</span>
                          <span className="text-muted-foreground">{item.days} dias</span>
                        </div>
                        <div className="h-2 w-full bg-muted rounded-full overflow-hidden">
                          <div className="h-full bg-primary rounded-full transition-all" style={{ width: item.pct }} />
                        </div>
                      </div>
                    ))}
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-6 h-32 shrink-0">
                  <div className="border rounded-xl bg-primary/5 p-4 flex flex-col justify-center items-center text-center shadow-sm">
                    <span className="text-sm font-medium text-muted-foreground mb-1">Custo Total Curva C</span>
                    <span className="text-2xl font-bold text-rose-500">
                      {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(custoC)}
                    </span>
                  </div>
                  <div className="border rounded-xl bg-primary/5 p-4 flex flex-col justify-center items-center text-center shadow-sm">
                    <span className="text-sm font-medium text-muted-foreground mb-1">Velocidade Geral de Vendas</span>
                    <span className={`text-2xl font-bold ${velocidadeGeral === 'Lenta' ? 'text-amber-500' : velocidadeGeral === 'Alta' ? 'text-emerald-500' : 'text-primary'}`}>
                      {velocidadeGeral}
                    </span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}
