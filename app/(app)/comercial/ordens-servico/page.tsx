"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import {
  Eye,
  FileText,
  Search,
  Filter,
  RefreshCw,
  Clock,
  CheckCircle2,
  AlertCircle,
  ShoppingBag,
  Printer
} from "lucide-react";
import Link from "next/link";
import type { OpticalServiceOrderDetail, OpticalServiceOrderSummary } from "@/features/optical-service-orders/types";

function formatCurrency(val: number) {
  return val.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function formatDate(dateStr?: string | null) {
  if (!dateStr) return "—";
  return new Date(dateStr).toLocaleDateString("pt-BR");
}

function getStatusBadge(status: string) {
  switch (status) {
    case "DRAFT":
      return <Badge variant="outline" className="bg-zinc-100 text-zinc-700 dark:bg-zinc-800 dark:text-zinc-300">Rascunho</Badge>;
    case "AWAITING_FRAME":
      return <Badge variant="outline" className="bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300">Aguardando Armação</Badge>;
    case "READY_FOR_LAB":
      return <Badge variant="outline" className="bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-300">Aguardando Lab</Badge>;
    case "SENT_TO_LAB":
    case "IN_PRODUCTION":
      return <Badge variant="outline" className="bg-purple-100 text-purple-800 dark:bg-purple-950 dark:text-purple-300">Em Produção</Badge>;
    case "RECEIVED_FROM_LAB":
    case "IN_INSPECTION":
      return <Badge variant="outline" className="bg-indigo-100 text-indigo-800 dark:bg-indigo-950 dark:text-indigo-300">Em Inspeção</Badge>;
    case "READY_FOR_DELIVERY":
      return <Badge variant="outline" className="bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300">Pronta p/ Retirada</Badge>;
    case "DELIVERED":
      return <Badge variant="outline" className="bg-green-100 text-green-800 dark:bg-green-950 dark:text-green-300">Entregue</Badge>;
    case "ON_HOLD":
    case "REMAKE":
      return <Badge variant="outline" className="bg-red-100 text-red-800 dark:bg-red-950 dark:text-red-300">Retrabalho / Issue</Badge>;
    default:
      return <Badge variant="outline">{status}</Badge>;
  }
}

function getFinancialStatusBadge(saleId?: string | null) {
  if (saleId) {
    return <Badge className="bg-emerald-600 text-white">FATURADA</Badge>;
  }
  return <Badge variant="secondary" className="bg-amber-500/15 text-amber-700 dark:text-amber-300">NÃO FATURADA</Badge>;
}

export default function OpticalServiceOrdersPage() {
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("ALL");

  const branchId = "00000000-0000-0000-0000-000000000000";

  const { data: summary, refetch: refetchSummary } = useQuery<OpticalServiceOrderSummary>({
    queryKey: ["optical-os-summary", branchId],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderSummary>(`/api/v1/branches/${branchId}/optical-service-orders/summary`);
    }
  });

  const { data: orders = [], isLoading, refetch: refetchOrders } = useQuery<OpticalServiceOrderDetail[]>({
    queryKey: ["optical-os-list", branchId, search, statusFilter],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail[]>(`/api/v1/branches/${branchId}/optical-service-orders`, {
        query: {
          search: search || undefined,
          status: statusFilter !== "ALL" ? statusFilter : undefined,
          pageSize: "50"
        }
      });
    }
  });

  return (
    <div className="space-y-6 p-8 pt-6">
      {/* Page Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-foreground">Ordens de Serviço</h1>
          <p className="text-sm text-muted-foreground">Central operacional de acompanhamento do atendimento à entrega.</p>
        </div>
        <div className="flex items-center gap-2">
          <Button variant="outline" size="sm" onClick={() => { void refetchSummary(); void refetchOrders(); }}>
            <RefreshCw className="mr-2 h-4 w-4" /> Atualizar
          </Button>
          <Link href="/pdv/balcao" target="_blank">
            <Button size="sm" className="bg-amber-600 text-white hover:bg-amber-700">
              <FileText className="mr-2 h-4 w-4" /> Novo Atendimento (Balcão)
            </Button>
          </Link>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-2 gap-4 md:grid-cols-4 lg:grid-cols-7">
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Abertas</p>
          <p className="mt-2 text-2xl font-bold">{summary?.totalOpen ?? 0}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Aguard. Lab</p>
          <p className="mt-2 text-2xl font-bold text-amber-600">{summary?.readyForLab ?? 0}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Em Produção</p>
          <p className="mt-2 text-2xl font-bold text-purple-600">{(summary?.sentToLab ?? 0) + (summary?.inProduction ?? 0)}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Prontas Retirada</p>
          <p className="mt-2 text-2xl font-bold text-emerald-600">{summary?.readyForDelivery ?? 0}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm border-red-500/30 bg-red-500/5">
          <p className="text-xs font-medium text-red-600">Atrasadas</p>
          <p className="mt-2 text-2xl font-bold text-red-600">{summary?.overdue ?? 0}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Entregues</p>
          <p className="mt-2 text-2xl font-bold text-green-600">{summary?.delivered ?? 0}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Canceladas</p>
          <p className="mt-2 text-2xl font-bold text-zinc-500">{summary?.canceled ?? 0}</p>
        </Card>
      </div>

      {/* Filter Toolbar */}
      <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div className="relative flex-1">
            <Search className="absolute left-3 top-3 h-4 w-4 text-muted-foreground" />
            <Input
              placeholder="Buscar por OS #, Cliente, CPF, Telefone ou Vendedor..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="pl-9 bg-background/50"
            />
          </div>
          <div className="flex items-center gap-2">
            <Filter className="h-4 w-4 text-muted-foreground" />
            <select
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              className="h-10 rounded-md border border-input bg-background/50 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
            >
              <option value="ALL">Todos os Status</option>
              <option value="DRAFT">Rascunho</option>
              <option value="AWAITING_FRAME">Aguardando Armação</option>
              <option value="READY_FOR_LAB">Aguardando Envio Lab</option>
              <option value="IN_PRODUCTION">Em Produção</option>
              <option value="READY_FOR_DELIVERY">Pronta para Retirada</option>
              <option value="DELIVERED">Entregue</option>
            </select>
          </div>
        </div>
      </Card>

      {/* Orders Density Table */}
      <Card className="border-border/60 bg-card/60 backdrop-blur-sm overflow-hidden">
        <Table>
          <TableHeader className="bg-muted/40">
            <TableRow>
              <TableHead className="w-[110px]">OS Número</TableHead>
              <TableHead>Cliente</TableHead>
              <TableHead>Vendedor</TableHead>
              <TableHead>Previsão</TableHead>
              <TableHead>Status Operacional</TableHead>
              <TableHead>Situação Financeira</TableHead>
              <TableHead className="text-right">Valor Líquido</TableHead>
              <TableHead className="text-right">Ações</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell colSpan={8} className="h-32 text-center text-muted-foreground">
                  Carregando Ordens de Serviço...
                </TableCell>
              </TableRow>
            ) : orders.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} className="h-32 text-center text-muted-foreground">
                  Nenhuma Ordem de Serviço encontrada.
                </TableCell>
              </TableRow>
            ) : (
              orders.map((os) => (
                <TableRow key={os.id} className="hover:bg-muted/30 transition-colors">
                  <TableCell className="font-mono font-bold text-foreground">
                    #{os.orderNumber}
                  </TableCell>
                  <TableCell>
                    <div className="font-medium text-foreground">{os.customer.name}</div>
                    <div className="text-xs text-muted-foreground">{os.customer.document || "Sem CPF"}</div>
                  </TableCell>
                  <TableCell className="text-muted-foreground">{os.seller.name}</TableCell>
                  <TableCell>
                    <div className="flex items-center gap-1.5 text-sm">
                      <Clock className="h-3.5 w-3.5 text-muted-foreground" />
                      <span className={os.isOverdue ? "font-bold text-red-600" : ""}>
                        {formatDate(os.prescription?.prescriptionDate)}
                      </span>
                    </div>
                  </TableCell>
                  <TableCell>{getStatusBadge(os.status)}</TableCell>
                  <TableCell>{getFinancialStatusBadge(os.saleId)}</TableCell>
                  <TableCell className="text-right font-semibold font-mono text-foreground">
                    {formatCurrency(os.netAmount ?? 0)}
                  </TableCell>
                  <TableCell className="text-right">
                    <div className="flex items-center justify-end gap-1">
                      <Link href={`/comercial/ordens-servico/${os.id}`}>
                        <Button variant="ghost" size="icon" title="Abrir Workspace da OS">
                          <Eye className="h-4 w-4" />
                        </Button>
                      </Link>
                      <Link href={`/api/v1/branches/${branchId}/optical-service-orders/${os.id}/pdf/technical`} target="_blank">
                        <Button variant="ghost" size="icon" title="Imprimir OS Técnica">
                          <Printer className="h-4 w-4" />
                        </Button>
                      </Link>
                    </div>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </Card>
    </div>
  );
}
