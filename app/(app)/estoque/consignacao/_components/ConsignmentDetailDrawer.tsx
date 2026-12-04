"use client";

import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import {
  FileText,
  Building2,
  Store,
  Calendar,
  ShieldCheck,
  CheckCircle2,
  AlertCircle,
  ArrowDownLeft,
  ShoppingBag,
  DollarSign,
  Send,
  Ban,
  Receipt,
  History
} from "lucide-react";

import { Sheet, SheetContent, SheetHeader, SheetTitle, SheetDescription } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useConsignmentDetail, ConsignmentAgreementDetail } from "@/hooks/useConsignmentAgreements";

interface ConsignmentDetailDrawerProps {
  agreementId: string | null;
  onClose: () => void;
  onActivate: (a: ConsignmentAgreementDetail) => void;
  onSale: (a: ConsignmentAgreementDetail) => void;
  onReturn: (a: ConsignmentAgreementDetail) => void;
  onSettle: (a: ConsignmentAgreementDetail) => void;
  onCancel: (a: ConsignmentAgreementDetail) => void;
}

export function ConsignmentDetailDrawer({
  agreementId,
  onClose,
  onActivate,
  onSale,
  onReturn,
  onSettle,
  onCancel
}: ConsignmentDetailDrawerProps) {
  const { data: detail, isLoading } = useConsignmentDetail(agreementId ?? undefined);

  const getStatusBadge = (status: string) => {
    switch (status) {
      case "DRAFT":
        return <Badge variant="outline" className="border-amber-400 text-amber-700 bg-amber-50">Rascunho</Badge>;
      case "ACTIVE":
        return <Badge className="bg-blue-600 hover:bg-blue-700">Ativo / Em Custódia</Badge>;
      case "SETTLED":
        return <Badge className="bg-emerald-600 hover:bg-emerald-700">Liquidado / Concluído</Badge>;
      case "RETURNED":
        return <Badge variant="secondary">Totalmente Devolvido</Badge>;
      case "CANCELLED":
        return <Badge variant="destructive">Cancelado</Badge>;
      default:
        return <Badge variant="outline">{status}</Badge>;
    }
  };

  const getFiscalStatusBadge = (status: string) => {
    switch (status) {
      case "AUTHORIZED":
        return <Badge className="bg-emerald-600">NF-e Autorizada</Badge>;
      case "PENDING":
        return <Badge variant="outline" className="border-amber-400 text-amber-700">NF-e Pendente</Badge>;
      case "EXEMPT":
        return <Badge variant="secondary">Dispensada / Interna</Badge>;
      case "REJECTED":
        return <Badge variant="destructive">NF-e Rejeitada</Badge>;
      default:
        return <Badge variant="outline">{status}</Badge>;
    }
  };

  // Totais agregados do contrato
  const totalContracted = detail?.items.reduce((acc, i) => acc + i.agreedQuantity, 0) || 0;
  const totalReceivedShipped = detail?.items.reduce((acc, i) => acc + i.receivedOrShippedQuantity, 0) || 0;
  const totalSold = detail?.items.reduce((acc, i) => acc + i.soldQuantity, 0) || 0;
  const totalReturned = detail?.items.reduce((acc, i) => acc + i.returnedQuantity, 0) || 0;
  const totalAvailable = detail?.items.reduce((acc, i) => acc + i.availableQuantity, 0) || 0;
  const totalAgreedValue = detail?.items.reduce((acc, i) => acc + i.agreedQuantity * i.unitAgreedPrice, 0) || 0;
  const totalSoldValue = detail?.items.reduce((acc, i) => acc + i.soldQuantity * i.unitAgreedPrice, 0) || 0;

  return (
    <Sheet open={!!agreementId} onOpenChange={open => !open && onClose()}>
      <SheetContent className="sm:max-w-3xl w-full overflow-y-auto">
        <SheetHeader className="border-b pb-4">
          <div className="flex items-center justify-between">
            <div className="space-y-1">
              <SheetTitle className="text-xl font-bold flex items-center gap-2">
                <FileText className="h-5 w-5 text-primary" />
                {detail?.agreementNumber || "Carregando..."}
              </SheetTitle>
              <SheetDescription>
                Contrato de Consignação Mercantil • Rastreabilidade Física e Contábil
              </SheetDescription>
            </div>
            <div className="flex items-center gap-2">
              {detail && getStatusBadge(detail.status)}
              {detail && getFiscalStatusBadge(detail.fiscalStatus)}
            </div>
          </div>
        </SheetHeader>

        {isLoading || !detail ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Carregando detalhes do contrato...
          </div>
        ) : (
          <div className="space-y-6 py-4">
            {/* Action Bar Contextual */}
            <div className="flex flex-wrap items-center gap-2 p-3 bg-muted/40 rounded-lg border">
              {detail.status === "DRAFT" && (
                <>
                  <Button size="sm" onClick={() => onActivate(detail)} className="bg-blue-600 hover:bg-blue-700">
                    <Send className="h-3.5 w-3.5 mr-1.5" />
                    {detail.modality === "INBOUND_CONSIGNMENT" ? "Receber Mercadorias (Ativar)" : "Expedir Remessa (Ativar)"}
                  </Button>
                  <Button size="sm" variant="outline" onClick={() => onCancel(detail)} className="text-destructive">
                    <Ban className="h-3.5 w-3.5 mr-1.5" />
                    Cancelar Contrato
                  </Button>
                </>
              )}

              {detail.status === "ACTIVE" && (
                <>
                  <Button size="sm" onClick={() => onSale(detail)} className="bg-emerald-600 hover:bg-emerald-700">
                    <ShoppingBag className="h-3.5 w-3.5 mr-1.5" />
                    Registrar Venda
                  </Button>
                  <Button size="sm" variant="outline" onClick={() => onReturn(detail)}>
                    <ArrowDownLeft className="h-3.5 w-3.5 mr-1.5 text-orange-600" />
                    Devolução Física
                  </Button>
                  {totalSold > 0 && (
                    <Button size="sm" variant="secondary" onClick={() => onSettle(detail)}>
                      <DollarSign className="h-3.5 w-3.5 mr-1.5 text-emerald-600" />
                      Acerto Financeiro
                    </Button>
                  )}
                  <Button size="sm" variant="ghost" onClick={() => onCancel(detail)} className="text-destructive text-xs">
                    Cancelar
                  </Button>
                </>
              )}
            </div>

            {/* Informações Principais */}
            <div className="grid grid-cols-2 md:grid-cols-4 gap-3 text-xs">
              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <Building2 className="h-3.5 w-3.5 text-primary" />
                  Modalidade
                </div>
                <div className="font-semibold text-foreground mt-1 truncate">
                  {detail.modality === "INBOUND_CONSIGNMENT" ? "Recebida (Inbound)" : "Enviada (Outbound)"}
                </div>
                <div className="text-[11px] text-muted-foreground">
                  {detail.modality === "INBOUND_CONSIGNMENT" ? "Fornecedor -> Nossa Ótica" : "Nossa Ótica -> Parceiro"}
                </div>
              </div>

              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <Store className="h-3.5 w-3.5 text-primary" />
                  Parceiro Comercial
                </div>
                <div className="font-semibold text-foreground mt-1 truncate">
                  {detail.supplierName || detail.partnerBranchName || "Parceiro"}
                </div>
                <div className="text-[11px] text-muted-foreground truncate">
                  Doc: {detail.supplierDocument || detail.partnerBranchCnpj || "N/A"}
                </div>
              </div>

              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <Calendar className="h-3.5 w-3.5 text-primary" />
                  Vigência
                </div>
                <div className="font-semibold text-foreground mt-1">
                  Início: {format(new Date(detail.startDate), "dd/MM/yyyy")}
                </div>
                <div className="text-[11px] text-muted-foreground">
                  Fim: {detail.endDate ? format(new Date(detail.endDate), "dd/MM/yyyy") : "Indeterminado"}
                </div>
              </div>

              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <DollarSign className="h-3.5 w-3.5 text-primary" />
                  Comissão Pactuada
                </div>
                <div className="font-semibold text-foreground mt-1">
                  {detail.commissionPercentage}%
                </div>
                <div className="text-[11px] text-muted-foreground truncate">
                  {detail.settlementTerms || "Acerto padrão"}
                </div>
              </div>
            </div>

            {/* Painel Patrimonial e Fiscal */}
            <div className="p-3 bg-muted/30 border rounded-lg text-xs space-y-2">
              <div className="flex items-center justify-between">
                <div className="font-semibold flex items-center gap-1.5">
                  <ShieldCheck className="h-4 w-4 text-primary" />
                  Custódia Patrimonial & Regime Fiscal
                </div>
                <Badge variant="outline" className="font-mono text-[10px]">
                  {detail.modality === "INBOUND_CONSIGNMENT" ? "CFOP 1.917 / 5.115 / 5.919 / 5.918" : "CFOP 5.917 / 5.113 / 1.918"}
                </Badge>
              </div>
              <div className="grid grid-cols-2 md:grid-cols-4 gap-2 text-muted-foreground text-[11px]">
                <div>
                  Propriedade:{" "}
                  <strong className="text-foreground">
                    {detail.modality === "INBOUND_CONSIGNMENT" ? "Terceiro (Não Próprio)" : "Patrimônio Próprio"}
                  </strong>
                </div>
                <div>
                  Custódia Física:{" "}
                  <strong className="text-foreground">
                    {detail.modality === "INBOUND_CONSIGNMENT" ? detail.warehouseName : "Em posse do parceiro"}
                  </strong>
                </div>
                <div>
                  NF-e de Remessa:{" "}
                  <strong className="text-foreground font-mono">
                    {detail.fiscalDocumentKey ? `${detail.fiscalDocumentKey.substring(0, 16)}...` : "Não informada"}
                  </strong>
                </div>
                <div>
                  Versão OCC: <strong className="text-foreground">v{detail.version}</strong>
                </div>
              </div>
            </div>

            {/* Resumo Numérico */}
            <div className="grid grid-cols-5 gap-2 text-center text-xs">
              <div className="p-2 border rounded-lg bg-card">
                <div className="text-muted-foreground text-[10px]">Contratado</div>
                <div className="font-bold text-sm mt-0.5">{totalContracted} un</div>
              </div>
              <div className="p-2 border rounded-lg bg-card">
                <div className="text-muted-foreground text-[10px]">Em Custódia</div>
                <div className="font-bold text-sm mt-0.5 text-blue-600">{totalAvailable} un</div>
              </div>
              <div className="p-2 border rounded-lg bg-card">
                <div className="text-muted-foreground text-[10px]">Vendido</div>
                <div className="font-bold text-sm mt-0.5 text-emerald-600">{totalSold} un</div>
              </div>
              <div className="p-2 border rounded-lg bg-card">
                <div className="text-muted-foreground text-[10px]">Devolvido</div>
                <div className="font-bold text-sm mt-0.5 text-orange-600">{totalReturned} un</div>
              </div>
              <div className="p-2 border rounded-lg bg-card">
                <div className="text-muted-foreground text-[10px]">Valor Pactuado</div>
                <div className="font-bold text-sm mt-0.5 text-primary">R$ {totalAgreedValue.toFixed(2)}</div>
              </div>
            </div>

            {/* Tabs de Produtos, Documentos, Acertos e Auditoria */}
            <Tabs defaultValue="products" className="w-full">
              <TabsList className="grid w-full grid-cols-4">
                <TabsTrigger value="products">Produtos ({detail.items.length})</TabsTrigger>
                <TabsTrigger value="financial">Acerto Financeiro</TabsTrigger>
                <TabsTrigger value="fiscal">Documentos Fiscais</TabsTrigger>
                <TabsTrigger value="timeline">Linha do Tempo ({detail.events.length})</TabsTrigger>
              </TabsList>

              {/* ABA 1: PRODUTOS */}
              <TabsContent value="products" className="space-y-3 pt-2">
                <div className="border rounded-lg overflow-hidden">
                  <Table>
                    <TableHeader>
                      <TableRow className="text-xs">
                        <TableHead>Produto / SKU</TableHead>
                        <TableHead className="text-center">Contratado</TableHead>
                        <TableHead className="text-center">Recebido/Remetido</TableHead>
                        <TableHead className="text-center">Vendido</TableHead>
                        <TableHead className="text-center">Devolvido</TableHead>
                        <TableHead className="text-center">Saldo</TableHead>
                        <TableHead className="text-right">Unit. Pactuado</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {detail.items.map(item => (
                        <TableRow key={item.id} className="text-xs">
                          <TableCell>
                            <div className="font-semibold">{item.productName}</div>
                            <div className="text-[11px] text-muted-foreground font-mono">SKU: {item.productSku || "N/A"}</div>
                          </TableCell>
                          <TableCell className="text-center font-semibold">{item.agreedQuantity}</TableCell>
                          <TableCell className="text-center font-bold text-blue-600">{item.receivedOrShippedQuantity}</TableCell>
                          <TableCell className="text-center font-bold text-emerald-600">{item.soldQuantity}</TableCell>
                          <TableCell className="text-center font-bold text-orange-600">{item.returnedQuantity}</TableCell>
                          <TableCell className="text-center font-bold text-foreground">{item.availableQuantity}</TableCell>
                          <TableCell className="text-right font-medium">R$ {item.unitAgreedPrice.toFixed(2)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </div>
              </TabsContent>

              {/* ABA 2: ACERTO FINANCEIRO */}
              <TabsContent value="financial" className="space-y-3 pt-2 text-xs">
                <div className="p-4 border rounded-xl bg-card space-y-3">
                  <div className="font-semibold text-sm flex items-center gap-1.5">
                    <Receipt className="h-4 w-4 text-emerald-600" />
                    Demonstrativo Financeiro do Contrato
                  </div>
                  <div className="grid grid-cols-2 gap-3 text-xs">
                    <div className="p-3 bg-muted/30 rounded-lg">
                      <span className="text-muted-foreground block text-[11px]">Total Bruto Vendido</span>
                      <span className="font-bold text-base text-foreground">R$ {totalSoldValue.toFixed(2)}</span>
                    </div>
                    <div className="p-3 bg-muted/30 rounded-lg">
                      <span className="text-muted-foreground block text-[11px]">Comissão ({detail.commissionPercentage}%)</span>
                      <span className="font-bold text-base text-emerald-600">
                        R$ {((totalSoldValue * detail.commissionPercentage) / 100).toFixed(2)}
                      </span>
                    </div>
                  </div>
                  <div className="p-3 border rounded-lg bg-muted/10 flex justify-between items-center">
                    <div>
                      <div className="font-semibold text-foreground">
                        {detail.modality === "INBOUND_CONSIGNMENT" ? "Valor a Pagar ao Fornecedor:" : "Valor a Receber do Parceiro:"}
                      </div>
                      <div className="text-[11px] text-muted-foreground">
                        {detail.modality === "INBOUND_CONSIGNMENT"
                          ? "Descontada a comissão de intermediação pactuada"
                          : "Valor de revenda deduzida a comissão do consignatário"}
                      </div>
                    </div>
                    <div className="text-lg font-bold text-primary">
                      R${" "}
                      {detail.modality === "INBOUND_CONSIGNMENT"
                        ? (totalSoldValue - (totalSoldValue * detail.commissionPercentage) / 100).toFixed(2)
                        : (totalSoldValue - (totalSoldValue * detail.commissionPercentage) / 100).toFixed(2)}
                    </div>
                  </div>
                </div>
              </TabsContent>

              {/* ABA 3: DOCUMENTOS FISCAIS */}
              <TabsContent value="fiscal" className="space-y-3 pt-2 text-xs">
                <div className="p-4 border rounded-xl bg-card space-y-3">
                  <div className="font-semibold text-sm flex items-center gap-1.5">
                    <ShieldCheck className="h-4 w-4 text-primary" />
                    Controle de Documentos Fiscais Vinculados
                  </div>
                  <div className="space-y-2 text-xs">
                    <div className="p-3 bg-muted/30 rounded-lg space-y-1">
                      <div className="text-muted-foreground text-[11px]">Chave de Acesso NF-e de Remessa/Entrada:</div>
                      <div className="font-mono font-semibold text-foreground break-all">
                        {detail.fiscalDocumentKey || "Chave não informada na ativação"}
                      </div>
                    </div>
                    <div className="grid grid-cols-2 gap-3 text-muted-foreground text-[11px]">
                      <div>
                        Status da NF-e:{" "}
                        <strong className="text-foreground">{detail.fiscalStatus}</strong>
                      </div>
                      <div>
                        Natureza da Operação:{" "}
                        <strong className="text-foreground">
                          {detail.modality === "INBOUND_CONSIGNMENT" ? "Entrada de Consignação Mercantil" : "Remessa de Consignação Mercantil"}
                        </strong>
                      </div>
                    </div>
                  </div>
                </div>
              </TabsContent>

              {/* ABA 4: AUDITORIA / TIMELINE */}
              <TabsContent value="timeline" className="space-y-3 pt-2">
                <div className="relative pl-6 border-l-2 border-muted space-y-4">
                  {detail.events.map(e => (
                    <div key={e.id} className="relative text-xs">
                      <div className="absolute -left-[31px] top-0.5 h-3.5 w-3.5 rounded-full border-2 border-background bg-primary" />
                      <div className="flex items-center justify-between text-muted-foreground text-[11px]">
                        <span className="font-bold text-foreground">{e.eventType}</span>
                        <span>{format(new Date(e.createdAt), "dd/MM/yyyy HH:mm", { locale: ptBR })}</span>
                      </div>
                      <div className="text-foreground mt-0.5">{e.description}</div>
                    </div>
                  ))}
                </div>
              </TabsContent>
            </Tabs>
          </div>
        )}
      </SheetContent>
    </Sheet>
  );
}
