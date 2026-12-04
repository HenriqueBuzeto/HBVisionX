"use client";

import { useState, useMemo } from "react";
import { toast } from "sonner";
import {
  Plus,
  Trash2,
  Store,
  User,
  Package,
  Calendar,
  AlertTriangle,
  ChevronLeft,
  ChevronRight,
  ShieldCheck,
  Search
} from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Badge } from "@/components/ui/badge";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { useOpticalConditionals } from "@/hooks/useOpticalConditionals";

type Branch = { id: string; name: string; cnpj?: string };
type Warehouse = { id: string; name: string; branchId: string };
type Customer = { id: string; name: string; cpf?: string; phone?: string };
type ProductStock = {
  productId: string;
  productVariantId?: string;
  name: string;
  sku?: string;
  availableQuantity: number;
  price?: number;
};

interface ConditionalItemForm {
  productId: string;
  productVariantId?: string;
  name: string;
  sku?: string;
  availableQuantity: number;
  quantity: number;
  referencePrice: number;
}

interface ConditionalCreateWizardProps {
  onSuccess: () => void;
  onCancel: () => void;
}

export function ConditionalCreateWizard({ onSuccess, onCancel }: ConditionalCreateWizardProps) {
  const [currentStep, setCurrentStep] = useState<1 | 2 | 3>(1);
  const { createConditional } = useOpticalConditionals();

  // Etapa 1: Destino, Estabelecimento e Cliente
  const [branchId, setBranchId] = useState("");
  const [warehouseId, setWarehouseId] = useState("");
  const [customerId, setCustomerId] = useState("");
  const [returnDaysLimit, setReturnDaysLimit] = useState(7);
  const [notes, setNotes] = useState("");
  const [customerSearch, setCustomerSearch] = useState("");

  // Etapa 2: Seleção de Armações / Produtos com Consulta Real de Disponibilidade
  const [productSearch, setProductSearch] = useState("");
  const [items, setItems] = useState<ConditionalItemForm[]>([]);

  // Carregar filiais
  const { data: branches = [] } = useQuery<Branch[]>({
    queryKey: ["branches-active"],
    queryFn: async () => {
      const payload = await apiFetch<any>("/api/branches");
      return Array.isArray(payload) ? payload : (payload?.items ?? []);
    }
  });

  // Carregar depósitos
  const { data: allWarehouses = [] } = useQuery<Warehouse[]>({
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

  const availableWarehouses = useMemo(
    () => allWarehouses.filter(w => w.branchId === branchId),
    [allWarehouses, branchId]
  );

  // Carregar clientes
  const { data: customers = [], isFetching: isSearchingCustomers } = useQuery<Customer[]>({
    queryKey: ["customers-search", customerSearch],
    queryFn: async () => {
      const params = new URLSearchParams({ pageSize: "20" });
      if (customerSearch) params.append("search", customerSearch);
      const res = await fetch(`/api/cadastros/clientes?${params.toString()}`);
      if (!res.ok) return [];
      const json = await res.json();
      return (json.items ?? json ?? []).map((c: any) => ({
        id: c.id,
        name: c.name ?? c.data?.nome ?? "Cliente",
        cpf: c.cpf ?? c.data?.cpf,
        phone: c.phone ?? c.data?.telefone
      }));
    }
  });

  const selectedCustomer = useMemo(
    () => customers.find(c => c.id === customerId),
    [customers, customerId]
  );

  // Consulta de Saldo em Tempo Real (Ledger Balances)
  const { data: searchProducts = [], isFetching: isSearchingProducts } = useQuery<ProductStock[]>({
    queryKey: ["inventory-balances-search", branchId, warehouseId, productSearch],
    queryFn: async () => {
      if (!branchId || !warehouseId) return [];
      const qs = new URLSearchParams({
        page: "1",
        pageSize: "15",
        branchId,
        warehouseId,
        search: productSearch
      });
      const res = await fetch(`/api/stock/balances?${qs.toString()}`);
      if (!res.ok) return [];
      const json = await res.json();
      return (json.items ?? json ?? []).map((x: any) => ({
        productId: x.productId,
        productVariantId: x.productVariantId,
        name: x.productName ?? x.name ?? "Armação",
        sku: x.sku ?? "",
        availableQuantity: x.availableQuantity ?? 0,
        price: x.suggestedRetailPrice ?? x.price ?? 350
      }));
    },
    enabled: !!branchId && !!warehouseId && currentStep === 2
  });

  const handleAddItem = (prod: ProductStock) => {
    if (items.some(it => it.productId === prod.productId)) {
      toast.info("Produto já adicionado. Ajuste a quantidade na tabela.");
      return;
    }
    if (prod.availableQuantity <= 0) {
      toast.error("Produto sem saldo disponível no depósito selecionado.");
      return;
    }
    setItems(prev => [
      ...prev,
      {
        productId: prod.productId,
        productVariantId: prod.productVariantId,
        name: prod.name,
        sku: prod.sku,
        availableQuantity: prod.availableQuantity,
        quantity: 1,
        referencePrice: prod.price || 350
      }
    ]);
  };

  const handleUpdateItemQty = (productId: string, val: number) => {
    setItems(prev =>
      prev.map(it => {
        if (it.productId !== productId) return it;
        const valid = Math.max(1, Math.min(it.availableQuantity, val));
        return { ...it, quantity: valid };
      })
    );
  };

  const handleUpdateItemPrice = (productId: string, val: number) => {
    setItems(prev =>
      prev.map(it => {
        if (it.productId !== productId) return it;
        return { ...it, referencePrice: Math.max(0, val) };
      })
    );
  };

  const handleRemoveItem = (productId: string) => {
    setItems(prev => prev.filter(it => it.productId !== productId));
  };

  const totalReferenceValue = useMemo(() => {
    return items.reduce((acc, it) => acc + it.quantity * it.referencePrice, 0);
  }, [items]);

  const totalPieces = useMemo(() => {
    return items.reduce((acc, it) => acc + it.quantity, 0);
  }, [items]);

  const handleFinish = async () => {
    if (!branchId || !warehouseId || !customerId) {
      toast.error("Preencha filial, depósito e cliente.");
      return;
    }
    if (items.length === 0) {
      toast.error("Adicione ao menos uma armação.");
      return;
    }

    try {
      await createConditional.mutateAsync({
        branchId,
        warehouseId,
        customerId,
        returnDaysLimit,
        notes,
        items: items.map(it => ({
          productId: it.productId,
          productVariantId: it.productVariantId,
          quantity: it.quantity,
          referencePrice: it.referencePrice
        }))
      });
      toast.success("Condicional criada com sucesso! Status inicial: Rascunho.");
      onSuccess();
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar condicional.");
    }
  };

  return (
    <div className="flex flex-col gap-6 py-2">
      {/* Stepper Progress */}
      <div className="flex items-center justify-between border-b pb-4">
        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 1
                ? "bg-primary text-primary-foreground shadow"
                : "bg-muted text-muted-foreground"
            }`}
          >
            1
          </div>
          <div>
            <div className="text-sm font-semibold">Cliente e Unidade</div>
            <div className="text-xs text-muted-foreground">Local e responsável</div>
          </div>
        </div>

        <div className="h-0.5 w-12 bg-muted hidden sm:block" />

        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 2
                ? "bg-primary text-primary-foreground shadow"
                : "bg-muted text-muted-foreground"
            }`}
          >
            2
          </div>
          <div>
            <div className="text-sm font-semibold">Armações para Prova</div>
            <div className="text-xs text-muted-foreground">Disponibilidade física</div>
          </div>
        </div>

        <div className="h-0.5 w-12 bg-muted hidden sm:block" />

        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 3
                ? "bg-primary text-primary-foreground shadow"
                : "bg-muted text-muted-foreground"
            }`}
          >
            3
          </div>
          <div>
            <div className="text-sm font-semibold">Revisão e Termo</div>
            <div className="text-xs text-muted-foreground">Enquadramento legal</div>
          </div>
        </div>
      </div>

      {/* Step 1 */}
      {currentStep === 1 && (
        <div className="space-y-4">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <Label className="flex items-center gap-1.5 font-medium">
                <Store className="h-4 w-4 text-primary" />
                Filial Emissora *
              </Label>
              <Select
                value={branchId}
                onValueChange={val => {
                  setBranchId(val);
                  setWarehouseId("");
                }}
              >
                <SelectTrigger className="mt-1">
                  <SelectValue placeholder="Selecione a filial" />
                </SelectTrigger>
                <SelectContent>
                  {branches.map(b => (
                    <SelectItem key={b.id} value={b.id}>
                      {b.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div>
              <Label className="font-medium">Depósito de Origem *</Label>
              <Select
                value={warehouseId}
                onValueChange={setWarehouseId}
                disabled={!branchId || availableWarehouses.length === 0}
              >
                <SelectTrigger className="mt-1">
                  <SelectValue placeholder={!branchId ? "Selecione a filial primeiro" : "Selecione o depósito"} />
                </SelectTrigger>
                <SelectContent>
                  {availableWarehouses.map(w => (
                    <SelectItem key={w.id} value={w.id}>
                      {w.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
          </div>

          <div className="space-y-2">
            <Label className="flex items-center gap-1.5 font-medium">
              <User className="h-4 w-4 text-primary" />
              Cliente Destinatário *
            </Label>
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
              <Input
                placeholder="Filtrar por nome ou CPF..."
                value={customerSearch}
                onChange={e => setCustomerSearch(e.target.value)}
              />
              <Select value={customerId} onValueChange={setCustomerId}>
                <SelectTrigger>
                  <SelectValue placeholder="Selecione o cliente" />
                </SelectTrigger>
                <SelectContent>
                  {customers.map(c => (
                    <SelectItem key={c.id} value={c.id}>
                      {c.name} {c.cpf ? `(${c.cpf})` : ""}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            {selectedCustomer && (
              <div className="p-3 bg-muted/40 rounded-lg text-xs space-y-1 border">
                <div className="font-semibold text-foreground">{selectedCustomer.name}</div>
                <div className="text-muted-foreground">
                  CPF: {selectedCustomer.cpf || "Não informado"} | Telefone: {selectedCustomer.phone || "Não informado"}
                </div>
              </div>
            )}
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <Label className="flex items-center gap-1.5 font-medium">
                <Calendar className="h-4 w-4 text-primary" />
                Prazo Limite de Devolução (dias) *
              </Label>
              <Input
                type="number"
                min={1}
                max={30}
                className="mt-1"
                value={returnDaysLimit}
                onChange={e => setReturnDaysLimit(parseInt(e.target.value) || 7)}
              />
              <p className="text-[11px] text-muted-foreground mt-1">
                Padrão operacional de mercado: até 7 dias corridos.
              </p>
            </div>
            <div>
              <Label className="font-medium">Observações Internas</Label>
              <Textarea
                className="mt-1 resize-none"
                rows={2}
                placeholder="Ex: Cliente levou 3 modelos para provar com lentes solares..."
                value={notes}
                onChange={e => setNotes(e.target.value)}
              />
            </div>
          </div>
        </div>
      )}

      {/* Step 2 */}
      {currentStep === 2 && (
        <div className="space-y-4">
          <div className="space-y-2">
            <Label className="flex items-center gap-1.5 font-medium">
              <Search className="h-4 w-4 text-primary" />
              Buscar no Estoque Disponível do Depósito
            </Label>
            <Input
              placeholder="Digite o nome da armação, marca ou SKU..."
              value={productSearch}
              onChange={e => setProductSearch(e.target.value)}
            />
          </div>

          {/* Resultados da busca */}
          {searchProducts.length > 0 && (
            <div className="border rounded-lg max-h-48 overflow-y-auto divide-y bg-card">
              {searchProducts.map(p => (
                <div key={p.productId} className="flex items-center justify-between p-2.5 text-xs">
                  <div>
                    <div className="font-semibold">{p.name}</div>
                    <div className="text-muted-foreground">
                      SKU: {p.sku || "N/A"} | Saldo Disponível: <span className="font-bold text-emerald-600">{p.availableQuantity}</span> un
                    </div>
                  </div>
                  <Button
                    size="sm"
                    variant="secondary"
                    className="h-7 text-xs"
                    disabled={p.availableQuantity <= 0}
                    onClick={() => handleAddItem(p)}
                  >
                    <Plus className="h-3 w-3 mr-1" />
                    Adicionar
                  </Button>
                </div>
              ))}
            </div>
          )}

          {/* Tabela de Itens Selecionados */}
          <div className="space-y-2">
            <div className="flex items-center justify-between">
              <Label className="font-medium">Armações Selecionadas ({items.length})</Label>
              <div className="text-xs text-muted-foreground font-semibold">
                Total: {totalPieces} un | R$ {totalReferenceValue.toFixed(2)}
              </div>
            </div>

            {items.length === 0 ? (
              <div className="border border-dashed rounded-lg p-6 text-center text-xs text-muted-foreground">
                Nenhuma armação selecionada. Busque e adicione os produtos que o cliente levará para prova.
              </div>
            ) : (
              <div className="border rounded-lg overflow-hidden divide-y bg-card text-xs">
                {items.map(it => (
                  <div key={it.productId} className="p-3 flex items-center justify-between gap-3">
                    <div className="min-w-0 flex-1">
                      <div className="font-semibold truncate">{it.name}</div>
                      <div className="text-muted-foreground text-[11px]">
                        Disponível: {it.availableQuantity} un
                      </div>
                    </div>
                    <div className="flex items-center gap-3">
                      <div className="w-20">
                        <Label className="text-[10px] text-muted-foreground">Qtd</Label>
                        <Input
                          type="number"
                          min={1}
                          max={it.availableQuantity}
                          className="h-8 text-xs"
                          value={it.quantity}
                          onChange={e => handleUpdateItemQty(it.productId, parseInt(e.target.value) || 1)}
                        />
                      </div>
                      <div className="w-24">
                        <Label className="text-[10px] text-muted-foreground">Preço Ref (R$)</Label>
                        <Input
                          type="number"
                          min={0}
                          step={0.01}
                          className="h-8 text-xs"
                          value={it.referencePrice}
                          onChange={e => handleUpdateItemPrice(it.productId, parseFloat(e.target.value) || 0)}
                        />
                      </div>
                      <Button
                        variant="ghost"
                        size="icon"
                        className="h-8 w-8 text-destructive hover:bg-destructive/10"
                        onClick={() => handleRemoveItem(it.productId)}
                      >
                        <Trash2 className="h-4 w-4" />
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Step 3 */}
      {currentStep === 3 && (
        <div className="space-y-4 text-xs">
          <div className="p-4 bg-muted/30 border rounded-lg space-y-3">
            <div className="flex items-center gap-2 text-primary font-semibold text-sm">
              <ShieldCheck className="h-4 w-4" />
              Resumo da Operação de Condicional
            </div>
            <div className="grid grid-cols-2 gap-2 text-muted-foreground">
              <div>
                <span className="font-semibold text-foreground">Filial:</span>{" "}
                {branches.find(b => b.id === branchId)?.name}
              </div>
              <div>
                <span className="font-semibold text-foreground">Depósito:</span>{" "}
                {availableWarehouses.find(w => w.id === warehouseId)?.name}
              </div>
              <div>
                <span className="font-semibold text-foreground">Cliente:</span>{" "}
                {selectedCustomer?.name}
              </div>
              <div>
                <span className="font-semibold text-foreground">Prazo de Retorno:</span> {returnDaysLimit} dias
              </div>
              <div>
                <span className="font-semibold text-foreground">Total de Armações:</span> {totalPieces} unidades
              </div>
              <div>
                <span className="font-semibold text-foreground">Valor de Referência:</span> R${" "}
                {totalReferenceValue.toFixed(2)}
              </div>
            </div>
          </div>

          <div className="p-3 bg-amber-500/10 border border-amber-500/20 text-amber-800 dark:text-amber-300 rounded-lg space-y-1">
            <div className="font-semibold flex items-center gap-1.5">
              <AlertTriangle className="h-3.5 w-3.5 text-amber-600" />
              Enquadramento Fiscal e Contábil Automático
            </div>
            <p className="text-[11px] leading-relaxed">
              Esta condicional será criada no status <strong>Rascunho</strong>. A baixa física do estoque só ocorrerá
              mediante o despacho com confirmação do termo de responsabilidade aceito pelo cliente.
            </p>
          </div>
        </div>
      )}

      {/* Footer Navigation */}
      <div className="flex items-center justify-between border-t pt-4">
        {currentStep > 1 ? (
          <Button variant="outline" size="sm" onClick={() => setCurrentStep(prev => (prev - 1) as any)}>
            <ChevronLeft className="h-4 w-4 mr-1" />
            Voltar
          </Button>
        ) : (
          <Button variant="outline" size="sm" onClick={onCancel}>
            Cancelar
          </Button>
        )}

        {currentStep < 3 ? (
          <Button
            size="sm"
            onClick={() => {
              if (currentStep === 1 && (!branchId || !warehouseId || !customerId)) {
                toast.error("Selecione filial, depósito e cliente.");
                return;
              }
              if (currentStep === 2 && items.length === 0) {
                toast.error("Adicione ao menos uma armação.");
                return;
              }
              setCurrentStep(prev => (prev + 1) as any);
            }}
          >
            Avançar
            <ChevronRight className="h-4 w-4 ml-1" />
          </Button>
        ) : (
          <Button
            size="sm"
            className="bg-primary"
            disabled={createConditional.isPending}
            onClick={handleFinish}
          >
            {createConditional.isPending ? "Criando..." : "Confirmar e Criar Condicional"}
          </Button>
        )}
      </div>
    </div>
  );
}
