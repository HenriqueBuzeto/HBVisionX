"use client";

import { useState, useMemo } from "react";
import { Search, RefreshCcw, ShoppingCart, Inbox } from "lucide-react";
import { useQuery } from "@tanstack/react-query";
import { format } from "date-fns";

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
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";

export default function EstoqueMinimoPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [isNewModalOpen, setIsNewModalOpen] = useState(false);

  // Fetch from Reports API which contains criticalList
  const { data: reportData, isLoading, refetch } = useQuery({
    queryKey: ["reports", "stock", "critical"],
    queryFn: async () => {
      const res = await fetch(`/api/reports/stock`);
      if (!res.ok) throw new Error("Failed to fetch stock report");
      return res.json();
    }
  });

  const { items, kpis, totalCost } = useMemo(() => {
    const criticalList = reportData?.critical || [];

    // Map criticalList to table items
    const mappedItems = criticalList.map((c: any) => {
      const gap = (c.minimumStock || 0) - (c.currentStock || 0);
      const cost = c.cost || 0;
      return {
        id: c.productId,
        code: c.sku,
        product: c.productName,
        category: "Geral", // If we had category in criticalList, we'd use it
        currentStock: c.currentStock,
        minStock: c.minimumStock,
        gap: gap > 0 ? gap : 0,
        suggestion: gap > 0 ? gap : 0,
        cost: cost,
        totalCost: gap > 0 ? gap * cost : 0
      };
    });

    const filteredItems = mappedItems.filter((i: any) => 
      !search || i.product.toLowerCase().includes(search.toLowerCase()) || (i.code && i.code.toLowerCase().includes(search.toLowerCase()))
    );

    // Kpis
    const zeroStock = criticalList.filter((c: any) => c.currentStock === 0).length;
    const belowMin = criticalList.length;
    const capitalNeeded = mappedItems.reduce((acc: number, item: any) => acc + item.totalCost, 0);

    const mappedKpis: KpiItem[] = [
      {
        id: "min-items",
        label: "Abaixo do Mínimo",
        value: belowMin.toString(),
        trend: "up",
        comparisonLabel: "Na página atual",
        comparisonValue: "Produtos críticos"
      },
      {
        id: "min-urgent",
        label: "Reposições Urgentes",
        value: zeroStock.toString(),
        trend: "up",
        comparisonLabel: "Na página atual",
        comparisonValue: "Estoque zerado"
      },
      {
        id: "min-capital",
        label: "Capital Necessário",
        value: new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(capitalNeeded),
        trend: "neutral",
        comparisonLabel: "Na página atual",
        comparisonValue: "Para repor estoque de segurança"
      }
    ];

    return {
      items: filteredItems,
      kpis: mappedKpis,
      totalCost: capitalNeeded
    };
  }, [reportData, search]);

  const handleRefresh = () => {
    refetch();
  };

  const totalItems = items.length;
  const paginatedItems = items.slice((page - 1) * 20, page * 20);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Estoque Mínimo"
          description="Gestão de produtos que atingiram ou estão abaixo do estoque de segurança."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Estoque Mínimo" }
          ]}
          actions={
            <Button className="bg-orange-500 hover:bg-orange-600 h-10 text-white border-0 shadow-sm transition-all" onClick={() => setIsNewModalOpen(true)}>
              <ShoppingCart className="mr-2 h-4 w-4" />
              Gerar Pedido de Compra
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
                  placeholder="Buscar por código ou produto..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-9 bg-white dark:bg-zinc-950 h-10"
                />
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
            { 
              key: "code", 
              label: "Código", 
              sortable: true,
              render: (row: any) => <span className="font-medium">{row.code || "-"}</span>
            },
            { key: "product", label: "Produto", sortable: true },
            { 
              key: "category", 
              label: "Categoria", 
              sortable: true,
              render: (row: any) => <span className="text-muted-foreground">{row.category}</span>
            },
            { 
              key: "currentStock", 
              label: "Estoque Atual", 
              sortable: true,
              render: (row: any) => (
                row.currentStock === 0 ? (
                  <Badge variant="destructive" className="bg-red-500/10 text-red-500 border-red-500/20 hover:bg-red-500/20">0 unid</Badge>
                ) : (
                  <span className="text-amber-500 font-medium">{row.currentStock} unid</span>
                )
              )
            },
            { 
              key: "minStock", 
              label: "Estoque Mín.", 
              sortable: true,
              render: (row: any) => `${row.minStock} unid`
            },
            { 
              key: "gap", 
              label: "Defasagem",
              render: (row: any) => <span className="text-rose-500 font-medium">-{row.gap} unid</span>
            },
            { 
              key: "suggestion", 
              label: "Sugestão Compra",
              render: (row: any) => <span className="font-semibold text-emerald-600 dark:text-emerald-400">+{row.suggestion} unid</span>
            }
          ]}
          data={paginatedItems}
          emptyMessage={
            search
              ? "Nenhum resultado encontrado para a sua busca."
              : "Não há produtos abaixo do estoque mínimo atualmente."
          }
          isLoading={isLoading}
          pageIndex={page}
          pageSize={20}
          totalCount={totalItems}
          onPaginationChange={setPage}
        />
      </div>

      {/* MODAL 16:9: Gerar Pedido de Compra */}
      <Dialog open={isNewModalOpen} onOpenChange={setIsNewModalOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30">
            <DialogTitle className="text-xl">Gerar Pedido de Compra (Sugestões)</DialogTitle>
          </DialogHeader>
          <div className="flex-1 overflow-hidden flex flex-col relative">
            {isLoading && (
              <div className="absolute inset-0 z-10 flex items-center justify-center bg-background/50 backdrop-blur-sm">
                <RefreshCcw className="h-8 w-8 animate-spin text-primary" />
              </div>
            )}
            <div className="p-6 border-b shrink-0 bg-muted/10 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
              <div className="space-y-2">
                <Label>Fornecedor Destino</Label>
                <Input placeholder="Buscar fornecedor..." className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Previsão de Entrega</Label>
                <Input type="date" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Condição de Pagamento</Label>
                <Input placeholder="Ex: 30/60/90 dias" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
              <div className="space-y-2">
                <Label>Desconto Esperado (%)</Label>
                <Input type="number" placeholder="0" className="bg-white dark:bg-zinc-950 h-10" />
              </div>
            </div>
            
            <div className="flex-1 overflow-auto p-6 bg-background">
              <h3 className="font-semibold text-lg text-foreground mb-4">Itens Sugeridos para Reposição</h3>
              <div className="rounded-xl border bg-card h-[calc(100%-2rem)] flex flex-col overflow-hidden shadow-sm">
                <Table className="w-full text-sm relative">
                  <TableHeader className="bg-muted/40 border-b sticky top-0 z-10">
                    <TableRow>
                      <TableHead className="h-11 px-4 text-center font-semibold text-muted-foreground w-12">
                        <input type="checkbox" className="rounded border-input" defaultChecked />
                      </TableHead>
                      <TableHead className="h-11 px-4 text-left font-semibold text-muted-foreground">Produto / Código</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-24">Est. Atual</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-24">Est. Mínimo</TableHead>
                      <TableHead className="h-11 px-4 text-center font-semibold text-muted-foreground w-32">Sugestão (Comprar)</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Custo Unit. (Est)</TableHead>
                      <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Subtotal</TableHead>
                    </TableRow>
                  </TableHeader>
                  <TableBody>
                    {items.length === 0 && !isLoading ? (
                      <TableRow>
                        <TableCell colSpan={7} className="h-48 text-center text-muted-foreground">
                          <div className="flex flex-col items-center justify-center">
                             <Inbox className="h-8 w-8 mb-2 opacity-40 text-muted-foreground" />
                             <p>Nenhum produto abaixo do mínimo.</p>
                          </div>
                        </TableCell>
                      </TableRow>
                    ) : (
                      items.map((item: any) => (
                        <TableRow key={item.id}>
                          <TableCell className="text-center"><input type="checkbox" className="rounded border-input" defaultChecked /></TableCell>
                          <TableCell>
                            <div className="flex flex-col">
                              <span className="font-medium">{item.product}</span>
                              <span className="text-xs text-muted-foreground">{item.code || "S/N"}</span>
                            </div>
                          </TableCell>
                          <TableCell className="text-right text-rose-500 font-medium">{item.currentStock}</TableCell>
                          <TableCell className="text-right text-muted-foreground">{item.minStock}</TableCell>
                          <TableCell className="text-center font-semibold text-emerald-600 dark:text-emerald-400">+{item.suggestion}</TableCell>
                          <TableCell className="text-right">{new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.cost)}</TableCell>
                          <TableCell className="text-right font-medium">{new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(item.totalCost)}</TableCell>
                        </TableRow>
                      ))
                    )}
                  </TableBody>
                </Table>
              </div>
            </div>
            
            <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/10">
              <div>
                <span className="text-muted-foreground text-sm">Total Estimado do Pedido</span>
                <div className="text-2xl font-bold text-foreground mt-1">
                  {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(totalCost)}
                </div>
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" className="h-10" onClick={() => setIsNewModalOpen(false)}>Cancelar</Button>
                <Button className="bg-orange-500 hover:bg-orange-600 h-10 text-white border-0 shadow-sm transition-all">Emitir Pedido de Compra</Button>
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}
