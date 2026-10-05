"use client";

import { useState, useMemo } from "react";
import { Search, RefreshCcw, Download, Inbox } from "lucide-react";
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
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Label } from "@/components/ui/label";

export default function EstoqueParadosPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [isNewModalOpen, setIsNewModalOpen] = useState(false);
  const [period, setPeriod] = useState("90");

  const { data: reportData, isLoading, refetch } = useQuery({
    queryKey: ["reports", "stock", "parados", period],
    queryFn: async () => {
      const end = new Date();
      const start = new Date();
      start.setDate(start.getDate() - parseInt(period));
      
      const res = await fetch(`/api/reports/stock?startDate=${start.toISOString()}&endDate=${end.toISOString()}`);
      if (!res.ok) throw new Error("Failed to fetch stock report");
      return res.json();
    }
  });

  const { items, kpis, totalCost } = useMemo(() => {
    const giroList = reportData?.giro || [];
    
    // Filtro por "parados" baseados no período escolhido (ex: 90 dias)
    const threshold = parseInt(period);
    const paradosList = giroList.filter((g: any) => (g.daysWithoutSale || 0) >= threshold && (g.currentStock || 0) > 0);

    const mappedItems = paradosList.map((g: any) => {
      const cost = g.cost || 0;
      const total = (g.currentStock || 0) * cost;
      return {
        id: g.productId,
        code: g.sku,
        product: g.productName,
        category: "Geral", 
        currentStock: g.currentStock,
        days: g.daysWithoutSale,
        lastSale: g.lastSaleDate ? new Date(g.lastSaleDate).toLocaleDateString("pt-BR") : "Nunca",
        cost: cost,
        totalCost: total
      };
    });

    const filteredItems = mappedItems.filter((i: any) => 
      !search || i.product.toLowerCase().includes(search.toLowerCase()) || (i.code && i.code.toLowerCase().includes(search.toLowerCase()))
    );

    const totalItemsCount = paradosList.length;
    const capitalImobilizado = mappedItems.reduce((acc: number, item: any) => acc + item.totalCost, 0);
    const maxDays = mappedItems.length > 0 ? Math.max(...mappedItems.map((i: any) => i.days)) : 0;

    const mappedKpis: KpiItem[] = [
      {
        id: "parados-itens",
        label: "Total de Itens Parados",
        value: totalItemsCount.toString(),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: `Sem movimentação > ${period} dias`
      },
      {
        id: "parados-capital",
        label: "Capital Imobilizado",
        value: new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(capitalImobilizado),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Custo dos produtos"
      },
      {
        id: "parados-tempo",
        label: "Maior Tempo Parado",
        value: `${maxDays} dias`,
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Item mais antigo"
      }
    ];

    return {
      items: filteredItems,
      kpis: mappedKpis,
      totalCost: capitalImobilizado
    };
  }, [reportData, search, period]);

  const handleRefresh = () => {
    refetch();
  };

  const totalItems = items.length;
  const paginatedItems = items.slice((page - 1) * 20, page * 20);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Produtos Parados"
          description="Identificação de produtos sem giro (dead stock) para facilitar promoções ou devoluções."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Produtos Parados" }
          ]}
          actions={
            <Button variant="outline" className="h-10" onClick={() => setIsNewModalOpen(true)}>
              <Download className="mr-2 h-4 w-4" />
              Ações de Escoamento
            </Button>
          }
        />
      }
      statusCard={
        <div className="space-y-4">
          <div className="rounded-xl border border-border/50 bg-card p-4 shadow-sm">
            <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
              <div className="relative max-w-md flex-1 flex gap-2">
                <div className="relative flex-1">
                  <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
                  <Input
                    placeholder="Buscar produto ou categoria..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                    className="pl-9 bg-white dark:bg-zinc-950 h-10"
                  />
                </div>
                <Select value={period} onValueChange={setPeriod}>
                  <SelectTrigger className="w-[180px] bg-white dark:bg-zinc-950 h-10">
                    <SelectValue placeholder="Parado há..." />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="90">Mais de 90 dias</SelectItem>
                    <SelectItem value="120">Mais de 120 dias</SelectItem>
                    <SelectItem value="180">Mais de 180 dias</SelectItem>
                    <SelectItem value="360">Mais de 360 dias</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" size="sm" className="h-10" onClick={handleRefresh} disabled={isLoading}>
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
            { key: "code", label: "Código", sortable: true, render: (row: any) => row.code || "-" },
            { key: "product", label: "Produto", sortable: true },
            { key: "category", label: "Categoria", sortable: true },
            { key: "currentStock", label: "Estoque Atual", sortable: true, render: (row: any) => `${row.currentStock} unid` },
            { key: "days", label: "Dias Parado", sortable: true, render: (row: any) => <Badge variant="secondary" className="bg-rose-500/10 text-rose-500 hover:bg-rose-500/20">{row.days} dias</Badge> },
            { key: "lastSale", label: "Última Venda" },
            { key: "totalCost", label: "Capital Preso", render: (row: any) => <span className="font-medium text-amber-600 dark:text-amber-400">{new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(row.totalCost)}</span> }
          ]}
          data={paginatedItems}
          emptyMessage={
            search
              ? "Nenhum resultado encontrado para a sua busca."
              : `Não há produtos parados há mais de ${period} dias.`
          }
          isLoading={isLoading}
          pageIndex={page}
          pageSize={20}
          totalCount={totalItems}
          onPaginationChange={setPage}
        />
      </div>

      {/* MODAL 16:9: Ações de Escoamento */}
      <Dialog open={isNewModalOpen} onOpenChange={setIsNewModalOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30 flex flex-row items-center justify-between">
            <DialogTitle className="text-xl">Planejar Escoamento (Liquidação / Promoção)</DialogTitle>
          </DialogHeader>
          <div className="flex-1 overflow-hidden flex flex-col relative">
            {isLoading && (
              <div className="absolute inset-0 z-10 flex items-center justify-center bg-background/50 backdrop-blur-sm">
                <RefreshCcw className="h-8 w-8 animate-spin text-primary" />
              </div>
            )}
            <div className="p-6 border-b shrink-0 bg-muted/10 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <div className="space-y-2">
                <Label>Nome da Campanha</Label>
                <Input placeholder="Ex: Queima de Estoque Inverno" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Desconto Padrão (%)</Label>
                <Input type="number" placeholder="20" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Início da Promoção</Label>
                <Input type="date" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Fim da Promoção</Label>
                <Input type="date" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
            </div>
            
            <div className="flex-1 overflow-auto p-6 bg-background">
              <div className="flex items-center justify-between mb-4">
                <h3 className="font-semibold text-lg text-foreground">Selecionar Itens Parados para a Campanha</h3>
                <span className="text-sm text-muted-foreground">{items.length} produtos elegíveis</span>
              </div>
              <div className="rounded-xl border bg-card h-[calc(100%-3rem)] flex flex-col overflow-hidden shadow-sm">
                <Table className="w-full text-sm relative">
                  <TableHeader className="bg-muted/40 border-b sticky top-0 z-10">
                    <TableRow>
                      <TableHead className="h-11 px-4 text-center font-semibold text-muted-foreground w-12">
                        <input type="checkbox" className="rounded border-input" defaultChecked />
                      </TableHead>
                      <TableHead className="h-11 px-4 text-left font-semibold text-muted-foreground">Produto / Código</TableHead>
                      <TableHead className="h-11 px-4 text-center font-semibold text-muted-foreground w-24">Dias Parado</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-24">Est. Atual</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Custo Unit.</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Preço Atual</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Preço Sugerido</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {items.length === 0 && !isLoading ? (
                       <TableRow>
                         <TableCell colSpan={7} className="h-48 text-center text-muted-foreground">
                           <div className="flex flex-col items-center justify-center">
                              <Inbox className="h-8 w-8 mb-2 opacity-40 text-muted-foreground" />
                              <p>Nenhum produto parado no período atual.</p>
                           </div>
                         </TableCell>
                       </TableRow>
                    ) : (
                      items.map((item: any) => {
                        const suggestedPrice = item.cost * 1.1; // ex: 10% markup just to clear
                        return (
                          <TableRow key={item.id}>
                            <TableCell className="text-center"><input type="checkbox" className="rounded border-input" defaultChecked /></TableCell>
                            <TableCell>
                              <div className="flex flex-col">
                                <span className="font-medium">{item.product}</span>
                                <span className="text-xs text-muted-foreground">{item.code || "S/N"}</span>
                              </div>
                            </TableCell>
                            <TableCell className="text-center text-rose-500 font-medium">{item.days}</TableCell>
                            <TableCell className="text-right">{item.currentStock}</TableCell>
                            <TableCell className="text-right text-muted-foreground">
                               {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.cost)}
                            </TableCell>
                            <TableCell className="text-right">
                               {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.cost * 2)} {/* Fake price for layout */}
                            </TableCell>
                            <TableCell className="text-right font-semibold text-emerald-600 dark:text-emerald-400 bg-emerald-500/5">
                               {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(suggestedPrice)}
                            </TableCell>
                          </TableRow>
                        );
                      })
                    )}
                  </TableBody>
                </Table>
              </div>
            </div>
            
            <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/10">
              <div>
                <span className="text-muted-foreground text-sm">Capital Potencial Liberado (Venda c/ Desconto)</span>
                <div className="text-2xl font-bold text-foreground mt-1">
                   {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(totalCost * 1.1)}
                </div>
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" className="h-10" onClick={() => setIsNewModalOpen(false)}>Cancelar</Button>
                <Button className="bg-orange-500 hover:bg-orange-600 h-10 text-white border-0 shadow-sm transition-all">Salvar Campanha de Preços</Button>
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}
