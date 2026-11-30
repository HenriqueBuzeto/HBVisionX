"use client";

import { useState, use } from "react";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { toast } from "sonner";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import {
  Printer,
  FileText,
  Clock,
  User,
  Phone,
  Building2,
  CheckCircle2,
  AlertTriangle,
  FileBox,
  Eye,
  ShieldCheck,
  History,
  ShoppingCart
} from "lucide-react";
import Link from "next/link";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

function formatCurrency(val: number) {
  return val.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function formatDate(dateStr?: string | null) {
  if (!dateStr) return "—";
  return new Date(dateStr).toLocaleDateString("pt-BR");
}

export default function OpticalServiceOrderDetailPage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  const [activeTab, setActiveTab] = useState("overview");
  const branchId = "00000000-0000-0000-0000-000000000000";

  const { data: os, isLoading } = useQuery<OpticalServiceOrderDetail>({
    queryKey: ["optical-os-detail", branchId, params.id],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail>(`/api/v1/branches/${branchId}/optical-service-orders/${params.id}`);
    }
  });

  if (isLoading) {
    return <div className="p-8 text-center text-muted-foreground">Carregando detalhes da Ordem de Serviço...</div>;
  }

  if (!os) {
    return <div className="p-8 text-center text-red-600">Ordem de Serviço não encontrada.</div>;
  }

  return (
    <div className="space-y-6 p-8 pt-6">
      {/* Header Operational Compact Bar */}
      <Card className="p-6 border-border/60 bg-card/60 backdrop-blur-sm">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="space-y-1">
            <div className="flex items-center gap-3">
              <h1 className="text-2xl font-bold font-mono tracking-tight text-foreground">OS #{os.orderNumber}</h1>
              <Badge variant="outline" className="bg-amber-500/10 text-amber-700 dark:text-amber-300 border-amber-500/30">
                {os.status}
              </Badge>
              {os.saleId ? (
                <Badge className="bg-emerald-600 text-white">FATURADA (Sale #{os.saleId.slice(0, 8)})</Badge>
              ) : (
                <Badge variant="secondary" className="bg-zinc-200 text-zinc-800 dark:bg-zinc-800 dark:text-zinc-200">
                  NÃO FATURADA
                </Badge>
              )}
            </div>
            <div className="flex flex-wrap items-center gap-4 text-sm text-muted-foreground pt-1">
              <span className="flex items-center gap-1.5"><User className="h-4 w-4" /> <strong>{os.customer.name}</strong></span>
              <span className="flex items-center gap-1.5"><Phone className="h-4 w-4" /> {os.customer.document || "Contato registrado"}</span>
              <span className="flex items-center gap-1.5"><Building2 className="h-4 w-4" /> Vendedor: {os.seller.name}</span>
              <span className="flex items-center gap-1.5"><Clock className="h-4 w-4" /> Previsão: {formatDate(os.prescription?.prescriptionDate)}</span>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <Link href={`/api/v1/branches/${branchId}/optical-service-orders/${os.id}/pdf/technical`} target="_blank">
              <Button variant="outline" size="sm">
                <Printer className="mr-2 h-4 w-4" /> PDF Técnico (Lab)
              </Button>
            </Link>
            <Link href={`/api/v1/branches/${branchId}/optical-service-orders/${os.id}/pdf/customer`} target="_blank">
              <Button variant="outline" size="sm">
                <Printer className="mr-2 h-4 w-4" /> PDF Cliente
              </Button>
            </Link>
            {!os.saleId && (
              <Link href="/pdv/nfce" target="_blank">
                <Button size="sm" className="bg-amber-600 text-white hover:bg-amber-700">
                  <ShoppingCart className="mr-2 h-4 w-4" /> Puxar no Caixa
                </Button>
              </Link>
            )}
            {os.saleId && os.status === "READY_FOR_DELIVERY" && (
              <Button
                size="sm"
                className="bg-emerald-600 text-white hover:bg-emerald-700 font-bold shadow-md"
                onClick={async () => {
                  if (!confirm("Confirmar a entrega física desta Ordem de Serviço ao cliente? Esta ação não pode ser desfeita.")) return;
                  try {
                    const res = await fetch(`/api/v1/branches/${branchId}/optical-service-orders/${os.id}/transitions/deliver`, {
                      method: "POST",
                      headers: { "content-type": "application/json" },
                      body: JSON.stringify({ version: os.version })
                    });
                    if (!res.ok) {
                      const err = await res.json().catch(() => null);
                      throw new Error(err?.message || "Falha ao registrar entrega");
                    }
                    toast.success("Ordem de Serviço entregue ao cliente com sucesso!");
                    window.location.reload();
                  } catch (e: any) {
                    toast.error(e?.message || "Erro ao registrar entrega");
                  }
                }}
              >
                <CheckCircle2 className="mr-2 h-4 w-4" /> Registrar Entrega
              </Button>
            )}
          </div>
        </div>
      </Card>

      {/* Summary KPI Cards */}
      <div className="grid grid-cols-2 gap-4 md:grid-cols-4">
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Valor Líquido Comercial</p>
          <p className="mt-1 text-2xl font-bold font-mono text-foreground">{formatCurrency(os.netAmount ?? 0)}</p>
          <p className="text-xs text-muted-foreground mt-0.5">Versão Comercial #{os.commercialSnapshotVersion ?? 1}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Estágio Operacional</p>
          <p className="mt-1 text-lg font-bold text-foreground">{os.operationalGroup || os.status}</p>
          <p className="text-xs text-muted-foreground mt-0.5">Lab: {os.labTracking?.externalOrderNumber || "Interno"}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Previsão de Entrega</p>
          <p className="mt-1 text-lg font-bold text-foreground">{formatDate(os.prescription?.prescriptionDate)}</p>
          <p className="text-xs text-muted-foreground mt-0.5">{os.isOverdue ? "EM ATRASO" : "No prazo"}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">Situação Financeira</p>
          <p className="mt-1 text-lg font-bold text-foreground">{os.saleId ? "Faturada" : "Aguardando Caixa"}</p>
          <p className="text-xs text-muted-foreground mt-0.5">Sem duplicidade de baixa</p>
        </Card>
      </div>

      {/* Workspace Tabs Composition */}
      <Tabs value={activeTab} onValueChange={setActiveTab} className="w-full space-y-4">
        <TabsList className="bg-muted/50 p-1">
          <TabsTrigger value="overview">Visão Geral</TabsTrigger>
          <TabsTrigger value="rx">Receita & Medidas</TabsTrigger>
          <TabsTrigger value="products">Produtos & Serviços ({os.items?.length ?? 0})</TabsTrigger>
          <TabsTrigger value="lab">Laboratório & Inspeções</TabsTrigger>
          <TabsTrigger value="timeline">Timeline ({os.timeline?.length ?? 0})</TabsTrigger>
          <TabsTrigger value="files">Arquivos & Anexos</TabsTrigger>
        </TabsList>

        {/* Tab 1: Visão Geral */}
        <TabsContent value="overview">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Resumo do Atendimento Óptico</h3>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              <div className="space-y-2">
                <p className="text-sm font-semibold text-muted-foreground uppercase tracking-wide">Cliente & Origem</p>
                <div className="rounded-lg bg-muted/40 p-4 space-y-1">
                  <p className="font-bold text-foreground">{os.customer.name}</p>
                  <p className="text-sm text-muted-foreground">Documento: {os.customer.document || "Não informado"}</p>
                  <p className="text-sm text-muted-foreground">Origem: Atendimento Balcão (Draft #{os.originDraftId?.slice(0, 8) || "N/A"})</p>
                </div>
              </div>
              <div className="space-y-2">
                <p className="text-sm font-semibold text-muted-foreground uppercase tracking-wide">Armação & Lentes</p>
                <div className="rounded-lg bg-muted/40 p-4 space-y-1">
                  <p className="font-bold text-foreground">Armação: {os.frame?.brand || "N/A"} - {os.frame?.model || "Própria"}</p>
                  <p className="text-sm text-muted-foreground">Lentes Registradas: {os.lenses?.length ?? 0} especificação(ões)</p>
                  <p className="text-sm text-muted-foreground">Medida A/B/DBL: {os.frame?.measureA ?? 0}/{os.frame?.measureB ?? 0}/{os.frame?.dbl ?? 0} mm</p>
                </div>
              </div>
            </div>
          </Card>
        </TabsContent>

        {/* Tab 2: Receita & Medidas */}
        <TabsContent value="rx">
          <Card className="p-6 border-border/60 bg-card/60 space-y-6">
            <div className="flex items-center justify-between">
              <h3 className="text-lg font-bold text-foreground">Prescrição Óptica (OD / OE)</h3>
              <Badge variant="outline"><ShieldCheck className="mr-1 h-3.5 w-3.5" /> Prescription Snapshot Imutável</Badge>
            </div>

            <Table>
              <TableHeader className="bg-muted/40">
                <TableRow>
                  <TableHead>Olho</TableHead>
                  <TableHead>Esférico</TableHead>
                  <TableHead>Cilíndrico</TableHead>
                  <TableHead>Eixo</TableHead>
                  <TableHead>Adição</TableHead>
                  <TableHead>Prisma</TableHead>
                  <TableHead>Base Prisma</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow>
                  <TableCell className="font-bold">OD (Olho Direito)</TableCell>
                  <TableCell>{os.prescription?.rightEye?.sphere ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.cylinder ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.axis ?? "—"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.addition ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.prismHorizontal ?? "—"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.prismHorizontalBase ?? "—"}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell className="font-bold">OE (Olho Esquerdo)</TableCell>
                  <TableCell>{os.prescription?.leftEye?.sphere ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.cylinder ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.axis ?? "—"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.addition ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.prismHorizontal ?? "—"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.prismHorizontalBase ?? "—"}</TableCell>
                </TableRow>
              </TableBody>
            </Table>

            <div className="grid grid-cols-2 md:grid-cols-4 gap-4 pt-4 border-t border-border">
              <div><p className="text-xs text-muted-foreground font-semibold">DNP OD</p><p className="text-lg font-bold">{os.measurements?.dnpRight ?? 0} mm</p></div>
              <div><p className="text-xs text-muted-foreground font-semibold">DNP OE</p><p className="text-lg font-bold">{os.measurements?.dnpLeft ?? 0} mm</p></div>
              <div><p className="text-xs text-muted-foreground font-semibold">Altura OD</p><p className="text-lg font-bold">{os.measurements?.rightHeight ?? 0} mm</p></div>
              <div><p className="text-xs text-muted-foreground font-semibold">Altura OE</p><p className="text-lg font-bold">{os.measurements?.leftHeight ?? 0} mm</p></div>
            </div>
          </Card>
        </TabsContent>

        {/* Tab 3: Produtos & Serviços */}
        <TabsContent value="products">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Itens Comerciais da OS</h3>
            <Table>
              <TableHeader className="bg-muted/40">
                <TableRow>
                  <TableHead>Tipo Semântico</TableHead>
                  <TableHead>Descrição</TableHead>
                  <TableHead>SKU / Marca</TableHead>
                  <TableHead className="text-right">Qtd</TableHead>
                  <TableHead className="text-right">Preço Bruto</TableHead>
                  <TableHead className="text-right">Desconto</TableHead>
                  <TableHead className="text-right">Preço Líquido</TableHead>
                  <TableHead className="text-center">Reserva Estoque</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {os.items?.map((item) => (
                  <TableRow key={item.id}>
                    <TableCell><Badge variant="outline" className="font-mono text-xs">{item.itemType}</Badge></TableCell>
                    <TableCell className="font-medium">{item.descriptionSnapshot}</TableCell>
                    <TableCell className="text-xs text-muted-foreground">{item.skuSnapshot || item.brandSnapshot || "—"}</TableCell>
                    <TableCell className="text-right font-mono">{item.quantity}</TableCell>
                    <TableCell className="text-right font-mono">{formatCurrency(item.grossUnitPrice)}</TableCell>
                    <TableCell className="text-right font-mono">{formatCurrency(item.itemDiscountAmount + item.allocatedOrderDiscountAmount)}</TableCell>
                    <TableCell className="text-right font-mono font-bold">{formatCurrency(item.netLineTotal)}</TableCell>
                    <TableCell className="text-center">
                      {item.requiresStockReservation ? (
                        <Badge className="bg-blue-600 text-white">RESERVADO</Badge>
                      ) : (
                        <Badge variant="ghost" className="text-muted-foreground">Sem reserva local</Badge>
                      )}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Card>
        </TabsContent>

        {/* Tab 4: Laboratório */}
        <TabsContent value="lab">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Acompanhamento de Montagem & Inspeção</h3>
            <p className="text-sm text-muted-foreground">Inspeções registradas: {os.inspections?.length ?? 0} | Retrabalhos (Remakes): {os.remakes?.length ?? 0}</p>
          </Card>
        </TabsContent>

        {/* Tab 5: Timeline */}
        <TabsContent value="timeline">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Histórico Operacional Append-Only</h3>
            <div className="space-y-3">
              {os.timeline?.map((evt) => (
                <div key={evt.id} className="flex items-start gap-3 border-l-2 border-primary/40 pl-4 py-1">
                  <div className="flex-1">
                    <p className="text-sm font-bold text-foreground">{evt.reason}</p>
                    <p className="text-xs text-muted-foreground">{new Date(evt.occurredAt).toLocaleString("pt-BR")}</p>
                    {evt.metadataJson && (
                      <pre className="mt-1 text-[11px] font-mono bg-muted/40 p-2 rounded max-h-24 overflow-x-auto text-muted-foreground">
                        {evt.metadataJson}
                      </pre>
                    )}
                  </div>
                </div>
              ))}
            </div>
          </Card>
        </TabsContent>

        {/* Tab 6: Arquivos */}
        <TabsContent value="files">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4 text-center text-muted-foreground">
            <FileBox className="mx-auto h-12 w-12 text-muted-foreground/60" />
            <p>Nenhum anexo registrado para esta OS (fotos da receita ou pedido lab).</p>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}
