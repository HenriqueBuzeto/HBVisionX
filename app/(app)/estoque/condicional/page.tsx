"use client";

import { useState, useMemo } from "react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import { toast } from "sonner";
import {
  FileText,
  Search,
  RefreshCcw,
  Plus,
  Send,
  ArrowDownLeft,
  ShoppingBag,
  Eye,
  AlertCircle,
  Clock,
  CheckCircle2,
  XCircle,
  Ban
} from "lucide-react";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryListTable } from "@/components/registry/RegistryListTable";
import { RegistryListColumn, RegistryListAction } from "@/components/registry/registryTypes";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";

import {
  useOpticalConditionals,
  useOpticalConditionalDetail,
  OpticalConditionalSummary,
  OpticalConditionalDetail
} from "@/hooks/useOpticalConditionals";
import { usePermissions } from "@/hooks/usePermissions";

import { ConditionalCreateWizard } from "./_components/ConditionalCreateWizard";
import { ConditionalDetailDrawer } from "./_components/ConditionalDetailDrawer";
import { DispatchModal } from "./_components/DispatchModal";
import { ReturnInspectionModal } from "./_components/ReturnInspectionModal";
import { ConvertSaleModal } from "./_components/ConvertSaleModal";

export default function CondicionalPage() {
  const { can } = usePermissions();

  // Filtros
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("ALL");
  const [page, setPage] = useState(1);
  const pageSize = 15;

  // Estados de Modais e Drawer
  const [isWizardOpen, setIsWizardOpen] = useState(false);
  const [selectedDetailId, setSelectedDetailId] = useState<string | null>(null);

  // Estados de Ações em Linha / Modais de Operação
  const [dispatchItem, setDispatchItem] = useState<OpticalConditionalDetail | null>(null);
  const [returnItem, setReturnItem] = useState<OpticalConditionalDetail | null>(null);
  const [convertItem, setConvertItem] = useState<OpticalConditionalDetail | null>(null);

  const {
    data: conditionals = [],
    isLoading,
    refetch,
    cancelConditional
  } = useOpticalConditionals({
    search: search || undefined,
    status: statusFilter !== "ALL" ? statusFilter : undefined
  });

  // Query do item selecionado para carregar o detalhe quando disparado diretamente da tabela
  const { data: directDetail } = useOpticalConditionalDetail(selectedDetailId);

  // KPIs reais calculados diretamente sobre a coleção do backend
  const kpis: KpiItem[] = useMemo(() => {
    const outWithCustomer = conditionals.filter(c => c.status === "OUT_WITH_CUSTOMER");
    const overdue = conditionals.filter(
      c => c.status === "OVERDUE" || (c.status === "OUT_WITH_CUSTOMER" && new Date(c.dueDate) < new Date())
    );
    const converted = conditionals.filter(c => c.status === "CONVERTED_TO_SALE");
    const returned = conditionals.filter(c => c.status === "RETURNED");

    const totalPiecesOut = outWithCustomer.reduce((acc, c) => acc + c.totalDeliveredQuantity - c.totalReturnedQuantity - c.totalConvertedQuantity, 0);

    return [
      {
        id: "out_customer",
        label: "Armações em Prova",
        value: `${outWithCustomer.length} (${totalPiecesOut} un)`,
        change: 0,
        trend: "neutral",
        status: "normal"
      },
      {
        id: "overdue",
        label: "Prazos Vencidos",
        value: String(overdue.length),
        change: overdue.length > 0 ? 1 : 0,
        trend: overdue.length > 0 ? "up" : "neutral",
        status: overdue.length > 0 ? "critical" : "normal"
      },
      {
        id: "converted",
        label: "Convertidas em Venda",
        value: String(converted.length),
        change: 0,
        trend: "up",
        status: "success"
      },
      {
        id: "returned",
        label: "Totalmente Devolvidas",
        value: String(returned.length),
        change: 0,
        trend: "neutral",
        status: "normal"
      }
    ];
  }, [conditionals]);

  // Paginação client-side da lista filtrada
  const paginatedConditionals = useMemo(() => {
    const start = (page - 1) * pageSize;
    return conditionals.slice(start, start + pageSize);
  }, [conditionals, page, pageSize]);

  const pageCount = Math.ceil(conditionals.length / pageSize) || 1;

  // Abertura de ações a partir do objeto detalhado (carrega se necessário)
  const openActionWithDetail = async (summary: OpticalConditionalSummary, type: "dispatch" | "return" | "convert") => {
    try {
      const res = await fetch(`/api/stock/conditionals/${summary.id}`);
      if (!res.ok) throw new Error("Erro ao carregar dados da condicional.");
      const detail: OpticalConditionalDetail = await res.json();
      if (type === "dispatch") setDispatchItem(detail);
      else if (type === "return") setReturnItem(detail);
      else if (type === "convert") setConvertItem(detail);
    } catch (err: any) {
      toast.error(err.message || "Erro ao abrir operação.");
    }
  };

  const handleCancel = async (detail: OpticalConditionalDetail) => {
    if (!confirm(`Deseja realmente cancelar a condicional ${detail.conditionalNumber}?`)) return;
    try {
      await cancelConditional.mutateAsync({ id: detail.id, reason: "Cancelado pelo operador no painel" });
      toast.success("Condicional cancelada com sucesso.");
      setSelectedDetailId(null);
      refetch();
    } catch (err: any) {
      toast.error(err.message || "Erro ao cancelar.");
    }
  };

  // Definição das Colunas do RegistryListTable
  const columns: RegistryListColumn<OpticalConditionalSummary>[] = [
    {
      key: "conditionalNumber",
      label: "Número",
      sortable: true,
      render: c => (
        <div>
          <span className="font-semibold text-foreground hover:underline cursor-pointer" onClick={() => setSelectedDetailId(c.id)}>
            {c.conditionalNumber}
          </span>
          <div className="text-[11px] text-muted-foreground">
            {format(new Date(c.createdAt), "dd/MM/yyyy HH:mm")}
          </div>
        </div>
      )
    },
    {
      key: "customerName",
      label: "Cliente",
      sortable: true,
      render: c => (
        <div>
          <div className="font-medium text-foreground">{c.customerName}</div>
          <div className="text-[11px] text-muted-foreground">{c.customerPhone || "Sem telefone"}</div>
        </div>
      )
    },
    {
      key: "branchName",
      label: "Filial",
      sortable: true,
      render: c => <span className="text-xs">{c.branchName}</span>
    },
    {
      key: "totalItems",
      label: "Armações",
      render: c => (
        <Badge variant="outline" className="font-medium">
          {c.totalDeliveredQuantity} un ({c.totalItems} modelos)
        </Badge>
      )
    },
    {
      key: "dueDate",
      label: "Vencimento",
      sortable: true,
      render: c => {
        const isPast = new Date(c.dueDate) < new Date() && c.status === "OUT_WITH_CUSTOMER";
        return (
          <div className={isPast ? "text-red-600 font-semibold" : "text-muted-foreground"}>
            {format(new Date(c.dueDate), "dd/MM/yyyy")}
          </div>
        );
      }
    },
    {
      key: "status",
      label: "Status Operacional",
      render: c => {
        switch (c.status) {
          case "DRAFT":
            return <Badge variant="outline" className="border-amber-400 text-amber-700 bg-amber-50">Rascunho</Badge>;
          case "OUT_WITH_CUSTOMER":
            return <Badge className="bg-blue-600 hover:bg-blue-700">Com o Cliente</Badge>;
          case "PARTIALLY_RETURNED":
            return <Badge className="bg-orange-600 hover:bg-orange-700">Retorno Parcial</Badge>;
          case "PARTIALLY_CONVERTED":
            return <Badge className="bg-indigo-600 hover:bg-indigo-700">Venda Parcial</Badge>;
          case "CONVERTED_TO_SALE":
            return <Badge className="bg-emerald-600 hover:bg-emerald-700">Venda Concluída</Badge>;
          case "RETURNED":
            return <Badge variant="secondary">Devolvido</Badge>;
          case "CANCELLED":
            return <Badge variant="destructive">Cancelado</Badge>;
          case "OVERDUE":
            return <Badge className="bg-red-600 hover:bg-red-700">Vencido</Badge>;
          default:
            return <Badge variant="outline">{c.status}</Badge>;
        }
      }
    },
    {
      key: "fiscalFramework",
      label: "Fiscal",
      render: c => (
        <Badge variant="secondary" className="text-[10px]">
          {c.fiscalFramework}
        </Badge>
      )
    }
  ];

  // Ações de Linha
  const rowActions = (c: OpticalConditionalSummary): RegistryListAction<OpticalConditionalSummary>[] => {
    const acts: RegistryListAction<OpticalConditionalSummary>[] = [
      {
        id: "view-details",
        label: "Visualizar Detalhes",
        onClick: row => setSelectedDetailId(row.id)
      }
    ];

    if (c.status === "DRAFT") {
      acts.push({
        id: "dispatch",
        label: "Despachar com Termo",
        onClick: row => openActionWithDetail(row, "dispatch")
      });
    }

    if (c.status === "OUT_WITH_CUSTOMER" || c.status === "PARTIALLY_RETURNED" || c.status === "PARTIALLY_CONVERTED") {
      acts.push(
        {
          id: "return",
          label: "Registrar Devolução",
          onClick: row => openActionWithDetail(row, "return")
        },
        {
          id: "convert",
          label: "Converter em Venda",
          onClick: row => openActionWithDetail(row, "convert")
        }
      );
    }

    return acts;
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Condicional Óptica"
          subtitle="Controle enterprise de armações para experimentação de clientes com validação legal, física e contábil"
          breadcrumbs={[
            { label: "Estoque", href: "/estoque" },
            { label: "Condicional" }
          ]}
          actions={
            <div className="flex items-center gap-2">
              <Button variant="outline" size="sm" onClick={() => refetch()}>
                <RefreshCcw className="mr-2 h-4 w-4" />
                Atualizar
              </Button>
              <Button size="sm" onClick={() => setIsWizardOpen(true)}>
                <Plus className="mr-2 h-4 w-4" />
                Nova Condicional
              </Button>
            </div>
          }
        />
      }
      statusCard={
        <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
          {kpis.map(kpi => (
            <KpiCard key={kpi.id} item={kpi} />
          ))}
        </div>
      }
      actionsBar={null}
    >
      <div className="space-y-4">
        {/* Barra de Filtros e Busca */}
        <div className="flex flex-col sm:flex-row items-center justify-between gap-3">
          <div className="relative flex-1 w-full sm:max-w-md">
            <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
            <Input
              placeholder="Buscar por número ou nome do cliente..."
              className="pl-8 text-xs"
              value={search}
              onChange={e => {
                setSearch(e.target.value);
                setPage(1);
              }}
            />
          </div>

          <div className="flex items-center gap-2 w-full sm:w-auto">
            <Select
              value={statusFilter}
              onValueChange={val => {
                setStatusFilter(val);
                setPage(1);
              }}
            >
              <SelectTrigger className="w-full sm:w-44 text-xs">
                <SelectValue placeholder="Status" />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="ALL">Todos os Status</SelectItem>
                <SelectItem value="DRAFT">Rascunho</SelectItem>
                <SelectItem value="OUT_WITH_CUSTOMER">Com o Cliente</SelectItem>
                <SelectItem value="PARTIALLY_RETURNED">Retorno Parcial</SelectItem>
                <SelectItem value="PARTIALLY_CONVERTED">Venda Parcial</SelectItem>
                <SelectItem value="CONVERTED_TO_SALE">Venda Concluída</SelectItem>
                <SelectItem value="RETURNED">Totalmente Devolvido</SelectItem>
                <SelectItem value="CANCELLED">Cancelado</SelectItem>
              </SelectContent>
            </Select>
          </div>
        </div>

        {/* Tabela de Condicionais Padronizada */}
        <RegistryListTable<OpticalConditionalSummary>
          columns={columns}
          data={paginatedConditionals}
          rowKey={c => c.id}
          rowActions={rowActions}
          rowActionsAsMenu={true}
          isLoading={isLoading}
          pageIndex={page}
          pageSize={pageSize}
          pageCount={pageCount}
          totalCount={conditionals.length}
          onPaginationChange={setPage}
          emptyMessage="Nenhuma condicional de armações encontrada com os filtros selecionados."
        />
      </div>

      {/* Modal Wizard: Nova Condicional */}
      <Dialog open={isWizardOpen} onOpenChange={setIsWizardOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle>Nova Condicional de Armações</DialogTitle>
            <DialogDescription>
              Processo guiado com consulta em tempo real de armações disponíveis no depósito
            </DialogDescription>
          </DialogHeader>
          <ConditionalCreateWizard
            onSuccess={() => {
              setIsWizardOpen(false);
              refetch();
            }}
            onCancel={() => setIsWizardOpen(false)}
          />
        </DialogContent>
      </Dialog>

      {/* Drawer de Detalhes da Condicional */}
      <ConditionalDetailDrawer
        conditionalId={selectedDetailId}
        onClose={() => setSelectedDetailId(null)}
        onDispatch={detail => setDispatchItem(detail)}
        onReturn={detail => setReturnItem(detail)}
        onConvert={detail => setConvertItem(detail)}
        onCancel={detail => handleCancel(detail)}
      />

      {/* Modais de Operação Real */}
      <DispatchModal
        conditional={dispatchItem}
        isOpen={!!dispatchItem}
        onClose={() => setDispatchItem(null)}
        onSuccess={() => refetch()}
      />

      <ReturnInspectionModal
        conditional={returnItem}
        isOpen={!!returnItem}
        onClose={() => setReturnItem(null)}
        onSuccess={() => refetch()}
      />

      <ConvertSaleModal
        conditional={convertItem}
        isOpen={!!convertItem}
        onClose={() => setConvertItem(null)}
        onSuccess={() => refetch()}
      />
    </RegistryPageLayout>
  );
}
