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
import { OSPrintModal } from "@/components/optical/print/OSPrintModal";

function formatCurrency(val: number) {
  return val.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function formatDate(dateStr?: string | null) {
  if (!dateStr) return "â€”";
  return new Date(dateStr).toLocaleDateString("pt-BR");
}

export default function OpticalServiceOrderDetailPage(props: { params: Promise<{ id: string }> }) {
  const params = use(props.params);
  const [activeTab, setActiveTab] = useState("overview");
  const [remakeModalOpen, setRemakeModalOpen] = useState(false);
  const [remakeReason, setRemakeReason] = useState("MONT_ERRO");
  const [remakeResponsible, setRemakeResponsible] = useState("STORE");
  const [remakeMaterialSource, setRemakeMaterialSource] = useState("STORE");
  const [remakeCost, setRemakeCost] = useState(0);
  const [remakeNotes, setRemakeNotes] = useState("");
  const [submittingRemake, setSubmittingRemake] = useState(false);

  const { id } = params;
  const branchId = "00000000-0000-0000-0000-000000000000";

  const { data: os, isLoading, refetch: refetchOs } = useQuery<OpticalServiceOrderDetail>({
    queryKey: ["optical-os-detail", branchId, id],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail>(`/api/v1/branches/${branchId}/optical-service-orders/${id}`);
    }
  });

  if (isLoading) {
    return <div className="p-8 text-center text-muted-foreground">Carregando detalhes da Ordem de ServiÃ§o...</div>;
  }

  if (!os) {
    return <div className="p-8 text-center text-red-600">Ordem de ServiÃ§o nÃ£o encontrada.</div>;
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
                  NÃƒO FATURADA
                </Badge>
              )}
            </div>
            <div className="flex flex-wrap items-center gap-4 text-sm text-muted-foreground pt-1">
              <span className="flex items-center gap-1.5"><User className="h-4 w-4" /> <strong>{os.customer.name}</strong></span>
              <span className="flex items-center gap-1.5"><Phone className="h-4 w-4" /> {os.customer.document || "Contato registrado"}</span>
              <span className="flex items-center gap-1.5"><Building2 className="h-4 w-4" /> Vendedor: {os.seller.name}</span>
              <span className="flex items-center gap-1.5"><Clock className="h-4 w-4" /> PrevisÃ£o: {formatDate(os.prescription?.prescriptionDate)}</span>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <OSPrintModal
              os={os}
              triggerButton={
                <Button variant="default" size="sm" className="bg-primary text-primary-foreground font-bold shadow-sm">
                  <Printer className="mr-2 h-4 w-4" /> Imprimir OS (Bancada/Lab)
                </Button>
              }
            />
            <Link href={`/comercial/ordens-servico/${os.id}/imprimir`} target="_blank">
              <Button variant="outline" size="sm">
                <FileText className="mr-2 h-4 w-4" /> Guia de ImpressÃ£o
              </Button>
            </Link>
            <Link href={`/api/v1/branches/${branchId}/optical-service-orders/${os.id}/pdf/technical`} target="_blank">
              <Button variant="outline" size="sm">
                PDF TÃ©cnico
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
                  if (!confirm("Confirmar a entrega fÃ­sica desta Ordem de ServiÃ§o ao cliente? Esta aÃ§Ã£o nÃ£o pode ser desfeita.")) return;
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
                    toast.success("Ordem de ServiÃ§o entregue ao cliente com sucesso!");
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
          <p className="text-xs font-medium text-muted-foreground">Valor LÃ­quido Comercial</p>
          <p className="mt-1 text-2xl font-bold font-mono text-foreground">{formatCurrency(os.netAmount ?? 0)}</p>
          <p className="text-xs text-muted-foreground mt-0.5">VersÃ£o Comercial #{os.commercialSnapshotVersion ?? 1}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">EstÃ¡gio Operacional</p>
          <p className="mt-1 text-lg font-bold text-foreground">{os.operationalGroup || os.status}</p>
          <p className="text-xs text-muted-foreground mt-0.5">Lab: {os.labTracking?.externalOrderNumber || "Interno"}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">PrevisÃ£o de Entrega</p>
          <p className="mt-1 text-lg font-bold text-foreground">{formatDate(os.prescription?.prescriptionDate)}</p>
          <p className="text-xs text-muted-foreground mt-0.5">{os.isOverdue ? "EM ATRASO" : "No prazo"}</p>
        </Card>
        <Card className="p-4 border-border/60 bg-card/60 backdrop-blur-sm">
          <p className="text-xs font-medium text-muted-foreground">SituaÃ§Ã£o Financeira</p>
          <p className="mt-1 text-lg font-bold text-foreground">{os.saleId ? "Faturada" : "Aguardando Caixa"}</p>
          <p className="text-xs text-muted-foreground mt-0.5">Sem duplicidade de baixa</p>
        </Card>
      </div>

      {/* Workspace Tabs Composition */}
      <Tabs value={activeTab} onValueChange={setActiveTab} className="w-full space-y-4">
        <TabsList className="bg-muted/50 p-1">
          <TabsTrigger value="overview">VisÃ£o Geral</TabsTrigger>
          <TabsTrigger value="rx">Receita & Medidas</TabsTrigger>
          <TabsTrigger value="products">Produtos & ServiÃ§os ({os.items?.length ?? 0})</TabsTrigger>
          <TabsTrigger value="lab">LaboratÃ³rio & InspeÃ§Ãµes</TabsTrigger>
          <TabsTrigger value="timeline">Timeline ({os.timeline?.length ?? 0})</TabsTrigger>
          <TabsTrigger value="files">Arquivos & Anexos</TabsTrigger>
        </TabsList>

        {/* Tab 1: VisÃ£o Geral */}
        <TabsContent value="overview">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Resumo do Atendimento Ã“ptico</h3>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              <div className="space-y-2">
                <p className="text-sm font-semibold text-muted-foreground uppercase tracking-wide">Cliente & Origem</p>
                <div className="rounded-lg bg-muted/40 p-4 space-y-1">
                  <p className="font-bold text-foreground">{os.customer.name}</p>
                  <p className="text-sm text-muted-foreground">Documento: {os.customer.document || "NÃ£o informado"}</p>
                  <p className="text-sm text-muted-foreground">Origem: Atendimento BalcÃ£o (Draft #{os.originDraftId?.slice(0, 8) || "N/A"})</p>
                </div>
              </div>
              <div className="space-y-2">
                <p className="text-sm font-semibold text-muted-foreground uppercase tracking-wide">ArmaÃ§Ã£o & Lentes</p>
                <div className="rounded-lg bg-muted/40 p-4 space-y-1">
                  <p className="font-bold text-foreground">ArmaÃ§Ã£o: {os.frame?.brand || "N/A"} - {os.frame?.model || "PrÃ³pria"}</p>
                  <p className="text-sm text-muted-foreground">Lentes Registradas: {os.lenses?.length ?? 0} especificaÃ§Ã£o(Ãµes)</p>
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
              <h3 className="text-lg font-bold text-foreground">PrescriÃ§Ã£o Ã“ptica (OD / OE)</h3>
              <Badge variant="outline"><ShieldCheck className="mr-1 h-3.5 w-3.5" /> Prescription Snapshot ImutÃ¡vel</Badge>
            </div>

            <Table>
              <TableHeader className="bg-muted/40">
                <TableRow>
                  <TableHead>Olho</TableHead>
                  <TableHead>EsfÃ©rico</TableHead>
                  <TableHead>CilÃ­ndrico</TableHead>
                  <TableHead>Eixo</TableHead>
                  <TableHead>AdiÃ§Ã£o</TableHead>
                  <TableHead>Prisma</TableHead>
                  <TableHead>Base Prisma</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                <TableRow>
                  <TableCell className="font-bold">OD (Olho Direito)</TableCell>
                  <TableCell>{os.prescription?.rightEye?.sphere ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.cylinder ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.axis ?? "â€”"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.addition ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.prismHorizontal ?? "â€”"}</TableCell>
                  <TableCell>{os.prescription?.rightEye?.prismHorizontalBase ?? "â€”"}</TableCell>
                </TableRow>
                <TableRow>
                  <TableCell className="font-bold">OE (Olho Esquerdo)</TableCell>
                  <TableCell>{os.prescription?.leftEye?.sphere ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.cylinder ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.axis ?? "â€”"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.addition ?? "0,00"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.prismHorizontal ?? "â€”"}</TableCell>
                  <TableCell>{os.prescription?.leftEye?.prismHorizontalBase ?? "â€”"}</TableCell>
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

        {/* Tab 3: Produtos & ServiÃ§os */}
        <TabsContent value="products">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">Itens Comerciais da OS</h3>
            <Table>
              <TableHeader className="bg-muted/40">
                <TableRow>
                  <TableHead>Tipo SemÃ¢ntico</TableHead>
                  <TableHead>DescriÃ§Ã£o</TableHead>
                  <TableHead>SKU / Marca</TableHead>
                  <TableHead className="text-right">Qtd</TableHead>
                  <TableHead className="text-right">PreÃ§o Bruto</TableHead>
                  <TableHead className="text-right">Desconto</TableHead>
                  <TableHead className="text-right">PreÃ§o LÃ­quido</TableHead>
                  <TableHead className="text-center">Reserva Estoque</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {os.items?.map((item) => (
                  <TableRow key={item.id}>
                    <TableCell><Badge variant="outline" className="font-mono text-xs">{item.itemType}</Badge></TableCell>
                    <TableCell className="font-medium">{item.descriptionSnapshot}</TableCell>
                    <TableCell className="text-xs text-muted-foreground">{item.skuSnapshot || item.brandSnapshot || "â€”"}</TableCell>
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

        {/* Tab 4: LaboratÃ³rio */}
        <TabsContent value="lab">
          <Card className="p-6 border-border/60 bg-card/60 space-y-6">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="text-lg font-bold text-foreground">Acompanhamento de Montagem, InspeÃ§Ãµes & RefaÃ§Ãµes (Remakes)</h3>
                <p className="text-sm text-muted-foreground">InspeÃ§Ãµes registradas: {os.inspections?.length ?? 0} | RefaÃ§Ãµes efetuadas: {os.remakes?.length ?? 0}</p>
              </div>
              <Button 
                variant="outline" 
                className="border-amber-500/40 text-amber-600 hover:bg-amber-500/10"
                onClick={() => setRemakeModalOpen(true)}
              >
                <AlertTriangle className="h-4 w-4 mr-2" />
                Registrar RefaÃ§Ã£o de LaboratÃ³rio
              </Button>
            </div>

            {/* InspeÃ§Ãµes Anteriores */}
            <div className="space-y-3">
              <h4 className="text-sm font-semibold text-foreground uppercase tracking-wider">HistÃ³rico de InspeÃ§Ãµes de Qualidade</h4>
              {(!os.inspections || os.inspections.length === 0) ? (
                <p className="text-sm text-muted-foreground italic">Nenhuma inspeÃ§Ã£o de laboratÃ³rio registrada atÃ© o momento.</p>
              ) : (
                <div className="grid gap-3">
                  {os.inspections.map((insp) => (
                    <div key={insp.id} className="p-3 bg-muted/20 border border-border/40 rounded-lg flex items-center justify-between">
                      <div>
                        <span className="font-semibold text-sm">Tentativa #{insp.attemptNumber}</span>
                        <Badge className="ml-2" variant={insp.outcome === "APPROVED" ? "default" : "destructive"}>
                          {insp.outcome === "APPROVED" ? "Aprovado" : insp.outcome === "REMAKE_REQUIRED" ? "RefaÃ§Ã£o NecessÃ¡ria" : "Problema Encontrado"}
                        </Badge>
                        {insp.notes && <p className="text-xs text-muted-foreground mt-1">{insp.notes}</p>}
                      </div>
                      <span className="text-xs text-muted-foreground">{new Date(insp.inspectedAt).toLocaleString("pt-BR")}</span>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* RefaÃ§Ãµes / Retrabalhos */}
            <div className="space-y-3 pt-4 border-t border-border/40">
              <h4 className="text-sm font-semibold text-foreground uppercase tracking-wider">RefaÃ§Ãµes Registradas (Remakes & Kardex)</h4>
              {(!os.remakes || os.remakes.length === 0) ? (
                <p className="text-sm text-muted-foreground italic">Nenhuma refaÃ§Ã£o registrada para esta Ordem de ServiÃ§o.</p>
              ) : (
                <div className="grid gap-3">
                  {os.remakes.map((remake) => (
                    <div key={remake.id} className="p-4 bg-amber-500/5 border border-amber-500/20 rounded-lg space-y-2">
                      <div className="flex items-center justify-between">
                        <div className="flex items-center gap-2">
                          <Badge variant="outline" className="border-amber-500/40 text-amber-600 font-mono">
                            RefaÃ§Ã£o #{remake.sequence}
                          </Badge>
                          <span className="font-semibold text-sm text-foreground">Motivo: {remake.reasonCode}</span>
                        </div>
                        <span className="text-xs text-muted-foreground">{new Date(remake.createdAt).toLocaleString("pt-BR")}</span>
                      </div>
                      <div className="grid grid-cols-2 md:grid-cols-4 gap-2 text-xs text-muted-foreground">
                        <div>
                          <span className="font-medium text-foreground">ResponsÃ¡vel:</span> {remake.responsibleParty}
                        </div>
                        <div>
                          <span className="font-medium text-foreground">AtribuÃ­do a:</span> {remake.costAssignedTo || "Loja"}
                        </div>
                        <div>
                          <span className="font-medium text-foreground">Custo Adicional:</span> {formatCurrency(remake.additionalCost)}
                        </div>
                        <div>
                          <span className="font-medium text-foreground">InspeÃ§Ã£o Origem:</span> {remake.inspectionId ? "Sim" : "Direto"}
                        </div>
                      </div>
                      {remake.notes && (
                        <p className="text-xs text-muted-foreground bg-muted/30 p-2 rounded">
                          {remake.notes}
                        </p>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Modal de Nova RefaÃ§Ã£o */}
            {remakeModalOpen && (
              <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-xs flex items-center justify-center p-4">
                <Card className="max-w-lg w-full p-6 space-y-4 bg-background border-border shadow-2xl">
                  <div className="flex items-center justify-between border-b pb-3">
                    <h3 className="font-bold text-lg text-foreground">Registrar RefaÃ§Ã£o de LaboratÃ³rio (Remake)</h3>
                    <Button variant="ghost" size="sm" onClick={() => setRemakeModalOpen(false)}>âœ•</Button>
                  </div>
                  <div className="space-y-3 text-sm">
                    <div>
                      <label className="font-medium text-xs text-muted-foreground">Motivo da RefaÃ§Ã£o</label>
                      <select 
                        className="w-full mt-1 p-2 border border-border rounded bg-background text-foreground"
                        value={remakeReason} 
                        onChange={(e) => setRemakeReason(e.target.value)}
                      >
                        <option value="MONT_ERRO">Erro de Montagem na Loja</option>
                        <option value="LAB_ERRO">Erro de FabricaÃ§Ã£o do LaboratÃ³rio</option>
                        <option value="LENS_QUEBRA">Quebra de Lente no Corte/Montagem</option>
                        <option value="LENS_DEFEITO">Defeito de FabricaÃ§Ã£o (Garantia)</option>
                        <option value="RECEITA_ALT">AlteraÃ§Ã£o de Receita MÃ©dica</option>
                        <option value="MEDICAO_ERRO">Erro de MediÃ§Ã£o Ã“ptica (DNP/Altura)</option>
                        <option value="FRAME_QUEBRA">ArmaÃ§Ã£o Danificada na Montagem</option>
                      </select>
                    </div>

                    <div>
                      <label className="font-medium text-xs text-muted-foreground">Responsabilidade pelo Custo</label>
                      <select 
                        className="w-full mt-1 p-2 border border-border rounded bg-background text-foreground"
                        value={remakeResponsible} 
                        onChange={(e) => setRemakeResponsible(e.target.value)}
                      >
                        <option value="STORE">Loja (Ã“tica assume custo e baixa do estoque)</option>
                        <option value="LAB">LaboratÃ³rio (Garantia/Fornecido pelo Lab)</option>
                        <option value="CUSTOMER">Cliente (CobranÃ§a autorizada)</option>
                        <option value="CLINIC">ClÃ­nica / MÃ©dico</option>
                      </select>
                    </div>

                    <div className="grid grid-cols-2 gap-3">
                      <div>
                        <label className="font-medium text-xs text-muted-foreground">Origem do Material Novo</label>
                        <select 
                          className="w-full mt-1 p-2 border border-border rounded bg-background text-foreground"
                          value={remakeMaterialSource} 
                          onChange={(e) => setRemakeMaterialSource(e.target.value)}
                        >
                          <option value="STORE">Estoque PrÃ³prio da Loja (Kardex)</option>
                          <option value="LAB">Fornecido pelo LaboratÃ³rio (Sem baixa)</option>
                          <option value="CUSTOMER">Trazido pelo Cliente</option>
                        </select>
                      </div>
                      <div>
                        <label className="font-medium text-xs text-muted-foreground">Custo Adicional (R$)</label>
                        <input 
                          type="number" 
                          step="0.01" 
                          className="w-full mt-1 p-2 border border-border rounded bg-background text-foreground"
                          value={remakeCost}
                          onChange={(e) => setRemakeCost(Number(e.target.value))}
                        />
                      </div>
                    </div>

                    <div>
                      <label className="font-medium text-xs text-muted-foreground">ObservaÃ§Ãµes TÃ©cnicas</label>
                      <textarea 
                        className="w-full mt-1 p-2 border border-border rounded bg-background text-foreground text-xs" 
                        rows={2}
                        value={remakeNotes}
                        onChange={(e) => setRemakeNotes(e.target.value)}
                        placeholder="Detalhes da ocorrÃªncia de laboratÃ³rio..."
                      />
                    </div>
                  </div>
                  <div className="flex items-center justify-end gap-2 pt-3 border-t">
                    <Button variant="outline" onClick={() => setRemakeModalOpen(false)} disabled={submittingRemake}>
                      Cancelar
                    </Button>
                    <Button 
                      className="bg-amber-600 hover:bg-amber-700 text-white"
                      disabled={submittingRemake}
                      onClick={async () => {
                        setSubmittingRemake(true);
                        try {
                          const payload = {
                            version: os.version,
                            sequence: (os.remakes?.length ?? 0) + 1,
                            reasonCode: remakeReason,
                            responsibleParty: remakeResponsible,
                            costAssignedTo: remakeResponsible === "STORE" ? "Loja" : remakeResponsible === "LAB" ? "LaboratÃ³rio" : "Cliente",
                            additionalCost: remakeCost,
                            notes: remakeNotes,
                            materialsToConsume: remakeMaterialSource === "STORE" && (os.items?.[0] as any)?.productId ? [
                              {
                                productId: (os.items[0] as any).productId,
                                productVariantId: (os.items[0] as any).variantId ?? null,
                                quantity: 1,
                                itemType: "LENS",
                                materialSource: "STORE"
                              }
                            ] : []
                          };

                          await apiFetch(`/api/v1/branches/${branchId}/optical-service-orders/${id}/remakes`, {
                            method: "POST",
                            body: JSON.stringify(payload)
                          });

                          toast.success("RefaÃ§Ã£o de laboratÃ³rio registrada com sucesso!");
                          setRemakeModalOpen(false);
                          refetchOs();
                        } catch (err: any) {
                          toast.error(err.message || "Erro ao registrar refaÃ§Ã£o.");
                        } finally {
                          setSubmittingRemake(false);
                        }
                      }}
                    >
                      {submittingRemake ? "Registrando..." : "Confirmar RefaÃ§Ã£o"}
                    </Button>
                  </div>
                </Card>
              </div>
            )}
          </Card>
        </TabsContent>

        {/* Tab 5: Timeline */}
        <TabsContent value="timeline">
          <Card className="p-6 border-border/60 bg-card/60 space-y-4">
            <h3 className="text-lg font-bold text-foreground">HistÃ³rico Operacional Append-Only</h3>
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
