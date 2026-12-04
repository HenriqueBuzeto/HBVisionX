"use client";

import { useState, useEffect, useMemo } from "react";
import { toast } from "sonner";
import {
  ArrowRight,
  Plus,
  Trash2,
  Store,
  Truck,
  Search,
  CheckCircle2,
  AlertTriangle,
  FileText,
  Info,
  ShieldCheck,
  ShieldAlert,
  ChevronLeft,
  ChevronRight,
  Boxes
} from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Badge } from "@/components/ui/badge";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useQuery } from "@tanstack/react-query";

import { useRequestStockTransfer, useClassifyStockTransfer, ClassificationResult } from "@/hooks/useStockTransfers";
import { apiFetch } from "@/lib/apiFetch";

type Branch = { id: string; name: string; cnpj?: string };
type Warehouse = { id: string; name: string; branchId: string };
type Product = { id: string; productVariantId?: string; name: string; sku?: string; availableQuantity?: number };

interface TransferFormProps {
  onSuccess: () => void;
  onCancel: () => void;
}

interface TransferItem {
  productId: string;
  productVariantId?: string;
  name: string;
  sku?: string;
  availableQuantity?: number;
  quantity: string;
}

export function TransferForm({ onSuccess, onCancel }: TransferFormProps) {
  const [currentStep, setCurrentStep] = useState<1 | 2 | 3 | 4>(1);

  // Etapa 1 - Origem e Destino
  const [originBranchId, setOriginBranchId] = useState("");
  const [originWarehouseId, setOriginWarehouseId] = useState("");
  const [destinationBranchId, setDestinationBranchId] = useState("");
  const [destinationWarehouseId, setDestinationWarehouseId] = useState("");
  const [classification, setClassification] = useState<ClassificationResult | null>(null);

  // Etapa 2 - Itens
  const [items, setItems] = useState<TransferItem[]>([]);
  const [productSearch, setProductSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");

  // Etapa 3 - Observações / Motivo
  const [reason, setReason] = useState("");
  const [notes, setNotes] = useState("");

  const classifyMutation = useClassifyStockTransfer();
  const requestMutation = useRequestStockTransfer();

  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(productSearch), 400);
    return () => clearTimeout(timer);
  }, [productSearch]);

  const { data: branches } = useQuery<Branch[]>({
    queryKey: ["branches-active"],
    queryFn: async () => {
      const payload = await apiFetch<any>("/api/branches");
      return Array.isArray(payload) ? payload : (payload?.items ?? []);
    }
  });

  const { data: allWarehouses } = useQuery<Warehouse[]>({
    queryKey: ["warehouses-all"],
    queryFn: async () => {
      try {
        const payload = await apiFetch<any>("/api/warehouses").catch(() => []);
        return Array.isArray(payload) ? payload : (payload?.items ?? []);
      } catch {
        return [];
      }
    }
  });

  const originWarehouses = allWarehouses?.filter(w => w.branchId === originBranchId) ?? [];
  const destinationWarehouses = allWarehouses?.filter(w => w.branchId === destinationBranchId) ?? [];

  // Reclassifica automaticamente quando os quatro seletores forem preenchidos
  useEffect(() => {
    if (originBranchId && originWarehouseId && destinationBranchId && destinationWarehouseId) {
      classifyMutation.mutate(
        {
          originBranchId,
          originWarehouseId,
          destinationBranchId,
          destinationWarehouseId
        },
        {
          onSuccess: (data) => setClassification(data),
          onError: (err) => {
            setClassification(null);
            toast.error(err.message || "Erro ao classificar operação");
          }
        }
      );
    } else {
      setClassification(null);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [originBranchId, originWarehouseId, destinationBranchId, destinationWarehouseId]);

  const { data: searchResults, isFetching: isSearching } = useQuery<Product[]>({
    queryKey: ["products-search", debouncedSearch, originBranchId, originWarehouseId],
    queryFn: async () => {
      if (!debouncedSearch) return [];
      const qs = new URLSearchParams({
        page: "1",
        pageSize: "15",
        search: debouncedSearch,
        branchId: originBranchId,
        warehouseId: originWarehouseId
      });
      const payload = await apiFetch<any>(`/api/inventory/balances?${qs.toString()}`);
      return (payload?.items ?? []).map((x: any) => ({
        id: x.productId,
        productVariantId: x.productVariantId,
        name: x.productName,
        sku: x.sku,
        availableQuantity: x.availableQuantity ?? 0
      }));
    },
    enabled: debouncedSearch.length > 0 && !!originBranchId
  });

  const handleAddItem = (prod: Product) => {
    if (items.some(it => it.productId === prod.id)) {
      toast.info("Produto já adicionado. Ajuste a quantidade na tabela.");
      return;
    }
    setItems(prev => [
      ...prev,
      {
        productId: prod.id,
        productVariantId: prod.productVariantId,
        name: prod.name,
        sku: prod.sku,
        availableQuantity: prod.availableQuantity,
        quantity: "1"
      }
    ]);
    setProductSearch("");
  };

  const handleRemoveItem = (index: number) => {
    setItems(prev => prev.filter((_, i) => i !== index));
  };

  const handleUpdateQuantity = (index: number, val: string) => {
    setItems(prev =>
      prev.map((it, i) => (i === index ? { ...it, quantity: val } : it))
    );
  };

  const selectedOriginBranch = branches?.find(b => b.id === originBranchId);
  const selectedDestBranch = branches?.find(b => b.id === destinationBranchId);
  const selectedOriginWarehouse = allWarehouses?.find(w => w.id === originWarehouseId);
  const selectedDestWarehouse = allWarehouses?.find(w => w.id === destinationWarehouseId);

  const canGoToStep2 =
    !!originBranchId &&
    !!originWarehouseId &&
    !!destinationBranchId &&
    !!destinationWarehouseId &&
    classification?.isAllowed === true;

  const canGoToStep3 =
    items.length > 0 &&
    items.every(it => Number(it.quantity) > 0);

  const handleSubmit = () => {
    if (!classification?.isAllowed) {
      toast.error("Operação bloqueada pelo classificador jurídico.");
      return;
    }

    if (items.length === 0) {
      toast.error("Adicione pelo menos um item à transferência.");
      return;
    }

    requestMutation.mutate(
      {
        originBranchId,
        originWarehouseId,
        destinationBranchId,
        destinationWarehouseId,
        reason: reason.trim() || undefined,
        notes: notes.trim() || undefined,
        items: items.map(it => ({
          productId: it.productId,
          productVariantId: it.productVariantId,
          requestedQuantity: Number(it.quantity)
        }))
      },
      {
        onSuccess: () => {
          toast.success("Solicitação de transferência criada com sucesso!");
          onSuccess();
        },
        onError: (err: any) => {
          toast.error(err?.message || "Erro ao criar transferência.");
        }
      }
    );
  };

  return (
    <div className="flex flex-col h-full space-y-6">
      {/* Wizard Stepper Header */}
      <div className="flex items-center justify-between border-b pb-4 px-1">
        <div className="flex items-center gap-6">
          <div className={`flex items-center gap-2 ${currentStep === 1 ? "font-semibold text-primary" : "text-muted-foreground"}`}>
            <span className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${currentStep === 1 ? "bg-primary text-primary-foreground font-bold" : "bg-muted"}`}>1</span>
            <span className="text-xs">Origem & Destino</span>
          </div>
          <ArrowRight className="w-3.5 h-3.5 text-muted-foreground" />
          <div className={`flex items-center gap-2 ${currentStep === 2 ? "font-semibold text-primary" : "text-muted-foreground"}`}>
            <span className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${currentStep === 2 ? "bg-primary text-primary-foreground font-bold" : "bg-muted"}`}>2</span>
            <span className="text-xs">Produtos</span>
          </div>
          <ArrowRight className="w-3.5 h-3.5 text-muted-foreground" />
          <div className={`flex items-center gap-2 ${currentStep === 3 ? "font-semibold text-primary" : "text-muted-foreground"}`}>
            <span className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${currentStep === 3 ? "bg-primary text-primary-foreground font-bold" : "bg-muted"}`}>3</span>
            <span className="text-xs">Fiscal & Motivo</span>
          </div>
          <ArrowRight className="w-3.5 h-3.5 text-muted-foreground" />
          <div className={`flex items-center gap-2 ${currentStep === 4 ? "font-semibold text-primary" : "text-muted-foreground"}`}>
            <span className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${currentStep === 4 ? "bg-primary text-primary-foreground font-bold" : "bg-muted"}`}>4</span>
            <span className="text-xs">Revisão</span>
          </div>
        </div>
      </div>

      {/* Conteúdo por Etapa */}
      <div className="flex-1 overflow-y-auto pr-1">
        {/* ETAPA 1: Origem e Destino */}
        {currentStep === 1 && (
          <div className="space-y-6">
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="border rounded-lg p-4 space-y-4 bg-muted/20">
                <div className="flex items-center gap-2 font-medium text-sm text-foreground">
                  <Store className="w-4 h-4 text-primary" /> Estabelecimento de Origem
                </div>
                <div className="space-y-2">
                  <Label className="text-xs">Filial de Saída</Label>
                  <Select value={originBranchId} onValueChange={(val) => { setOriginBranchId(val); setOriginWarehouseId(""); }}>
                    <SelectTrigger className="text-xs"><SelectValue placeholder="Selecione a filial..." /></SelectTrigger>
                    <SelectContent>
                      {branches?.map(b => (
                        <SelectItem key={b.id} value={b.id} className="text-xs">
                          {b.name} {b.cnpj ? `(${b.cnpj})` : ""}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                <div className="space-y-2">
                  <Label className="text-xs">Depósito de Origem</Label>
                  <Select value={originWarehouseId} onValueChange={setOriginWarehouseId} disabled={!originBranchId}>
                    <SelectTrigger className="text-xs"><SelectValue placeholder="Selecione o depósito..." /></SelectTrigger>
                    <SelectContent>
                      {originWarehouses.map(w => (
                        <SelectItem key={w.id} value={w.id} className="text-xs">{w.name}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              </div>

              <div className="border rounded-lg p-4 space-y-4 bg-muted/20">
                <div className="flex items-center gap-2 font-medium text-sm text-foreground">
                  <Truck className="w-4 h-4 text-primary" /> Estabelecimento de Destino
                </div>
                <div className="space-y-2">
                  <Label className="text-xs">Filial de Destino</Label>
                  <Select value={destinationBranchId} onValueChange={(val) => { setDestinationBranchId(val); setDestinationWarehouseId(""); }}>
                    <SelectTrigger className="text-xs"><SelectValue placeholder="Selecione a filial..." /></SelectTrigger>
                    <SelectContent>
                      {branches?.map(b => (
                        <SelectItem key={b.id} value={b.id} className="text-xs">
                          {b.name} {b.cnpj ? `(${b.cnpj})` : ""}
                        </SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>

                <div className="space-y-2">
                  <Label className="text-xs">Depósito de Destino</Label>
                  <Select value={destinationWarehouseId} onValueChange={setDestinationWarehouseId} disabled={!destinationBranchId}>
                    <SelectTrigger className="text-xs"><SelectValue placeholder="Selecione o depósito..." /></SelectTrigger>
                    <SelectContent>
                      {destinationWarehouses.map(w => (
                        <SelectItem key={w.id} value={w.id} className="text-xs">{w.name}</SelectItem>
                      ))}
                    </SelectContent>
                  </Select>
                </div>
              </div>
            </div>

            {/* Painel do Classificador Jurídico em Tempo Real */}
            {classification && (
              <div className={`p-4 rounded-lg border ${classification.isAllowed ? "bg-emerald-500/10 border-emerald-500/30" : "bg-rose-500/10 border-rose-500/30"}`}>
                <div className="flex items-start gap-3">
                  {classification.isAllowed ? (
                    <ShieldCheck className="w-5 h-5 text-emerald-600 mt-0.5 shrink-0" />
                  ) : (
                    <ShieldAlert className="w-5 h-5 text-rose-600 mt-0.5 shrink-0" />
                  )}
                  <div className="space-y-1">
                    <div className="flex items-center gap-2">
                      <span className="font-semibold text-xs uppercase tracking-wide">
                        {classification.classification}
                      </span>
                      {classification.isAllowed ? (
                        <Badge variant="outline" className="text-emerald-700 bg-emerald-500/15 border-emerald-300 text-[10px]">
                          Operação Permitida
                        </Badge>
                      ) : (
                        <Badge variant="outline" className="text-rose-700 bg-rose-500/15 border-rose-300 text-[10px]">
                          Bloqueio Fiscal / Jurídico
                        </Badge>
                      )}
                    </div>
                    <p className="text-xs text-muted-foreground">{classification.description}</p>
                    {classification.requiresFiscalDocument && (
                      <p className="text-[11px] font-medium text-amber-700 dark:text-amber-400 mt-1">
                        ⚠️ Requer emissão de NF-e: {classification.recommendedFiscalOperation}
                      </p>
                    )}
                    {!classification.isAllowed && classification.blockReason === "INTERCOMPANY_OPERATION_REQUIRED" && (
                      <div className="mt-2 text-[11px] text-rose-800 dark:text-rose-300 bg-rose-500/10 p-2 rounded">
                        <strong>Direcionamento:</strong> Para movimentar entre CNPJs de raízes diferentes, acesse o módulo <em>Comercial &gt; Vendas</em> e inicie um pedido de Venda Intercompany.
                      </div>
                    )}
                  </div>
                </div>
              </div>
            )}
          </div>
        )}

        {/* ETAPA 2: Adição de Produtos */}
        {currentStep === 2 && (
          <div className="space-y-4">
            <div className="flex items-center gap-2">
              <div className="relative flex-1">
                <Search className="w-4 h-4 absolute left-3 top-2.5 text-muted-foreground" />
                <Input
                  placeholder="Pesquisar por SKU, GTIN ou nome do produto na filial de origem..."
                  value={productSearch}
                  onChange={e => setProductSearch(e.target.value)}
                  className="pl-9 text-xs"
                />
              </div>
            </div>

            {/* Resultados da busca suspensa */}
            {searchResults && searchResults.length > 0 && (
              <div className="border rounded-md max-h-48 overflow-y-auto divide-y bg-background shadow-md">
                {searchResults.map(prod => (
                  <div
                    key={prod.id}
                    onClick={() => handleAddItem(prod)}
                    className="p-2.5 hover:bg-muted/50 cursor-pointer flex items-center justify-between text-xs transition-colors"
                  >
                    <div>
                      <div className="font-medium text-foreground">{prod.name}</div>
                      <div className="text-[11px] text-muted-foreground">SKU: {prod.sku || "—"}</div>
                    </div>
                    <div className="text-right">
                      <span className="text-[11px] text-muted-foreground">Disponível: </span>
                      <span className="font-semibold text-emerald-600">{prod.availableQuantity ?? 0}</span>
                    </div>
                  </div>
                ))}
              </div>
            )}

            {/* Tabela de Produtos Adicionados */}
            <div className="border rounded-lg overflow-hidden">
              <table className="w-full text-xs text-left">
                <thead className="bg-muted/50 text-muted-foreground border-b font-medium">
                  <tr>
                    <th className="p-3">Produto</th>
                    <th className="p-3">SKU</th>
                    <th className="p-3 text-right">Saldo Disp.</th>
                    <th className="p-3 w-32 text-right">Qtd. Solicitada</th>
                    <th className="p-3 w-12 text-center">Ações</th>
                  </tr>
                </thead>
                <tbody className="divide-y">
                  {items.length === 0 ? (
                    <tr>
                      <td colSpan={5} className="p-8 text-center text-muted-foreground">
                        <Boxes className="w-8 h-8 mx-auto mb-2 opacity-40" />
                        Nenhum produto adicionado. Utilize a busca acima.
                      </td>
                    </tr>
                  ) : (
                    items.map((it, idx) => (
                      <tr key={it.productId} className="hover:bg-muted/20">
                        <td className="p-3 font-medium">{it.name}</td>
                        <td className="p-3 text-muted-foreground">{it.sku || "—"}</td>
                        <td className="p-3 text-right font-medium text-zinc-600 dark:text-zinc-400">
                          {it.availableQuantity ?? "—"}
                        </td>
                        <td className="p-3 text-right">
                          <Input
                            type="number"
                            min="1"
                            value={it.quantity}
                            onChange={e => handleUpdateQuantity(idx, e.target.value)}
                            className="h-7 text-right text-xs w-24 ml-auto"
                          />
                        </td>
                        <td className="p-3 text-center">
                          <Button
                            variant="ghost"
                            size="icon"
                            onClick={() => handleRemoveItem(idx)}
                            className="h-6 w-6 text-rose-500 hover:text-rose-600 hover:bg-rose-500/10"
                          >
                            <Trash2 className="w-3.5 h-3.5" />
                          </Button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* ETAPA 3: Requisitos Fiscais e Motivo */}
        {currentStep === 3 && (
          <div className="space-y-6">
            <div className="border rounded-lg p-4 space-y-4 bg-muted/10">
              <div className="flex items-center gap-2 font-medium text-sm">
                <FileText className="w-4 h-4 text-primary" /> Enquadramento Fiscal Validado
              </div>
              <div className="grid grid-cols-2 gap-4 text-xs">
                <div>
                  <span className="text-muted-foreground">Classificação Jurídica:</span>
                  <div className="font-semibold text-foreground mt-0.5">{classification?.classification}</div>
                </div>
                <div>
                  <span className="text-muted-foreground">Exigência de NF-e:</span>
                  <div className="font-semibold text-foreground mt-0.5">
                    {classification?.requiresFiscalDocument ? "Sim (Emissão Obrigatória)" : "Dispensada (Operação Interna)"}
                  </div>
                </div>
                <div className="col-span-2">
                  <span className="text-muted-foreground">Natureza da Operação / Regime:</span>
                  <div className="font-medium text-foreground mt-0.5">{classification?.recommendedFiscalOperation}</div>
                  <div className="text-[11px] text-muted-foreground mt-1">
                    Conforme LC 204/2023, Convênio ICMS 109/2024 e Ajuste SINIEF 33/2024 para transferências entre estabelecimentos do mesmo titular.
                  </div>
                </div>
              </div>
            </div>

            <div className="space-y-4">
              <div className="space-y-1.5">
                <Label className="text-xs">Motivo da Transferência</Label>
                <Input
                  placeholder="Ex: Abastecimento de estoque mínimo da Loja Shopping..."
                  value={reason}
                  onChange={e => setReason(e.target.value)}
                  className="text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <Label className="text-xs">Observações Internas (Opcional)</Label>
                <Input
                  placeholder="Instruções de transporte, responsável pela retirada, etc."
                  value={notes}
                  onChange={e => setNotes(e.target.value)}
                  className="text-xs"
                />
              </div>
            </div>
          </div>
        )}

        {/* ETAPA 4: Revisão e Confirmação */}
        {currentStep === 4 && (
          <div className="space-y-6">
            <div className="border rounded-lg p-4 space-y-3 bg-muted/20 text-xs">
              <div className="font-semibold text-sm border-b pb-2">Resumo da Solicitação</div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <span className="text-muted-foreground">Origem:</span>
                  <div className="font-medium">{selectedOriginBranch?.name} - {selectedOriginWarehouse?.name}</div>
                  <div className="text-[11px] text-muted-foreground">CNPJ: {classification?.originCnpj}</div>
                </div>
                <div>
                  <span className="text-muted-foreground">Destino:</span>
                  <div className="font-medium">{selectedDestBranch?.name} - {selectedDestWarehouse?.name}</div>
                  <div className="text-[11px] text-muted-foreground">CNPJ: {classification?.destinationCnpj}</div>
                </div>
                <div>
                  <span className="text-muted-foreground">Classificação:</span>
                  <div className="font-semibold text-emerald-700 dark:text-emerald-400">{classification?.classification}</div>
                </div>
                <div>
                  <span className="text-muted-foreground">Status Inicial:</span>
                  <div className="font-semibold text-amber-700 dark:text-amber-400">REQUESTED (Pendente de Aprovação)</div>
                </div>
                {reason && (
                  <div className="col-span-2">
                    <span className="text-muted-foreground">Motivo:</span>
                    <div>{reason}</div>
                  </div>
                )}
              </div>
            </div>

            <div className="border rounded-lg overflow-hidden">
              <div className="bg-muted/40 p-2.5 text-xs font-semibold border-b">
                Itens a Transferir ({items.length})
              </div>
              <table className="w-full text-xs text-left">
                <thead className="bg-muted/20 text-muted-foreground border-b">
                  <tr>
                    <th className="p-2.5">Produto</th>
                    <th className="p-2.5">SKU</th>
                    <th className="p-2.5 text-right">Qtd. Solicitada</th>
                  </tr>
                </thead>
                <tbody className="divide-y">
                  {items.map(it => (
                    <tr key={it.productId}>
                      <td className="p-2.5 font-medium">{it.name}</td>
                      <td className="p-2.5 text-muted-foreground">{it.sku || "—"}</td>
                      <td className="p-2.5 text-right font-semibold">{it.quantity}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>

      {/* Footer Navigation Buttons */}
      <div className="flex items-center justify-between border-t pt-4">
        <Button variant="outline" size="sm" onClick={onCancel} className="text-xs">
          Cancelar
        </Button>

        <div className="flex items-center gap-2">
          {currentStep > 1 && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setCurrentStep(prev => (prev - 1) as any)}
              className="text-xs gap-1"
            >
              <ChevronLeft className="w-3.5 h-3.5" /> Voltar
            </Button>
          )}

          {currentStep < 4 ? (
            <Button
              size="sm"
              disabled={
                (currentStep === 1 && !canGoToStep2) ||
                (currentStep === 2 && !canGoToStep3)
              }
              onClick={() => setCurrentStep(prev => (prev + 1) as any)}
              className="text-xs gap-1"
            >
              Avançar <ChevronRight className="w-3.5 h-3.5" />
            </Button>
          ) : (
            <Button
              size="sm"
              disabled={requestMutation.isPending}
              onClick={handleSubmit}
              className="text-xs bg-emerald-600 hover:bg-emerald-700 text-white font-medium"
            >
              {requestMutation.isPending ? "Criando..." : "Confirmar Solicitação"}
            </Button>
          )}
        </div>
      </div>
    </div>
  );
}
