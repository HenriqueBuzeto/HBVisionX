"use client";

import { useState } from "react";
import { Plus, Search, RefreshCcw, Barcode, Inbox } from "lucide-react";
import { format } from "date-fns";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/ui/dialog";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";

export default function EstoqueConsignacaoPage() {
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState("");
  const [loading, setLoading] = useState(false);
  const [isNewModalOpen, setIsNewModalOpen] = useState(false);

  // Sem dados mock (nova regra). Se não houver backend, itens vazios.
  const items: any[] = [];
  const totalItems = items.length;

  const kpis: KpiItem[] = [
    {
      id: "consig-total",
      label: "Total Consignado",
      value: "0",
      trend: "neutral",
      comparisonLabel: "Na página atual",
      comparisonValue: "Total de itens"
    },
    {
      id: "consig-value",
      label: "Valor em Consignação",
      value: "R$ 0,00",
      trend: "neutral",
      comparisonLabel: "Na página atual",
      comparisonValue: "Soma financeira"
    },
    {
      id: "consig-pending",
      label: "Devoluções Pendentes",
      value: "0",
      trend: "down",
      comparisonLabel: "Na página atual",
      comparisonValue: "Vencidos"
    }
  ];

  const handleRefresh = () => {
    setLoading(true);
    setTimeout(() => setLoading(false), 800);
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Consignação"
          description="Controle de produtos em consignação de fornecedores e envios a clientes."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Estoque", href: "/estoque/geral" },
            { label: "Consignação" }
          ]}
          actions={
            <Button onClick={() => setIsNewModalOpen(true)}>
              <Plus className="mr-2 h-4 w-4" />
              Nova Consignação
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
                  placeholder="Buscar por fornecedor ou número..."
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  className="pl-9 bg-background/50"
                />
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" size="sm" onClick={handleRefresh} disabled={loading}>
                  <RefreshCcw className={`h-4 w-4 mr-2 ${loading ? "animate-spin" : ""}`} />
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
            { key: "document", label: "Documento / Nº", sortable: true },
            { key: "supplier", label: "Fornecedor / Cliente", sortable: true },
            { key: "date", label: "Data Ref.", sortable: true },
            { key: "itemsCount", label: "Qtd. Itens", sortable: true },
            { key: "totalValue", label: "Valor Total", sortable: true },
            { key: "status", label: "Status", sortable: true }
          ]}
          data={items}
          emptyMessage={
            search 
              ? "Nenhum resultado encontrado para a sua busca." 
              : "Não há registros de consignações no momento."
          }
          isLoading={loading}
          pageIndex={page}
          pageSize={20}
          totalCount={totalItems}
          onPaginationChange={setPage}
        />
      </div>

      {/* MODAL 16:9: Nova Consignação */}
      <Dialog open={isNewModalOpen} onOpenChange={setIsNewModalOpen}>
        <DialogContent className="sm:max-w-[95vw] lg:max-w-6xl w-[95vw] h-[85vh] flex flex-col p-0 overflow-hidden bg-background">
          <DialogHeader className="px-6 py-4 border-b shrink-0 bg-muted/30">
            <DialogTitle className="text-xl">Nova Consignação</DialogTitle>
          </DialogHeader>
          <div className="flex-1 overflow-hidden grid grid-cols-1 lg:grid-cols-3">
            {/* Coluna Esquerda: Dados Gerais */}
            <div className="border-r border-border p-6 overflow-y-auto bg-muted/10 space-y-6">
              <h3 className="font-semibold text-lg text-foreground mb-4">Dados Gerais</h3>
              <div className="space-y-2">
                <Label>Tipo de Consignação</Label>
                <Select defaultValue="entrada">
                  <SelectTrigger className="bg-white dark:bg-zinc-950">
                    <SelectValue placeholder="Selecione o tipo" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="entrada">Entrada (Fornecedor me deixou itens)</SelectItem>
                    <SelectItem value="saida">Saída (Deixei itens com o Cliente)</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="space-y-2">
                <Label>Fornecedor / Cliente</Label>
                <Input placeholder="Buscar por nome ou CPF/CNPJ..." className="bg-white dark:bg-zinc-950" />
              </div>
              <div className="space-y-2">
                <Label>Nº Documento / Referência</Label>
                <Input placeholder="Ex: NF 12345, Controle 001" className="bg-white dark:bg-zinc-950" />
              </div>
              <div className="space-y-2">
                <Label>Data de Retorno Previsto</Label>
                <Input type="date" className="bg-white dark:bg-zinc-950" />
              </div>
              <div className="space-y-2">
                <Label>Observações</Label>
                <textarea 
                  className="flex min-h-[100px] w-full rounded-md border border-input bg-white dark:bg-zinc-950 px-3 py-2 text-sm shadow-sm placeholder:text-muted-foreground focus-visible:outline-none focus-visible:ring-1 focus-visible:ring-ring disabled:cursor-not-allowed disabled:opacity-50 resize-none" 
                  placeholder="Detalhes adicionais..."
                />
              </div>
            </div>

            {/* Coluna Direita: Seleção de Itens (Ocupa 2/3) */}
            <div className="lg:col-span-2 flex flex-col h-full bg-background">
              <div className="p-6 border-b shrink-0">
                <h3 className="font-semibold text-lg text-foreground mb-4">Itens Consignados</h3>
                <div className="flex gap-2">
                  <div className="relative flex-1">
                    <Barcode className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                    <Input placeholder="Bipar código de barras (SKU) ou buscar produto..." className="pl-9 h-11 bg-white dark:bg-zinc-950" />
                  </div>
                  <Button className="h-11 px-6 bg-orange-500 hover:bg-orange-600 text-white border-0 shadow-sm">
                    <Search className="w-4 h-4 mr-2" />
                    Buscar
                  </Button>
                </div>
              </div>
              <div className="flex-1 overflow-auto p-6">
                <div className="rounded-xl border bg-card flex flex-col overflow-hidden shadow-sm h-full">
                  <Table className="w-full text-sm">
                    <TableHeader className="bg-muted/40 border-b sticky top-0 z-10">
                      <TableRow>
                        <TableHead className="h-11 px-4 text-left font-semibold text-muted-foreground w-16">Item</TableHead>
                        <TableHead className="h-11 px-4 text-left font-semibold text-muted-foreground">Produto / Código</TableHead>
                        <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-24">Qtd</TableHead>
                        <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Valor Unit.</TableHead>
                        <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Subtotal</TableHead>
                        <TableHead className="h-11 px-4 text-right font-semibold text-muted-foreground w-16"></TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      <TableRow>
                        <TableCell colSpan={6} className="h-48 text-center text-muted-foreground">
                          <div className="flex flex-col items-center justify-center">
                             <Inbox className="h-8 w-8 mb-2 opacity-40 text-muted-foreground" />
                             <p>Nenhum produto adicionado à consignação.</p>
                          </div>
                        </TableCell>
                      </TableRow>
                    </TableBody>
                  </Table>
                </div>
              </div>
              <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/10">
                <div>
                  <span className="text-muted-foreground text-sm">Resumo</span>
                  <div className="text-2xl font-bold text-foreground mt-1">R$ 0,00</div>
                  <div className="text-xs text-muted-foreground">0 itens no total</div>
                </div>
                <div className="flex items-center gap-2">
                  <Button variant="outline" onClick={() => setIsNewModalOpen(false)}>Cancelar</Button>
                  <Button>Salvar Consignação</Button>
                </div>
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}
