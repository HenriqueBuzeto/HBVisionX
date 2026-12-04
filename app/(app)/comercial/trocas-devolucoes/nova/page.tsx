"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { PageTitle } from "@/components/layout/PageTitle";
import { Search, ArrowLeft, CheckCircle2, AlertCircle, RefreshCw } from "lucide-react";
import { toast } from "sonner";
import { useSecurity } from "@/components/providers/SecurityProvider";

interface SaleLookupItem {
  saleItemId: string;
  productId: string;
  productVariantId: string | null;
  productName: string;
  soldQuantity: number;
  alreadyReturnedQuantity: number;
  availableQuantity: number;
  unitPrice: number;
  // Campos selecionados pelo operador:
  selectedQty: number;
  inventoryDisposition: "RESTOCK" | "QUARANTINE" | "BLOCKED" | "NO_RETURN_TO_STOCK";
}

interface SaleLookupData {
  saleId: string;
  saleNumber: string | null;
  branchId: string;
  customerId: string;
  customerName: string;
  sellerId: string | null;
  sellerName: string | null;
  soldAt: string | null;
  totalAmount: number;
  items: SaleLookupItem[];
}

export default function NovaDevolucaoPage() {
  const router = useRouter();
  const { user, branches } = useSecurity();
  const currentBranchId = user?.primaryBranchId || (branches && branches.length > 0 ? branches[0].id : undefined);

  const [searchQuery, setSearchQuery] = useState("");
  const [searching, setSearching] = useState(false);
  const [saleData, setSaleData] = useState<SaleLookupData | null>(null);

  const [reason, setReason] = useState("");
  const [notes, setNotes] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const handleSearchSale = async () => {
    if (!searchQuery.trim()) {
      toast.warning("Digite o número da venda ou nome do cliente para buscar.");
      return;
    }

    setSearching(true);
    try {
      const res = await fetch(`/api/returns/sales/lookup?q=${encodeURIComponent(searchQuery.trim())}`);
      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.message || "Venda não encontrada.");
      }

      const data: SaleLookupData = await res.json();
      // Inicializar selectedQty = 0 e disposition = RESTOCK
      const initializedItems: SaleLookupItem[] = data.items.map((i) => ({
        ...i,
        selectedQty: 0,
        inventoryDisposition: "RESTOCK",
      }));

      setSaleData({
        ...data,
        items: initializedItems,
      });

      toast.success(`Venda ${data.saleNumber || data.saleId} localizada com sucesso!`);
    } catch (err: any) {
      toast.error(err.message || "Erro ao localizar venda");
      setSaleData(null);
    } finally {
      setSearching(false);
    }
  };

  const handleItemQtyChange = (itemId: string, qty: number) => {
    if (!saleData) return;
    setSaleData({
      ...saleData,
      items: saleData.items.map((i) => {
        if (i.saleItemId !== itemId) return i;
        const clamped = Math.max(0, Math.min(i.availableQuantity, qty));
        return { ...i, selectedQty: clamped };
      }),
    });
  };

  const handleItemDispositionChange = (itemId: string, disp: SaleLookupItem["inventoryDisposition"]) => {
    if (!saleData) return;
    setSaleData({
      ...saleData,
      items: saleData.items.map((i) => {
        if (i.saleItemId !== itemId) return i;
        return { ...i, inventoryDisposition: disp };
      }),
    });
  };

  const totalRefundAmount = saleData?.items.reduce((acc, curr) => acc + (curr.selectedQty * curr.unitPrice), 0) ?? 0;
  const totalItemsCount = saleData?.items.reduce((acc, curr) => acc + curr.selectedQty, 0) ?? 0;

  const handleSubmitReturn = async () => {
    if (!saleData) {
      toast.warning("Busque e selecione uma venda antes de salvar.");
      return;
    }

    if (!reason.trim()) {
      toast.warning("Selecione ou informe o motivo da devolução.");
      return;
    }

    const itemsToReturn = saleData.items.filter((i) => i.selectedQty > 0);
    if (itemsToReturn.length === 0) {
      toast.warning("Informe a quantidade a devolver para ao menos um item da venda.");
      return;
    }

    setSubmitting(true);
    try {
      const payload = {
        branchId: currentBranchId || saleData.branchId,
        customerId: saleData.customerId,
        sellerId: saleData.sellerId || "00000000-0000-0000-0000-000000000000",
        originalSaleId: saleData.saleId,
        reason,
        notes,
        items: itemsToReturn.map((i) => ({
          originalSaleItemId: i.saleItemId,
          quantity: i.selectedQty,
          inventoryDisposition: i.inventoryDisposition,
        })),
      };

      const res = await fetch("/api/returns", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Idempotency-Key": `RET-CLIENT-${Date.now()}-${Math.random().toString(36).substring(2, 7)}`,
        },
        body: JSON.stringify(payload),
      });

      if (!res.ok) {
        const errData = await res.json().catch(() => ({}));
        throw new Error(errData.message || "Falha ao registrar devolução.");
      }

      toast.success("Solicitação de devolução criada com sucesso!");
      router.push("/comercial/trocas-devolucoes");
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar devolução");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Trocas & Devoluções", href: "/comercial/trocas-devolucoes" },
              { label: "Nova Devolução" },
            ]}
          />
          <PageTitle title="Registrar Nova Devolução / Troca" />
          <p className="text-sm text-muted-foreground mt-1">
            Localize a venda original, selecione os itens e defina o destino no estoque
          </p>
        </div>
        <div className="flex items-center space-x-2">
          <Button variant="outline" onClick={() => router.back()} disabled={submitting}>
            <ArrowLeft className="mr-2 h-4 w-4" /> Cancelar
          </Button>
          <Button onClick={handleSubmitReturn} disabled={submitting || !saleData || totalItemsCount === 0}>
            {submitting ? "Processando..." : "Salvar Solicitação"}
          </Button>
        </div>
      </div>

      <div className="grid gap-6 md:grid-cols-3">
        {/* Coluna 1: Busca e Parâmetros */}
        <Card className="col-span-1 border-border/60">
          <CardHeader>
            <CardTitle className="text-base">1. Localizar Venda</CardTitle>
            <CardDescription>Busque pelo número da venda ou nome do cliente</CardDescription>
          </CardHeader>
          <CardContent className="space-y-4">
            <div className="space-y-2">
              <Label>Número da Venda ou Cliente</Label>
              <div className="flex gap-2">
                <Input
                  placeholder="Ex: VD-2026-0001 ou João Silva"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && handleSearchSale()}
                />
                <Button variant="secondary" onClick={handleSearchSale} disabled={searching} className="shrink-0">
                  <Search className={`h-4 w-4 ${searching ? "animate-spin" : ""}`} />
                </Button>
              </div>
            </div>

            {saleData && (
              <div className="rounded-lg border bg-muted/40 p-3 space-y-1.5 text-xs">
                <div>
                  <span className="text-muted-foreground">Venda: </span>
                  <span className="font-mono font-semibold">{saleData.saleNumber || saleData.saleId}</span>
                </div>
                <div>
                  <span className="text-muted-foreground">Cliente: </span>
                  <span className="font-medium">{saleData.customerName}</span>
                </div>
                <div>
                  <span className="text-muted-foreground">Vendedor: </span>
                  <span className="font-medium">{saleData.sellerName || "Não informado"}</span>
                </div>
                <div>
                  <span className="text-muted-foreground">Valor Total da Venda: </span>
                  <span className="font-semibold text-emerald-600">
                    {saleData.totalAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                  </span>
                </div>
              </div>
            )}

            <div className="space-y-2 pt-2">
              <Label>Motivo da Devolução *</Label>
              <Select value={reason} onValueChange={setReason}>
                <SelectTrigger>
                  <SelectValue placeholder="Selecione o motivo..." />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="Defeito de Fabricação na Armação">Defeito de Fabricação na Armação</SelectItem>
                  <SelectItem value="Defeito no Tratamento da Lente">Defeito no Tratamento da Lente</SelectItem>
                  <SelectItem value="Não Adaptação Visual (Receituário)">Não Adaptação Visual (Receituário)</SelectItem>
                  <SelectItem value="Arrependimento / Tamanho Inadequado">Arrependimento / Tamanho Inadequado</SelectItem>
                  <SelectItem value="Item Entregue Divergente">Item Entregue Divergente</SelectItem>
                  <SelectItem value="Outros Motivos Comerciais">Outros Motivos Comerciais</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div className="space-y-2">
              <Label>Observações / Parecer Técnico</Label>
              <Textarea
                placeholder="Detalhes adicionais sobre o estado do produto ou acordo com o cliente..."
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                rows={3}
              />
            </div>
          </CardContent>
        </Card>

        {/* Coluna 2: Itens da Venda */}
        <Card className="col-span-2 border-border/60">
          <CardHeader className="flex flex-row items-center justify-between pb-2">
            <div>
              <CardTitle className="text-base">2. Seleção de Itens e Destino de Estoque</CardTitle>
              <CardDescription>Indique as quantidades a devolver e para onde cada item deve retornar</CardDescription>
            </div>
            {totalItemsCount > 0 && (
              <Badge className="bg-emerald-600">
                Total a Restituir: {totalRefundAmount.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
              </Badge>
            )}
          </CardHeader>
          <CardContent>
            <div className="rounded-md border border-border">
              <Table>
                <TableHeader>
                  <TableRow className="bg-muted/40">
                    <TableHead>Produto</TableHead>
                    <TableHead className="text-center">Vendido</TableHead>
                    <TableHead className="text-center">Devolvido</TableHead>
                    <TableHead className="text-center">Disponível</TableHead>
                    <TableHead className="text-center w-28">Devolver Agora</TableHead>
                    <TableHead className="w-44">Destino Estoque</TableHead>
                    <TableHead className="text-right">Subtotal</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {!saleData ? (
                    <TableRow>
                      <TableCell colSpan={7} className="text-center text-muted-foreground py-12">
                        Busque uma venda no painel lateral para listar os itens elegíveis.
                      </TableCell>
                    </TableRow>
                  ) : saleData.items.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={7} className="text-center text-muted-foreground py-8">
                        Nenhum item encontrado nesta venda.
                      </TableCell>
                    </TableRow>
                  ) : (
                    saleData.items.map((item) => (
                      <TableRow key={item.saleItemId}>
                        <TableCell>
                          <div className="font-medium">{item.productName}</div>
                          <div className="text-xs text-muted-foreground">
                            Unitário: {item.unitPrice.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}
                          </div>
                        </TableCell>
                        <TableCell className="text-center">{item.soldQuantity}</TableCell>
                        <TableCell className="text-center text-muted-foreground">{item.alreadyReturnedQuantity}</TableCell>
                        <TableCell className="text-center font-semibold">{item.availableQuantity}</TableCell>
                        <TableCell className="text-center">
                          <Input
                            type="number"
                            min={0}
                            max={item.availableQuantity}
                            value={item.selectedQty}
                            disabled={item.availableQuantity <= 0}
                            onChange={(e) => handleItemQtyChange(item.saleItemId, Number(e.target.value))}
                            className="h-8 text-center"
                          />
                        </TableCell>
                        <TableCell>
                          <Select
                            value={item.inventoryDisposition}
                            disabled={item.selectedQty <= 0}
                            onValueChange={(val: any) => handleItemDispositionChange(item.saleItemId, val)}
                          >
                            <SelectTrigger className="h-8 text-xs">
                              <SelectValue />
                            </SelectTrigger>
                            <SelectContent>
                              <SelectItem value="RESTOCK">Retornar ao Estoque</SelectItem>
                              <SelectItem value="QUARANTINE">Quarentena / Lab</SelectItem>
                              <SelectItem value="BLOCKED">Bloqueado</SelectItem>
                              <SelectItem value="NO_RETURN_TO_STOCK">Sem Retorno / Descarte</SelectItem>
                            </SelectContent>
                          </Select>
                        </TableCell>
                        <TableCell className="text-right font-semibold text-emerald-600">
                          {(item.selectedQty * item.unitPrice).toLocaleString("pt-BR", {
                            style: "currency",
                            currency: "BRL",
                          })}
                        </TableCell>
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
