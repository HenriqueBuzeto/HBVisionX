"use client";

import { useMemo } from "react";
import { format } from "date-fns";
import { ptBR } from "date-fns/locale";
import {
  FileText,
  User,
  Store,
  Calendar,
  AlertCircle,
  Clock,
  ShieldCheck,
  CheckCircle2,
  XCircle,
  ArrowDownLeft,
  ShoppingBag,
  Send,
  Ban
} from "lucide-react";

import { Sheet, SheetContent, SheetHeader, SheetTitle, SheetDescription } from "@/components/ui/sheet";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useOpticalConditionalDetail, OpticalConditionalDetail } from "@/hooks/useOpticalConditionals";

interface ConditionalDetailDrawerProps {
  conditionalId: string | null;
  onClose: () => void;
  onDispatch: (c: OpticalConditionalDetail) => void;
  onReturn: (c: OpticalConditionalDetail) => void;
  onConvert: (c: OpticalConditionalDetail) => void;
  onCancel: (c: OpticalConditionalDetail) => void;
}

export function ConditionalDetailDrawer({
  conditionalId,
  onClose,
  onDispatch,
  onReturn,
  onConvert,
  onCancel
}: ConditionalDetailDrawerProps) {
  const { data: detail, isLoading } = useOpticalConditionalDetail(conditionalId);

  const getStatusBadge = (status: string) => {
    switch (status) {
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
        return <Badge variant="secondary">Totalmente Devolvido</Badge>;
      case "CANCELLED":
        return <Badge variant="destructive">Cancelado</Badge>;
      case "OVERDUE":
        return <Badge className="bg-red-600 hover:bg-red-700">Prazo Vencido</Badge>;
      default:
        return <Badge variant="outline">{status}</Badge>;
    }
  };

  return (
    <Sheet open={!!conditionalId} onOpenChange={open => !open && onClose()}>
      <SheetContent className="sm:max-w-2xl w-full overflow-y-auto">
        <SheetHeader className="border-b pb-4">
          <div className="flex items-center justify-between">
            <div className="space-y-1">
              <SheetTitle className="text-xl font-bold flex items-center gap-2">
                <FileText className="h-5 w-5 text-primary" />
                {detail?.conditionalNumber || "Carregando..."}
              </SheetTitle>
              <SheetDescription>
                Rastreabilidade de armações, saldo físico e auditoria contábil
              </SheetDescription>
            </div>
            {detail && getStatusBadge(detail.status)}
          </div>
        </SheetHeader>

        {isLoading || !detail ? (
          <div className="p-8 text-center text-sm text-muted-foreground">
            Carregando detalhes da condicional...
          </div>
        ) : (
          <div className="space-y-6 py-4">
            {/* Action Bar Contextual */}
            <div className="flex flex-wrap items-center gap-2 p-3 bg-muted/40 rounded-lg border">
              {detail.status === "DRAFT" && (
                <>
                  <Button size="sm" onClick={() => onDispatch(detail)} className="bg-blue-600 hover:bg-blue-700">
                    <Send className="h-3.5 w-3.5 mr-1.5" />
                    Despachar com Termo
                  </Button>
                  <Button size="sm" variant="outline" onClick={() => onCancel(detail)} className="text-destructive">
                    <Ban className="h-3.5 w-3.5 mr-1.5" />
                    Cancelar Condicional
                  </Button>
                </>
              )}

              {(detail.status === "OUT_WITH_CUSTOMER" ||
                detail.status === "PARTIALLY_RETURNED" ||
                detail.status === "PARTIALLY_CONVERTED") && (
                <>
                  <Button size="sm" variant="outline" onClick={() => onReturn(detail)}>
                    <ArrowDownLeft className="h-3.5 w-3.5 mr-1.5 text-orange-600" />
                    Registrar Devolução
                  </Button>
                  <Button size="sm" onClick={() => onConvert(detail)} className="bg-emerald-600 hover:bg-emerald-700">
                    <ShoppingBag className="h-3.5 w-3.5 mr-1.5" />
                    Converter em Venda
                  </Button>
                </>
              )}
            </div>

            {/* Informações Principais */}
            <div className="grid grid-cols-2 md:grid-cols-3 gap-4 text-xs">
              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <User className="h-3.5 w-3.5 text-primary" />
                  Cliente
                </div>
                <div className="font-semibold text-foreground mt-1 truncate">{detail.customerName}</div>
                <div className="text-[11px] text-muted-foreground">
                  CPF: {detail.customerDocument || "N/A"}
                </div>
              </div>

              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <Store className="h-3.5 w-3.5 text-primary" />
                  Filial & Depósito
                </div>
                <div className="font-semibold text-foreground mt-1 truncate">{detail.branchName}</div>
                <div className="text-[11px] text-muted-foreground truncate">{detail.warehouseName}</div>
              </div>

              <div className="p-3 bg-muted/20 border rounded-lg">
                <div className="text-muted-foreground flex items-center gap-1 font-medium">
                  <Calendar className="h-3.5 w-3.5 text-primary" />
                  Vencimento
                </div>
                <div className="font-semibold text-foreground mt-1">
                  {format(new Date(detail.dueDate), "dd/MM/yyyy")}
                </div>
                <div className="text-[11px] text-muted-foreground">
                  Despacho: {detail.dispatchedAt ? format(new Date(detail.dispatchedAt), "dd/MM/yyyy HH:mm") : "Pendente"}
                </div>
              </div>
            </div>

            {/* Enquadramento Fiscal e Termo */}
            <div className="p-3 bg-muted/30 border rounded-lg text-xs space-y-2">
              <div className="flex items-center justify-between">
                <div className="font-semibold flex items-center gap-1.5">
                  <ShieldCheck className="h-4 w-4 text-primary" />
                  Enquadramento Fiscal
                </div>
                <Badge variant="outline">{detail.fiscalFramework}</Badge>
              </div>
              <div className="grid grid-cols-2 gap-2 text-muted-foreground text-[11px]">
                <div>Status Fiscal: <strong className="text-foreground">{detail.fiscalStatus}</strong></div>
                <div>Chave NF-e: <strong className="text-foreground">{detail.fiscalDocumentKey || "Dispensada"}</strong></div>
                <div>Termo Assinado: <strong className="text-foreground">{detail.termAcceptedHash ? "Sim (Válido)" : "Pendente"}</strong></div>
                <div>Aceite em: <strong className="text-foreground">{detail.termAcceptedAt ? format(new Date(detail.termAcceptedAt), "dd/MM/yyyy HH:mm") : "-"}</strong></div>
              </div>
            </div>

            {/* Tabs de Itens e Eventos de Auditoria */}
            <Tabs defaultValue="items" className="w-full">
              <TabsList className="grid w-full grid-cols-2">
                <TabsTrigger value="items">Armações ({detail.items.length})</TabsTrigger>
                <TabsTrigger value="timeline">Linha do Tempo ({detail.events.length})</TabsTrigger>
              </TabsList>

              <TabsContent value="items" className="space-y-3 pt-2">
                <div className="border rounded-lg overflow-hidden">
                  <Table>
                    <TableHeader>
                      <TableRow className="text-xs">
                        <TableHead>Armação / SKU</TableHead>
                        <TableHead className="text-center">Entregue</TableHead>
                        <TableHead className="text-center">Devolvido</TableHead>
                        <TableHead className="text-center">Vendido</TableHead>
                        <TableHead className="text-center">Avariado</TableHead>
                        <TableHead className="text-right">Ref. Unit.</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {detail.items.map(item => (
                        <TableRow key={item.id} className="text-xs">
                          <TableCell>
                            <div className="font-semibold">{item.productName}</div>
                            <div className="text-[11px] text-muted-foreground">SKU: {item.productSku || "N/A"}</div>
                            {item.returnInspectionNotes && (
                              <div className="text-[10px] text-amber-700 dark:text-amber-300 italic mt-0.5">
                                Nota inspeção: {item.returnInspectionNotes}
                              </div>
                            )}
                          </TableCell>
                          <TableCell className="text-center font-bold">{item.deliveredQuantity}</TableCell>
                          <TableCell className="text-center text-emerald-600 font-medium">{item.returnedQuantity}</TableCell>
                          <TableCell className="text-center text-indigo-600 font-medium">{item.convertedQuantity}</TableCell>
                          <TableCell className="text-center text-red-600 font-medium">{item.damagedQuantity}</TableCell>
                          <TableCell className="text-right">R$ {item.referencePrice.toFixed(2)}</TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </div>
              </TabsContent>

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
