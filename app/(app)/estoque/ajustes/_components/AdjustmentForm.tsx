"use client";

import { useState, useMemo, useEffect } from "react";
import { useQuery } from "@tanstack/react-query";
import { toast } from "sonner";
import { Check, X, Search, Barcode, PackageSearch, Inbox } from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { Badge } from "@/components/ui/badge";

import { useCreateStockAdjustment } from "@/hooks/useStockAdjustments";
import { useStockBalance } from "@/hooks/useStockBalances";
import { apiFetch } from "@/lib/apiFetch";

type Branch = { id: string; name: string };
interface Product {
  id: string;
  productVariantId?: string;
  name: string;
  sku: string;
};

interface AdjustmentFormProps {
  onSuccess: () => void;
  onCancel: () => void;
}

export function AdjustmentForm({ onSuccess, onCancel }: AdjustmentFormProps) {
  const [branchId, setBranchId] = useState("");
  const [warehouseId, setWarehouseId] = useState("");
  const [productId, setProductId] = useState("");
  const [productVariantId, setProductVariantId] = useState("");
  
  const [targetQuantity, setTargetQuantity] = useState("");
  const [reasonCode, setReasonCode] = useState("CYCLE_COUNT");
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

  const { data: products } = useQuery<Product[]>({
    queryKey: ["products-search", debouncedSearch],
    queryFn: async () => {
      const qs = new URLSearchParams({ page: "1", pageSize: "20" });
      if (debouncedSearch) qs.set("search", debouncedSearch);
      
      const payload = await apiFetch<any>(`/api/stock/balances?${qs.toString()}`);
      return (payload?.items ?? []).map((x: any) => ({
        id: x.productId,
        productVariantId: x.productVariantId,
        name: x.productName,
        sku: x.sku
      }));
    }
  });

  const { data: balance, isLoading: loadingBalance } = useStockBalance(
    { branchId, warehouseId, productId, productVariantId },
    !!branchId && !!warehouseId && !!productId
  );

  const targetQtyNum = parseFloat(targetQuantity);
  const diff = isNaN(targetQtyNum) ? 0 : targetQtyNum - (balance?.physicalQuantity ?? 0);
  const hasDiff = !isNaN(targetQtyNum) && diff !== 0;

  const createMutation = useCreateStockAdjustment();

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!branchId || !warehouseId || !productId) {
      toast.error("Preencha filial, depósito e produto.");
      return;
    }
    if (isNaN(targetQtyNum)) {
      toast.error("Informe a quantidade física contada.");
      return;
    }
    if (!hasDiff) {
      toast.error("Nenhuma diferença encontrada para ajuste.");
      return;
    }

    createMutation.mutate(
      {
        branchId,
        warehouseId,
        productId,
        productVariantId: productVariantId || null,
        targetPhysicalQuantity: targetQtyNum,
        reasonCode,
        notes
      },
      {
        onSuccess: () => {
          toast.success("Ajuste registrado com sucesso.");
          onSuccess();
        },
        onError: (err: any) => {
          // The proxy /apiFetch translates backend codes.
          toast.error("Erro ao registrar ajuste", { description: err.message });
        }
      }
    );
  };

  return (
    <form onSubmit={handleSubmit} className="flex-1 overflow-hidden flex flex-col">
      {/* HEADER / TOP FIELDS */}
      <div className="p-6 border-b shrink-0 bg-muted/10 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="space-y-2">
          <Label>Filial</Label>
          <Select value={branchId} onValueChange={setBranchId}>
            <SelectTrigger className="bg-background"><SelectValue placeholder="Selecione a filial" /></SelectTrigger>
            <SelectContent>
              {branches?.map(b => (
                <SelectItem key={b.id} value={b.id}>{b.name}</SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>
        
        <div className="space-y-2">
          <Label>Depósito</Label>
          <Input 
            placeholder="Ex: WAREHOUSE-01" 
            value={warehouseId} 
            onChange={e => setWarehouseId(e.target.value)} 
            className="bg-background"
          />
        </div>

        <div className="space-y-2">
          <Label>Motivo do Ajuste</Label>
          <Select value={reasonCode} onValueChange={setReasonCode}>
            <SelectTrigger className="bg-background"><SelectValue /></SelectTrigger>
            <SelectContent>
              <SelectItem value="CYCLE_COUNT">Contagem de Ciclo</SelectItem>
              <SelectItem value="DAMAGE">Avaria / Dano</SelectItem>
              <SelectItem value="EXPIRATION">Vencimento</SelectItem>
              <SelectItem value="LOSS">Perda / Extravio</SelectItem>
              <SelectItem value="FOUND">Encontrado</SelectItem>
            </SelectContent>
          </Select>
        </div>

        <div className="space-y-2">
          <Label>Buscar Produto / Bipar SKU</Label>
          <Select value={`${productId}-${productVariantId || ""}`} onValueChange={(v) => {
            const [pId, vId] = v.split("-");
            setProductId(pId);
            setProductVariantId(vId || "");
          }}>
            <SelectTrigger className="bg-background h-10 w-full flex items-center justify-between">
              <div className="flex items-center gap-2">
                <Barcode className="h-4 w-4 text-muted-foreground" />
                <SelectValue placeholder="Bipar SKU ou buscar produto..." />
              </div>
            </SelectTrigger>
            <SelectContent>
              <div className="p-2 relative">
                <Search className="absolute left-5 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
                <Input 
                  placeholder="Buscar por nome ou SKU..." 
                  value={productSearch}
                  onChange={e => setProductSearch(e.target.value)}
                  className="pl-9 h-10"
                  onKeyDown={e => e.stopPropagation()}
                />
              </div>
              {products?.map(p => (
                <SelectItem key={`${p.id}-${p.productVariantId || ""}`} value={`${p.id}-${p.productVariantId || ""}`}>
                  {p.sku ? `[${p.sku}] ` : ""}{p.name} {p.productVariantId ? "(Variante)" : ""}
                </SelectItem>
              ))}
              {products?.length === 0 && (
                <div className="p-4 text-sm text-muted-foreground text-center flex flex-col items-center">
                  <PackageSearch className="h-8 w-8 mb-2 opacity-20" />
                  Nenhum produto encontrado.
                </div>
              )}
            </SelectContent>
          </Select>
        </div>
      </div>

      {/* CENTRAL AREA */}
      <div className="flex-1 overflow-auto p-6 bg-background space-y-6">
        <div className="space-y-2">
          <Label>Observações Gerais</Label>
          <Textarea 
            placeholder="Justificativa do ajuste ou detalhes adicionais..." 
            value={notes} 
            onChange={e => setNotes(e.target.value)} 
            rows={2}
          />
        </div>

        <div>
          <h3 className="font-semibold text-lg text-foreground mb-4">Lançamento do Saldo Físico</h3>
          
          <div className="rounded-xl border bg-card flex-1 flex flex-col overflow-hidden shadow-sm">
            <table className="w-full text-sm">
              <thead className="bg-muted/40 border-b sticky top-0 z-10">
                <tr>
                  <th className="h-11 px-4 text-left font-semibold text-muted-foreground">Produto Selecionado</th>
                  <th className="h-11 px-4 text-right font-semibold text-muted-foreground w-32">Saldo Atual</th>
                  <th className="h-11 px-4 text-right font-semibold text-muted-foreground w-40">Nova Contagem</th>
                  <th className="h-11 px-4 text-center font-semibold text-muted-foreground w-32">Diferença</th>
                </tr>
              </thead>
              <tbody>
                {!productId ? (
                  <tr>
                    <td colSpan={4} className="h-48 text-center text-muted-foreground">
                      <div className="flex flex-col items-center justify-center">
                         <Inbox className="h-8 w-8 mb-2 opacity-40 text-muted-foreground" />
                         <p>Selecione um produto, filial e depósito acima para realizar o ajuste.</p>
                      </div>
                    </td>
                  </tr>
                ) : loadingBalance ? (
                  <tr>
                    <td colSpan={4} className="h-24 text-center text-muted-foreground animate-pulse">
                      Consultando saldo real do produto...
                    </td>
                  </tr>
                ) : (
                  <tr className="border-b last:border-0 hover:bg-muted/30 transition-colors group">
                    <td className="p-4">
                      <div className="font-medium text-foreground">
                        {products?.find(p => p.id === productId)?.name || "Produto Selecionado"}
                      </div>
                      <div className="text-xs text-muted-foreground mt-1">
                        Disponível: {balance?.availableQuantity || 0} | Reservado: {balance?.reservedQuantity || 0}
                      </div>
                    </td>
                    <td className="p-4 text-right tabular-nums text-lg font-medium text-muted-foreground">
                      {balance?.physicalQuantity ?? 0}
                    </td>
                    <td className="p-4 text-right">
                      <Input 
                        type="number" 
                        step="0.01"
                        value={targetQuantity} 
                        onChange={e => setTargetQuantity(e.target.value)}
                        placeholder="Ex: 10" 
                        className="text-right w-full"
                      />
                    </td>
                    <td className="p-4 text-center">
                      {!isNaN(targetQtyNum) ? (
                         <Badge variant={diff === 0 ? "outline" : (diff > 0 ? "default" : "destructive")} className="text-sm px-3 py-1 font-mono">
                           {diff > 0 ? "+" : ""}{diff}
                         </Badge>
                      ) : <span className="text-muted-foreground">-</span>}
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      </div>

      {/* FOOTER */}
      <div className="p-6 border-t shrink-0 flex items-center justify-between bg-muted/10">
        <div>
          <span className="text-muted-foreground text-sm">Resumo do Ajuste</span>
          <div className="text-lg font-bold text-foreground mt-0.5">
            {!isNaN(targetQtyNum) && hasDiff ? (
              <span className={diff > 0 ? "text-emerald-600 dark:text-emerald-400" : "text-rose-600 dark:text-rose-400"}>
                {diff > 0 ? `Adicionando ${diff} itens` : `Removendo ${Math.abs(diff)} itens`}
              </span>
            ) : (
              <span className="text-muted-foreground font-normal">Nenhuma alteração de saldo</span>
            )}
          </div>
        </div>
        <div className="flex items-center gap-2">
          <Button variant="outline" type="button" onClick={onCancel} disabled={createMutation.isPending}>
            Cancelar
          </Button>
          <Button type="submit" disabled={!hasDiff || createMutation.isPending}>
            {createMutation.isPending ? "Registrando..." : "Confirmar Ajuste"}
          </Button>
        </div>
      </div>
    </form>
  );
}
