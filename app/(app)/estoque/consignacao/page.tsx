"use client";

import { useState, useMemo } from "react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import { toast } from "sonner";
import {
  FileText,
  Search,
  Plus,
  Send,
  ArrowDownLeft,
  ShoppingBag,
  DollarSign,
  Eye,
  AlertCircle,
  Clock,
  CheckCircle2,
  XCircle,
  Ban,
  Building2,
  Store,
  RefreshCcw,
  SlidersHorizontal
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
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogDescription } from "@/components/ui/dialog";

import {
  useConsignmentAgreements,
  useConsignmentDetail,
  ConsignmentAgreementSummary,
  ConsignmentAgreementDetail
} from "@/hooks/useConsignmentAgreements";
import { usePermissions } from "@/hooks/usePermissions";

import { ConsignmentCreateWizard } from "./_components/ConsignmentCreateWizard";
import { ConsignmentDetailDrawer } from "./_components/ConsignmentDetailDrawer";
import { ConsignmentActivateModal } from "./_components/ConsignmentActivateModal";
import { ConsignmentSaleModal } from "./_components/ConsignmentSaleModal";
import { ConsignmentReturnModal } from "./_components/ConsignmentReturnModal";
import { ConsignmentSettleModal } from "./_components/ConsignmentSettleModal";
import { ConsignmentCancelModal } from "./_components/ConsignmentCancelModal";

export default function EstoqueConsignacaoPage() {
  const { can } = usePermissions();

  // Filtros
  const [search, setSearch] = useState("");
  const [activeTab, setActiveTab] = useState<string>("ALL");
  const [page, setPage] = useState(1);
  const pageSize = 15;

  // Estados de Modais e Drawer
  const [isWizardOpen, setIsWizardOpen] = useState(false);
  const [selectedAgreementId, setSelectedAgreementId] = useState<string | null>(null);

  // Estados de Modais Operacionais com detalhe carregado
  const [activateItem, setActivateItem] = useState<ConsignmentAgreementDetail | null>(null);
  const [saleItem, setSaleItem] = useState<ConsignmentAgreementDetail | null>(null);
  const [returnItem, setReturnItem] = useState<ConsignmentAgreementDetail | null>(null);
  const [settleItem, setSettleItem] = useState<ConsignmentAgreementDetail | null>(null);
  const [cancelItem, setCancelItem] = useState<ConsignmentAgreementDetail | null>(null);

  // Mapeamento da aba para os filtros do backend
  const filterParams = useMemo(() => {
    let modality: string | undefined;
    let status: string | undefined;

    switch (activeTab) {
      case "INBOUND":
        modality = "INBOUND_CONSIGNMENT";
        break;
      case "OUTBOUND":
        modality = "OUTBOUND_CONSIGNMENT";
        break;
      case "DRAFT":
        status = "DRAFT";
        break;
      case "ACTIVE":
        status = "ACTIVE";
        break;
      case "SETTLED":
        status = "SETTLED";
        break;
      case "RETURNED":
        status = "RETURNED";
        break;
      default:
        break;
    }

    return {
      search: search || undefined,
      modality,
      status
    };
  }, [activeTab, search]);

  const {
    data: consignments = [],
    isLoading,
    refetch
  } = useConsignmentAgreements(filterParams);

  // KPIs globais calculados com integridade sobre a base retornada
  const kpis: KpiItem[] = useMemo(() => {
    const active = consignments.filter(c => c.status === "ACTIVE");
    const inbound = consignments.filter(c => c.modality === "INBOUND_CONSIGNMENT" && c.status === "ACTIVE");
    const outbound = consignments.filter(c => c.modality === "OUTBOUND_CONSIGNMENT" && c.status === "ACTIVE");
    const settled = consignments.filter(c => c.status === "SETTLED");

    const thirdPartyPieces = inbound.reduce((acc, c) => acc + (c.totalQuantity - c.totalSoldQuantity - c.totalReturnedQuantity), 0);
    const ownPiecesWithThirdParty = outbound.reduce((acc, c) => acc + (c.totalQuantity - c.totalSoldQuantity - c.totalReturnedQuantity), 0);
    const totalSoldUnits = consignments.reduce((acc, c) => acc + (c.totalSoldQuantity || 0), 0);
    const pendingSettlementUnits = active.filter(c => (c.totalSoldQuantity || 0) > 0).length;

    return [
      {
        id: "active_contracts",
        label: "Contratos Ativos",
        value: String(active.length),
        change: 0,
        trend: "neutral",
        status: "normal"
      },
      {
        id: "inbound_custody",
        label: "De Terceiros em Nossa Posse",
        value: `${thirdPartyPieces} un`,
        change: 0,
        trend: "neutral",
        status: "normal"
      },
      {
        id: "outbound_custody",
        label: "Próprias em Poder de Parceiros",
        value: `${ownPiecesWithThirdParty} un`,
        change: 0,
        trend: "neutral",
        status: "normal"
      },
      {
        id: "sold_units",
        label: "Quantidade Vendida",
        value: `${totalSoldUnits} un`,
        change: 0,
        trend: "up",
        status: "success"
      },
      {
        id: "pending_settlement",
        label: "Acertos Pendentes",
        value: String(pendingSettlementUnits),
        change: pendingSettlementUnits > 0 ? 1 : 0,
        trend: pendingSettlementUnits > 0 ? "up" : "neutral",
        status: pendingSettlementUnits > 0 ? "warning" : "normal"
      }
    ];
  }, [consignments]);

  // Paginação client-side
  const paginatedConsignments = useMemo(() => {
    const start = (page - 1) * pageSize;
    return consignments.slice(start, start + pageSize);
  }, [consignments, page, pageSize]);

  const pageCount = Math.ceil(consignments.length / pageSize) || 1;

  // Carrega detalhe completo para operações
  const openActionWithDetail = async (
    summary: ConsignmentAgreementSummary,
    type: "activate" | "sale" | "return" | "settle" | "cancel"
  ) => {
    try {
      const res = await fetch(`/api/stock/consignments/${summary.id}`);
      if (!res.ok) throw new Error("Erro ao carregar detalhes do contrato.");
      const detail: ConsignmentAgreementDetail = await res.json();

      if (type === "activate") setActivateItem(detail);
      else if (type === "sale") setSaleItem(detail);
      else if (type === "return") setReturnItem(detail);
      else if (type === "settle") setSettleItem(detail);
      else if (type === "cancel") setCancelItem(detail);
    } catch (err: any) {
      toast.error(err.message || "Erro ao abrir operação.");
    }
  };

  // Colunas do Grid
  const columns: RegistryListColumn<ConsignmentAgreementSummary>[] = [
    {
      key: "agreementNumber",
      label: "Número",
      sortable: true,
      render: c => (
        <div>
          <span
            className="font-semibold text-foreground hover:underline cursor-pointer"
            onClick={() => setSelectedAgreementId(c.id)}
          >
            {c.agreementNumber}
          </span>
          <div className="text-[11px] text-muted-foreground">
            {format(new Date(c.createdAt), "dd/MM/yyyy HH:mm")}
          </div>
        </div>
      )
    },
    {
      key: "partnerName",
      label: "Parceiro / Fornecedor",
      sortable: true,
      render: c => (
        <div>
          <div className="font-medium text-foreground">{c.partnerName}</div>
          <div className="text-[11px] text-muted-foreground">{c.branchName}</div>
        </div>
      )
    },
    {
      key: "modality",
      label: "Modalidade",
      render: c => (
        <Badge variant={c.modality === "INBOUND_CONSIGNMENT" ? "outline" : "secondary"} className="text-xs">
          {c.modality === "INBOUND_CONSIGNMENT" ? "Recebida (Inbound)" : "Enviada (Outbound)"}
        </Badge>
      )
    },
    {
      key: "totalProducts",
      label: "Produtos",
      render: c => (
        <Badge variant="outline" className="font-mono text-xs">
          {c.totalProducts} itens
        </Badge>
      )
    },
    {
      key: "totalQuantity",
      label: "Quantidade",
      render: c => {
        const remaining = c.totalQuantity - c.totalSoldQuantity - c.totalReturnedQuantity;
        return (
          <div className="text-xs">
            <span className="font-bold text-foreground">{c.totalQuantity} un</span>
            <div className="text-[11px] text-muted-foreground">
              Saldo: <strong className="text-blue-600">{remaining}</strong> | V: {c.totalSoldQuantity} | D: {c.totalReturnedQuantity}
            </div>
          </div>
        );
      }
    },
    {
      key: "totalAgreedValue",
      label: "Valor Total",
      sortable: true,
      render: c => (
        <span className="font-semibold text-foreground">
          R$ {(c.totalAgreedValue || 0).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
        </span>
      )
    },
    {
      key: "status",
      label: "Situação",
      render: c => {
        switch (c.status) {
          case "DRAFT":
            return <Badge variant="outline" className="border-amber-400 text-amber-700 bg-amber-50">Rascunho</Badge>;
          case "ACTIVE":
            return <Badge className="bg-blue-600 hover:bg-blue-700">Ativo / Custódia</Badge>;
          case "SETTLED":
            return <Badge className="bg-emerald-600 hover:bg-emerald-700">Liquidado</Badge>;
          case "RETURNED":
            return <Badge variant="secondary">Totalmente Devolvido</Badge>;
          case "CANCELLED":
            return <Badge variant="destructive">Cancelado</Badge>;
          default:
            return <Badge variant="outline">{c.status}</Badge>;
        }
      }
    },
    {
      key: "fiscalStatus",
      label: "Fiscal",
      render: c => (
        <Badge variant="outline" className="text-[10px]">
          {c.fiscalStatus === "AUTHORIZED" ? "NF-e Autorizada" : c.fiscalStatus === "PENDING" ? "NF-e Pendente" : c.fiscalStatus}
        </Badge>
      )
    }
  ];

  // Ações por linha
  const rowActions = (c: ConsignmentAgreementSummary): RegistryListAction<ConsignmentAgreementSummary>[] => {
    const acts: RegistryListAction<ConsignmentAgreementSummary>[] = [
      {
        id: "view",
        label: "Visualizar Detalhes",
        onClick: row => setSelectedAgreementId(row.id)
      }
    ];

    if (c.status === "DRAFT") {
      acts.push({
        id: "activate",
        label: "Ativar (Receber/Expedir)",
        onClick: row => openActionWithDetail(row, "activate")
      });
    }

    if (c.status === "ACTIVE" && (c.totalQuantity - c.totalSoldQuantity - c.totalReturnedQuantity) > 0) {
      acts.push(
        {
          id: "sale",
          label: "Registrar Venda",
          onClick: row => openActionWithDetail(row, "sale")
        },
        {
          id: "return",
          label: "Registrar Devolução",
          onClick: row => openActionWithDetail(row, "return")
        }
      );
    }

    if (c.status === "ACTIVE" && (c.totalSoldQuantity || 0) > 0) {
      acts.push({
        id: "settle",
        label: "Acerto Financeiro",
        onClick: row => openActionWithDetail(row, "settle")
      });
    }

    if (c.status !== "SETTLED" && c.status !== "CANCELLED") {
      acts.push({
        id: "cancel",
        label: "Cancelar Contrato",
        variant: "destructive",
        onClick: row => openActionWithDetail(row, "cancel")
      });
    }

    return acts;
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Consignação Mercantil"
          subtitle="Gerencie mercadorias consignadas recebidas e enviadas, remessas fiscais, vendas e liquidação de acertos."
          breadcrumbs={[
            { label: "Estoque", href: "/estoque" },
            { label: "Consignação" }
          ]}
          actions={
            <div className="flex items-center gap-2">
              <Button variant="outline" size="sm" onClick={() => refetch()} disabled={isLoading}>
                <RefreshCcw className={`h-4 w-4 mr-1.5 ${isLoading ? "animate-spin" : ""}`} />
                Atualizar
              </Button>
              <Button size="sm" onClick={() => setIsWizardOpen(true)}>
                <Plus className="h-4 w-4 mr-1.5" />
                Nova Consignação
              </Button>
            </div>
          }
        />
      }
      statusCard={
        <div className="grid grid-cols-2 md:grid-cols-5 gap-3">
          {kpis.map(kpi => (
            <KpiCard key={kpi.id} item={kpi} />
          ))}
        </div>
      }
      actionsBar={null}
    >
      {/* Abas Internas de Navegação */}
      <div className="space-y-4">
        <Tabs value={activeTab} onValueChange={setActiveTab} className="w-full">
          <TabsList className="grid grid-cols-3 sm:grid-cols-7 w-full h-9">
            <TabsTrigger value="ALL" className="text-xs">Todas</TabsTrigger>
            <TabsTrigger value="INBOUND" className="text-xs">Recebidas</TabsTrigger>
            <TabsTrigger value="OUTBOUND" className="text-xs">Enviadas</TabsTrigger>
            <TabsTrigger value="DRAFT" className="text-xs">Aguardando Ativação</TabsTrigger>
            <TabsTrigger value="ACTIVE" className="text-xs">Ativas / Custódia</TabsTrigger>
            <TabsTrigger value="SETTLED" className="text-xs">Liquidadas</TabsTrigger>
            <TabsTrigger value="RETURNED" className="text-xs">Devolvidas</TabsTrigger>
          </TabsList>
        </Tabs>

        {/* Barra de Filtros e Busca */}
        <div className="flex flex-col sm:flex-row gap-3 items-center justify-between">
          <div className="relative w-full sm:w-80">
            <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
            <Input
              placeholder="Buscar por número ou parceiro..."
              className="pl-8 h-9 text-xs"
              value={search}
              onChange={e => setSearch(e.target.value)}
            />
          </div>
        </div>

        {/* Tabela de Listagem */}
        <RegistryListTable<ConsignmentAgreementSummary>
          columns={columns}
          data={paginatedConsignments}
          rowKey={c => c.id}
          rowActions={rowActions}
          rowActionsAsMenu={true}
          isLoading={isLoading}
          pageIndex={page - 1}
          pageSize={pageSize}
          pageCount={pageCount}
          totalCount={consignments.length}
          onPaginationChange={nextPageIndex => setPage(nextPageIndex + 1)}
          emptyMessage="Nenhum contrato de consignação encontrado com os filtros selecionados."
        />
      </div>

      {/* WIZARD DE NOVA CONSIGNAÇÃO */}
      <Dialog open={isWizardOpen} onOpenChange={setIsWizardOpen}>
        <DialogContent className="max-w-3xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2">
              <Building2 className="h-5 w-5 text-primary" />
              Novo Contrato de Consignação Mercantil
            </DialogTitle>
            <DialogDescription>
              Preencha os dados do contrato, selecione os produtos e defina as condições fiscais e financeiras.
            </DialogDescription>
          </DialogHeader>
          <ConsignmentCreateWizard
            onSuccess={() => {
              setIsWizardOpen(false);
              refetch();
            }}
            onCancel={() => setIsWizardOpen(false)}
          />
        </DialogContent>
      </Dialog>

      {/* DRAWER DE DETALHES ENTERPRISE */}
      <ConsignmentDetailDrawer
        agreementId={selectedAgreementId}
        onClose={() => setSelectedAgreementId(null)}
        onActivate={detail => setActivateItem(detail)}
        onSale={detail => setSaleItem(detail)}
        onReturn={detail => setReturnItem(detail)}
        onSettle={detail => setSettleItem(detail)}
        onCancel={detail => setCancelItem(detail)}
      />

      {/* MODAL DE ATIVAÇÃO / RECEBIMENTO / EXPEDIÇÃO */}
      <ConsignmentActivateModal
        agreement={activateItem}
        isOpen={!!activateItem}
        onClose={() => setActivateItem(null)}
        onSuccess={() => {
          refetch();
          setSelectedAgreementId(null);
        }}
      />

      {/* MODAL DE REGISTRO DE VENDA */}
      <ConsignmentSaleModal
        agreement={saleItem}
        isOpen={!!saleItem}
        onClose={() => setSaleItem(null)}
        onSuccess={() => {
          refetch();
          setSelectedAgreementId(null);
        }}
      />

      {/* MODAL DE DEVOLUÇÃO FÍSICA */}
      <ConsignmentReturnModal
        agreement={returnItem}
        isOpen={!!returnItem}
        onClose={() => setReturnItem(null)}
        onSuccess={() => {
          refetch();
          setSelectedAgreementId(null);
        }}
      />

      {/* MODAL DE ACERTO FINANCEIRO */}
      <ConsignmentSettleModal
        agreement={settleItem}
        isOpen={!!settleItem}
        onClose={() => setSettleItem(null)}
        onSuccess={() => {
          refetch();
          setSelectedAgreementId(null);
        }}
      />

      {/* MODAL DE CANCELAMENTO */}
      <ConsignmentCancelModal
        agreement={cancelItem}
        isOpen={!!cancelItem}
        onClose={() => setCancelItem(null)}
        onSuccess={() => {
          refetch();
          setSelectedAgreementId(null);
        }}
      />
    </RegistryPageLayout>
  );
}
