"use client";

import { useState, useEffect } from "react";
import { toast } from "sonner";
import { ArrowRight, Plus, Trash2, Store, Truck, Search, Barcode } from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { useQuery } from "@tanstack/react-query";

import { useRequestStockTransfer } from "@/hooks/useStockTransfers";
import { apiFetch } from "@/lib/apiFetch";

type Branch = { id: string; name: string };
type Warehouse = { id: string; name: string; branchId: string };
type Product = { id: string; productVariantId?: string; name: string; sku?: string };

interface TransferFormProps {
  onSuccess: () => void;
  onCancel: () => void;
}

interface TransferItem {
  productId: string;
  productVariantId?: string;
  name?: string;
  sku?: string;
  quantity: string;
}

export function TransferForm({ onSuccess, onCancel }: TransferFormProps) {
  const [originBranchId, setOriginBranchId] = useState("");
  const [originWarehouseId, setOriginWarehouseId] = useState("");
  const [destinationBranchId, setDestinationBranchId] = useState("");
  const [destinationWarehouseId, setDestinationWarehouseId] = useState("");
  
  const [items, setItems] = useState<TransferItem[]>([]);
  const [notes, setNotes] = useState("");
  
  const [productSearch, setProductSearch] = useState("");
  const [debouncedSearch, setDebouncedSearch] = useState("");

  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(productSearch), 500);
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
      } catch (e) {
        return [];
      }
    }
  });

  const originWarehouses = allWarehouses?.filter(w => w.branchId === originBranchId) ?? [];
  const destinationWarehouses = allWarehouses?.filter(w => w.branchId === destinationBranchId) ?? [];

  const { data: searchResults } = useQuery<Product[]>({
    queryKey: ["products-search", debouncedSearch],
    queryFn: async () => {
      if (!debouncedSearch) return [];
      const qs = new URLSearchParams({ page: "1", pageSize: "20", search: debouncedSearch });
      const payload = await apiFetch<any>(`/api/inventory/balances?${qs.toString()}`);
      return (payload?.items ?? []).map((x: any) => ({
        id: x.productId,
        productVariantId: x.productVariantId,
        name: x.productName,
        sku: x.sku
      }));
    },
    enabled: debouncedSearch.length > 0
  });

  const requestMutation = useRequestStockTransfer();

  const handleBipar = (e?: React.KeyboardEvent | React.MouseEvent) => {
    if (e && 'key' in e && e.key !== 'Enter') return;
    if (e) e.preventDefault();

    if (!productSearch.trim()) return;

    if (searchResults && searchResults.length > 0) {
      // Pega o primeiro resultado exato do SKU ou o primeiro da lista
      const exactMatch = searchResults.find(p => p.sku?.toLowerCase() === productSearch.toLowerCase().trim());
      const productToAdd = exactMatch || searchResults[0];

      // Verifica se já existe na lista
      const existingIndex = items.findIndex(i => i.productId === productToAdd.id && i.productVariantId === productToAdd.productVariantId);
      
      if (existingIndex >= 0) {
        // Incrementa
        const newItems = [...items];
        const currentQty = parseFloat(newItems[existingIndex].quantity) || 0;
        newItems[existingIndex].quantity = (currentQty + 1).toString();
        setItems(newItems);
        toast.success(`+1 ${productToAdd.name} adicionado.`);
      } else {
        // Novo item
        setItems([{ 
          productId: productToAdd.id, 
          productVariantId: productToAdd.productVariantId, 
          name: productToAdd.name,
          sku: productToAdd.sku,
          quantity: "1" 
        }, ...items]);
        toast.success(`${productToAdd.name} adicionado à lista.`);
      }
      setProductSearch("");
    } else {
      toast.error("Produto não encontrado para o código informado.");
    }
  };

  const handleRemoveItem = (index: number) => {
    setItems(items.filter((_, i) => i !== index));
  };

  const updateItemQty = (index: number, quantity: string) => {
    const newItems = [...items];
    newItems[index].quantity = quantity;
    setItems(newItems);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!originBranchId || !originWarehouseId || !destinationBranchId || !destinationWarehouseId) {
      toast.error("Preencha as informações de origem e destino.");
      return;
    }
    
    if (originBranchId === destinationBranchId && originWarehouseId === destinationWarehouseId) {
      toast.error("Origem e Destino não podem ser iguais.");
      return;
    }

    const validItems = items.filter(i => i.productId && parseFloat(i.quantity) > 0);
    if (validItems.length === 0) {
      toast.error("Adicione pelo menos um produto com quantidade válida.");
      return;
    }

    requestMutation.mutate(
      {
        originBranchId,
        originWarehouseId,
        destinationBranchId,
        destinationWarehouseId,
        notes,
        items: validItems.map(i => ({
          productId: i.productId,
          productVariantId: i.productVariantId || null,
          requestedQuantity: parseFloat(i.quantity)
        }))
      },
      {
        onSuccess: () => {
          toast.success("Transferência solicitada com sucesso.");
          onSuccess();
        },
        onError: (err: any) => {
          toast.error("Erro ao solicitar transferência", { description: err.message });
        }
      }
    );
  };

  return (
    <form onSubmit={handleSubmit} className="flex-1 overflow-hidden flex flex-col">
      {/* HEADER / STRUCTURED CARDS */}
      <div className="p-6 border-b shrink-0 bg-muted/5 grid grid-cols-1 lg:grid-cols-2 gap-6 relative">
        
        {/* Seta Decorativa */}
        <div className="hidden lg:flex absolute left-1/2 top-1/2 -translate-x-1/2 -translate-y-1/2 z-10 bg-muted/5 p-2 rounded-full">
          <div className="bg-background border shadow-sm h-10 w-10 rounded-full flex items-center justify-center text-muted-foreground">
            <ArrowRight className="h-5 w-5" />
          </div>
        </div>

        {/* Card Origem */}
        <div className="rounded-xl border bg-card p-5 shadow-sm space-y-4 relative overflow-hidden h-full flex flex-col">
          <div className="absolute top-0 left-0 w-1 h-full bg-rose-500/80"></div>
          <div className="flex items-center gap-3 text-foreground">
            <div className="h-8 w-8 rounded-full bg-rose-500/10 flex items-center justify-center text-rose-600">
              <Store className="h-4 w-4" />
            </div>
            <div>
              <h4 className="font-bold text-sm">Origem da Mercadoria</h4>
              <p className="text-xs text-muted-foreground">De onde o estoque sairá.</p>
            </div>
          </div>
          <div className="grid grid-cols-2 gap-4 pt-2 mt-auto">
            <div className="space-y-1.5">
              <Label className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Filial</Label>
              <Select value={originBranchId} onValueChange={setOriginBranchId}>
                <SelectTrigger className="bg-background h-10"><SelectValue placeholder="Selecione" /></SelectTrigger>
                <SelectContent>
                  {branches?.map(b => (
                    <SelectItem key={b.id} value={b.id}>{b.name}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="space-y-1.5">
              <Label className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Depósito</Label>
              {originWarehouses.length > 0 ? (
                <Select value={originWarehouseId} onValueChange={setOriginWarehouseId}>
                  <SelectTrigger className="bg-background h-10"><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    {originWarehouses.map(w => (
                      <SelectItem key={w.id} value={w.id}>{w.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              ) : (
                <Input 
                  placeholder="Ex: WAREHOUSE-01" 
                  value={originWarehouseId} 
                  onChange={e => setOriginWarehouseId(e.target.value)} 
                  className="bg-background h-10"
                />
              )}
            </div>
          </div>
        </div>

        {/* Card Destino */}
        <div className="rounded-xl border bg-card p-5 shadow-sm space-y-4 relative overflow-hidden h-full flex flex-col">
          <div className="absolute top-0 left-0 w-1 h-full bg-emerald-500/80"></div>
          <div className="flex items-center justify-between">
            <div className="flex items-center gap-3 text-foreground">
              <div className="h-8 w-8 rounded-full bg-emerald-500/10 flex items-center justify-center text-emerald-600">
                <Truck className="h-4 w-4" />
              </div>
              <div>
                <h4 className="font-bold text-sm">Destino & Motivo</h4>
                <p className="text-xs text-muted-foreground">Para onde o estoque irá.</p>
              </div>
            </div>
          </div>
          <div className="grid grid-cols-2 gap-4 pt-2">
            <div className="space-y-1.5">
              <Label className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Filial</Label>
              <Select value={destinationBranchId} onValueChange={setDestinationBranchId}>
                <SelectTrigger className="bg-background h-10"><SelectValue placeholder="Selecione" /></SelectTrigger>
                <SelectContent>
                  {branches?.map(b => (
                    <SelectItem key={b.id} value={b.id}>{b.name}</SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="space-y-1.5">
              <Label className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Depósito</Label>
              {destinationWarehouses.length > 0 ? (
                <Select value={destinationWarehouseId} onValueChange={setDestinationWarehouseId}>
                  <SelectTrigger className="bg-background h-10"><SelectValue placeholder="Selecione" /></SelectTrigger>
                  <SelectContent>
                    {destinationWarehouses.map(w => (
                      <SelectItem key={w.id} value={w.id}>{w.name}</SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              ) : (
                <Input 
                  placeholder="Ex: LOJA" 
                  value={destinationWarehouseId} 
                  onChange={e => setDestinationWarehouseId(e.target.value)} 
                  className="bg-background h-10"
                />
              )}
            </div>
            <div className="col-span-2 space-y-1.5">
              <Label className="text-xs font-semibold text-muted-foreground uppercase tracking-wider">Motivo / Observações</Label>
              <Input 
                value={notes} 
                onChange={e => setNotes(e.target.value)}
                placeholder="Qual o motivo desta transferência? Ex: Reposição de vitrine." 
                className="bg-background h-10"
              />
            </div>
          </div>
        </div>

      </div>

      {/* CENTRAL AREA - BIPAR & GRID */}
      <div className="flex-1 overflow-hidden p-6 bg-background flex flex-col gap-4">
        
        <div className="flex flex-col gap-1 mb-2">
          <h3 className="font-semibold text-lg text-foreground flex items-center gap-2">
            Itens da Transferência
            <span className="bg-primary/10 text-primary text-[10px] px-2 py-0.5 rounded-full uppercase tracking-wider font-bold">
              {items.length} Lançamentos
            </span>
          </h3>
          <p className="text-sm text-muted-foreground">Bipe o código de barras ou pesquise o produto para adicionar à lista.</p>
        </div>

        {/* Barra de Pesquisa / Bipar */}
        <div className="flex flex-col sm:flex-row items-center gap-3 p-4 rounded-xl border bg-muted/10 shadow-inner">
          <div className="relative flex-1 w-full">
            <Barcode className="absolute left-3 top-1/2 -translate-y-1/2 h-5 w-5 text-primary" />
            <Input
              placeholder="Bipar SKU, Código de Barras ou Nome... [Pressione Enter]"
              value={productSearch}
              onChange={e => setProductSearch(e.target.value)}
              onKeyDown={handleBipar}
              className="pl-10 h-12 bg-background font-medium text-base shadow-sm border-primary/20 focus-visible:ring-primary/50 focus-visible:border-primary"
              autoFocus
            />
            {debouncedSearch && searchResults && searchResults.length > 0 && (
              <div className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-muted-foreground font-medium">
                {searchResults.length} enc. (Enter para adic.)
              </div>
            )}
          </div>
          <Button type="button" onClick={handleBipar} className="h-12 px-6 w-full sm:w-auto shadow-sm">
            <Plus className="h-5 w-5 mr-2" /> Inserir
          </Button>
        </div>

        {/* Tabela */}
        <div className="rounded-xl border bg-card flex-1 flex flex-col overflow-hidden shadow-sm">
          <table className="w-full text-sm">
            <thead className="bg-muted/40 border-b sticky top-0 z-10">
              <tr>
                <th className="h-11 px-4 text-left font-semibold text-muted-foreground w-16 text-center">#</th>
                <th className="h-11 px-4 text-left font-semibold text-muted-foreground">Produto Localizado</th>
                <th className="h-11 px-4 text-left font-semibold text-muted-foreground w-32">SKU</th>
                <th className="h-11 px-4 text-right font-semibold text-muted-foreground w-40">Quantidade</th>
                <th className="h-11 px-4 text-center font-semibold text-muted-foreground w-16"></th>
              </tr>
            </thead>
            <tbody className="overflow-y-auto">
              {items.length === 0 ? (
                <tr>
                  <td colSpan={5} className="h-40 text-center">
                    <div className="flex flex-col items-center justify-center text-muted-foreground space-y-3">
                      <Barcode className="h-12 w-12 text-muted-foreground/30" />
                      <p className="font-medium">Nenhum produto adicionado</p>
                      <p className="text-xs">Utilize a barra de pesquisa acima para bipar os itens.</p>
                    </div>
                  </td>
                </tr>
              ) : (
                items.map((item, index) => (
                  <tr key={`${item.productId}-${item.productVariantId}-${index}`} className="border-b last:border-0 hover:bg-muted/30 transition-colors group">
                    <td className="px-4 py-3 text-center text-muted-foreground font-mono">{items.length - index}</td>
                    <td className="px-4 py-3 font-medium text-foreground">
                      {item.name || "Produto Desconhecido"}
                      {item.productVariantId && <span className="ml-2 text-xs text-muted-foreground font-normal">(Variação)</span>}
                    </td>
                    <td className="px-4 py-3 text-muted-foreground font-mono text-xs">
                      {item.sku || "N/A"}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Input 
                        type="number" 
                        step="1"
                        min="1"
                        value={item.quantity} 
                        onChange={e => updateItemQty(index, e.target.value)}
                        className="text-right h-9 w-24 ml-auto font-bold bg-background shadow-sm"
                      />
                    </td>
                    <td className="px-4 py-3 text-center">
                      <Button 
                        type="button" 
                        variant="ghost" 
                        size="icon" 
                        className="h-8 w-8 text-rose-400 opacity-0 group-hover:opacity-100 transition-opacity hover:text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-500/10"
                        onClick={() => handleRemoveItem(index)}
                      >
                        <Trash2 className="h-4 w-4" />
                      </Button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* FOOTER */}
      <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/5">
        <div>
          <span className="text-muted-foreground text-sm font-medium">Resumo da Transferência</span>
          <div className="text-2xl font-black text-foreground mt-0.5 tracking-tight">
            {items.filter(i => parseFloat(i.quantity) > 0).reduce((acc, i) => acc + parseFloat(i.quantity), 0)} <span className="text-base font-semibold text-muted-foreground">Itens</span>
          </div>
        </div>
        <div className="flex items-center gap-3">
          <Button variant="outline" type="button" onClick={onCancel} disabled={requestMutation.isPending} className="h-11 px-6">
            Cancelar
          </Button>
          <Button type="submit" disabled={requestMutation.isPending || items.length === 0} className="h-11 px-8 font-bold text-base shadow-md">
            {requestMutation.isPending ? "Processando..." : "Solicitar Transferência"}
          </Button>
        </div>
      </div>
    </form>
  );
}
