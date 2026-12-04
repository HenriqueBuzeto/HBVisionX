"use client";

import { useState, useMemo } from "react";
import { toast } from "sonner";
import {
  Package,
  Calendar,
  Building2,
  Store,
  ChevronLeft,
  ChevronRight,
  ShieldCheck,
  Search,
  Plus,
  Trash2,
  AlertCircle,
  FileText,
  DollarSign
} from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Badge } from "@/components/ui/badge";
import { Textarea } from "@/components/ui/textarea";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { useConsignmentAgreements } from "@/hooks/useConsignmentAgreements";

type Branch = { id: string; name: string; cnpj?: string };
type Warehouse = { id: string; name: string; branchId: string };
type Supplier = { id: string; name: string; document?: string };
type CatalogProduct = {
  productId: string;
  name: string;
  sku?: string;
  brand?: string;
  gtin?: string;
  availableQuantity?: number;
  costPrice?: number;
};

interface ConsignmentItemForm {
  productId: string;
  name: string;
  sku?: string;
  brand?: string;
  gtin?: string;
  availableQuantity: number;
  quantity: number;
  unitAgreedPrice: number;
}

interface ConsignmentCreateWizardProps {
  onSuccess: () => void;
  onCancel: () => void;
}

export function ConsignmentCreateWizard({ onSuccess, onCancel }: ConsignmentCreateWizardProps) {
  const [currentStep, setCurrentStep] = useState<1 | 2 | 3 | 4>(1);
  const { createConsignment } = useConsignmentAgreements();

  // Etapa 1: Modalidade e Parceiro
  const [modality, setModality] = useState<"INBOUND_CONSIGNMENT" | "OUTBOUND_CONSIGNMENT">("INBOUND_CONSIGNMENT");
  const [branchId, setBranchId] = useState("");
  const [warehouseId, setWarehouseId] = useState("");
  const [supplierId, setSupplierId] = useState("");
  const [partnerBranchId, setPartnerBranchId] = useState("");
  const [supplierSearch, setSupplierSearch] = useState("");

  // Etapa 2: Produtos
  const [productSearch, setProductSearch] = useState("");
  const [items, setItems] = useState<ConsignmentItemForm[]>([]);

  // Etapa 3: Contrato e Condições
  const [durationDays, setDurationDays] = useState(30);
  const [commissionPercentage, setCommissionPercentage] = useState(15);
  const [settlementTerms, setSettlementTerms] = useState("Acerto quinzenal após emissão de NF de venda");
  const [notes, setNotes] = useState("");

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

  // Filiais parceiras para Outbound
  const partnerBranches = useMemo(
    () => branches.filter(b => b.id !== branchId),
    [branches, branchId]
  );

  // Fornecedores para Inbound
  const { data: suppliers = [], isFetching: isSearchingSuppliers } = useQuery<Supplier[]>({
    queryKey: ["suppliers-search", supplierSearch],
    queryFn: async () => {
      const params = new URLSearchParams({ pageSize: "20" });
      if (supplierSearch) params.append("search", supplierSearch);
      const res = await fetch(`/api/cadastros/fornecedores?${params.toString()}`);
      if (!res.ok) return [];
      const json = await res.json();
      return (json.items ?? json ?? []).map((s: any) => ({
        id: s.id,
        name: s.name ?? s.razaoSocial ?? s.nomeFantasia ?? "Fornecedor",
        document: s.document ?? s.cnpj ?? s.cpf
      }));
    },
    enabled: modality === "INBOUND_CONSIGNMENT"
  });

  // Produtos disponíveis (se Outbound consulta saldo no depósito; se Inbound consulta catálogo geral)
  const { data: catalogProducts = [], isFetching: isSearchingProducts } = useQuery<CatalogProduct[]>({
    queryKey: ["consignment-products-search", modality, branchId, warehouseId, productSearch],
    queryFn: async () => {
      if (modality === "OUTBOUND_CONSIGNMENT") {
        if (!branchId || !warehouseId) return [];
        const qs = new URLSearchParams({
          page: "1",
          pageSize: "20",
          branchId,
          warehouseId,
          search: productSearch
        });
        const res = await fetch(`/api/stock/balances?${qs.toString()}`);
        if (!res.ok) return [];
        const json = await res.json();
        return (json.items ?? json ?? []).map((x: any) => ({
          productId: x.productId,
          name: x.productName ?? x.name ?? "Produto",
          sku: x.sku ?? "",
          brand: x.brand ?? "",
          gtin: x.gtin ?? "",
          availableQuantity: x.availableQuantity ?? 0,
          costPrice: x.averageCost ?? x.costPrice ?? 0
        }));
      } else {
        const qs = new URLSearchParams({ pageSize: "20", search: productSearch });
        const res = await fetch(`/api/cadastros/produtos?${qs.toString()}`);
        if (!res.ok) return [];
        const json = await res.json();
        return (json.items ?? json ?? []).map((p: any) => ({
          productId: p.id,
          name: p.name ?? p.nome ?? "Produto",
          sku: p.sku ?? p.codigo ?? "",
          brand: p.brand ?? p.marca ?? "",
          gtin: p.gtin ?? p.ean ?? "",
          availableQuantity: 9999, // Entrada de fornecedor não depende de saldo próprio
          costPrice: p.costPrice ?? p.precoCusto ?? 0
        }));
      }
    },
    enabled: currentStep === 2
  });

  const handleAddItem = (prod: CatalogProduct) => {
    if (items.some(it => it.productId === prod.productId)) {
      toast.info("Produto já adicionado. Ajuste a quantidade na tabela.");
      return;
    }
    if (modality === "OUTBOUND_CONSIGNMENT" && (prod.availableQuantity ?? 0) <= 0) {
      toast.error("Produto sem saldo disponível no depósito para remessa.");
      return;
    }

    setItems(prev => [
      ...prev,
      {
        productId: prod.productId,
        name: prod.name,
        sku: prod.sku,
        brand: prod.brand,
        gtin: prod.gtin,
        availableQuantity: prod.availableQuantity ?? 0,
        quantity: 1,
        unitAgreedPrice: prod.costPrice && prod.costPrice > 0 ? prod.costPrice : 150
      }
    ]);
  };

  const handleUpdateItemQty = (productId: string, val: number) => {
    setItems(prev =>
      prev.map(it => {
        if (it.productId !== productId) return it;
        const maxVal = modality === "OUTBOUND_CONSIGNMENT" ? it.availableQuantity : 999999;
        const valid = Math.max(1, Math.min(maxVal, val));
        return { ...it, quantity: valid };
      })
    );
  };

  const handleUpdateItemPrice = (productId: string, val: number) => {
    setItems(prev =>
      prev.map(it => {
        if (it.productId !== productId) return it;
        return { ...it, unitAgreedPrice: Math.max(0, val) };
      })
    );
  };

  const handleRemoveItem = (productId: string) => {
    setItems(prev => prev.filter(it => it.productId !== productId));
  };

  const totalAgreedValue = useMemo(() => {
    return items.reduce((acc, it) => acc + it.quantity * it.unitAgreedPrice, 0);
  }, [items]);

  const totalPieces = useMemo(() => {
    return items.reduce((acc, it) => acc + it.quantity, 0);
  }, [items]);

  const selectedSupplier = useMemo(
    () => suppliers.find(s => s.id === supplierId),
    [suppliers, supplierId]
  );

  const selectedBranch = useMemo(
    () => branches.find(b => b.id === branchId),
    [branches, branchId]
  );

  const selectedPartnerBranch = useMemo(
    () => branches.find(b => b.id === partnerBranchId),
    [branches, partnerBranchId]
  );

  const selectedWarehouse = useMemo(
    () => allWarehouses.find(w => w.id === warehouseId),
    [allWarehouses, warehouseId]
  );

  // Validação de etapas
  const canProceedStep1 = branchId && warehouseId && (modality === "INBOUND_CONSIGNMENT" ? !!supplierId : !!partnerBranchId);
  const canProceedStep2 = items.length > 0;
  const canProceedStep3 = durationDays > 0;

  const handleFinish = async () => {
    try {
      const startDate = new Date().toISOString();
      const endDate = new Date(Date.now() + durationDays * 24 * 60 * 60 * 1000).toISOString();

      await createConsignment.mutateAsync({
        modality,
        branchId,
        warehouseId,
        supplierId: modality === "INBOUND_CONSIGNMENT" ? supplierId : undefined,
        partnerBranchId: modality === "OUTBOUND_CONSIGNMENT" ? partnerBranchId : undefined,
        startDate,
        endDate,
        commissionPercentage: Number(commissionPercentage) || 0,
        settlementTerms,
        notes,
        items: items.map(it => ({
          productId: it.productId,
          quantity: it.quantity,
          unitAgreedPrice: it.unitAgreedPrice
        }))
      });

      toast.success("Contrato de consignação criado com sucesso!");
      onSuccess();
    } catch (err: any) {
      toast.error(err.message || "Erro ao salvar contrato de consignação.");
    }
  };

  return (
    <div className="flex flex-col gap-6 py-2">
      {/* Stepper Progress */}
      <div className="flex items-center justify-between border-b pb-4">
        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 1 ? "bg-primary text-primary-foreground shadow" : "bg-muted text-muted-foreground"
            }`}
          >
            1
          </div>
          <div>
            <div className="text-sm font-semibold">Modalidade & Parceiro</div>
            <div className="text-xs text-muted-foreground">Tipo de contrato e agentes</div>
          </div>
        </div>

        <div className="h-0.5 w-8 bg-muted hidden sm:block" />

        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 2 ? "bg-primary text-primary-foreground shadow" : "bg-muted text-muted-foreground"
            }`}
          >
            2
          </div>
          <div>
            <div className="text-sm font-semibold">Produtos & Valores</div>
            <div className="text-xs text-muted-foreground">Itens e preços pactuados</div>
          </div>
        </div>

        <div className="h-0.5 w-8 bg-muted hidden sm:block" />

        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 3 ? "bg-primary text-primary-foreground shadow" : "bg-muted text-muted-foreground"
            }`}
          >
            3
          </div>
          <div>
            <div className="text-sm font-semibold">Condições Comerciais</div>
            <div className="text-xs text-muted-foreground">Prazo, comissão e CFOP</div>
          </div>
        </div>

        <div className="h-0.5 w-8 bg-muted hidden sm:block" />

        <div className="flex items-center gap-3">
          <div
            className={`flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold transition-colors ${
              currentStep === 4 ? "bg-primary text-primary-foreground shadow" : "bg-muted text-muted-foreground"
            }`}
          >
            4
          </div>
          <div>
            <div className="text-sm font-semibold">Revisão</div>
            <div className="text-xs text-muted-foreground">Validação final</div>
          </div>
        </div>
      </div>

      {/* ETAPA 1 */}
      {currentStep === 1 && (
        <div className="space-y-4">
          <div className="space-y-2">
            <Label className="text-xs font-semibold">Modalidade da Consignação</Label>
            <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
              <div
                onClick={() => setModality("INBOUND_CONSIGNMENT")}
                className={`p-4 border rounded-xl cursor-pointer transition-all ${
                  modality === "INBOUND_CONSIGNMENT"
                    ? "border-primary bg-primary/5 ring-1 ring-primary"
                    : "border-border hover:bg-muted/50"
                }`}
              >
                <div className="flex items-center justify-between">
                  <div className="font-semibold text-sm flex items-center gap-2">
                    <Building2 className="h-4 w-4 text-primary" />
                    Consignação Recebida (Inbound)
                  </div>
                  {modality === "INBOUND_CONSIGNMENT" && <Badge>Selecionado</Badge>}
                </div>
                <p className="text-xs text-muted-foreground mt-1.5 leading-relaxed">
                  Fornecedor envia mercadorias para nossa posse. Não compõe patrimônio da empresa até a venda ou acerto.
                </p>
                <div className="text-[11px] text-muted-foreground mt-2 font-mono">CFOP Entrada: 1.917 / 2.917</div>
              </div>

              <div
                onClick={() => setModality("OUTBOUND_CONSIGNMENT")}
                className={`p-4 border rounded-xl cursor-pointer transition-all ${
                  modality === "OUTBOUND_CONSIGNMENT"
                    ? "border-primary bg-primary/5 ring-1 ring-primary"
                    : "border-border hover:bg-muted/50"
                }`}
              >
                <div className="flex items-center justify-between">
                  <div className="font-semibold text-sm flex items-center gap-2">
                    <Store className="h-4 w-4 text-primary" />
                    Consignação Enviada (Outbound)
                  </div>
                  {modality === "OUTBOUND_CONSIGNMENT" && <Badge>Selecionado</Badge>}
                </div>
                <p className="text-xs text-muted-foreground mt-1.5 leading-relaxed">
                  Nossa ótica envia mercadorias próprias para parceiro. Continua em nosso patrimônio ativo.
                </p>
                <div className="text-[11px] text-muted-foreground mt-2 font-mono">CFOP Remessa: 5.917 / 6.917</div>
              </div>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div className="space-y-1.5">
              <Label className="text-xs">Nossa Filial Operacional</Label>
              <Select value={branchId} onValueChange={setBranchId}>
                <SelectTrigger>
                  <SelectValue placeholder="Selecione a filial..." />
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

            <div className="space-y-1.5">
              <Label className="text-xs">Depósito de Custódia</Label>
              <Select value={warehouseId} onValueChange={setWarehouseId} disabled={!branchId}>
                <SelectTrigger>
                  <SelectValue placeholder={branchId ? "Selecione o depósito..." : "Selecione a filial primeiro"} />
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

          {modality === "INBOUND_CONSIGNMENT" ? (
            <div className="space-y-2 border-t pt-3">
              <Label className="text-xs">Fornecedor Consignante</Label>
              <div className="relative">
                <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Pesquise fornecedor por nome ou CNPJ..."
                  className="pl-8"
                  value={supplierSearch}
                  onChange={e => setSupplierSearch(e.target.value)}
                />
              </div>
              <div className="max-h-40 overflow-y-auto border rounded-lg divide-y text-xs">
                {suppliers.length === 0 ? (
                  <div className="p-3 text-center text-muted-foreground">
                    {isSearchingSuppliers ? "Buscando fornecedores..." : "Nenhum fornecedor encontrado."}
                  </div>
                ) : (
                  suppliers.map(s => (
                    <div
                      key={s.id}
                      onClick={() => setSupplierId(s.id)}
                      className={`p-2.5 flex items-center justify-between cursor-pointer hover:bg-muted/50 ${
                        supplierId === s.id ? "bg-primary/10 font-semibold" : ""
                      }`}
                    >
                      <div>
                        <div>{s.name}</div>
                        <div className="text-[11px] text-muted-foreground font-mono">{s.document || "Sem CNPJ"}</div>
                      </div>
                      {supplierId === s.id && <Badge variant="secondary">Selecionado</Badge>}
                    </div>
                  ))
                )}
              </div>
            </div>
          ) : (
            <div className="space-y-2 border-t pt-3">
              <Label className="text-xs">Parceiro / Filial Destinatária</Label>
              <Select value={partnerBranchId} onValueChange={setPartnerBranchId}>
                <SelectTrigger>
                  <SelectValue placeholder="Selecione o estabelecimento parceiro..." />
                </SelectTrigger>
                <SelectContent>
                  {partnerBranches.map(pb => (
                    <SelectItem key={pb.id} value={pb.id}>
                      {pb.name} ({pb.cnpj || "CNPJ N/A"})
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
          )}

          <div className="flex justify-end gap-2 pt-4">
            <Button variant="outline" size="sm" onClick={onCancel}>
              Cancelar
            </Button>
            <Button size="sm" disabled={!canProceedStep1} onClick={() => setCurrentStep(2)}>
              Próximo: Produtos
              <ChevronRight className="h-4 w-4 ml-1" />
            </Button>
          </div>
        </div>
      )}

      {/* ETAPA 2 */}
      {currentStep === 2 && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row gap-3 items-end">
            <div className="flex-1 space-y-1.5 w-full">
              <Label className="text-xs">Buscar no Catálogo</Label>
              <div className="relative">
                <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                <Input
                  placeholder="Nome do produto, SKU, marca..."
                  className="pl-8 text-xs"
                  value={productSearch}
                  onChange={e => setProductSearch(e.target.value)}
                />
              </div>
            </div>
          </div>

          {/* Lista de Sugestões */}
          <div className="max-h-48 overflow-y-auto border rounded-lg divide-y text-xs">
            {catalogProducts.length === 0 ? (
              <div className="p-4 text-center text-muted-foreground">
                {isSearchingProducts ? "Buscando produtos..." : "Digite para buscar produtos no catálogo."}
              </div>
            ) : (
              catalogProducts.map(prod => (
                <div key={prod.productId} className="p-2.5 flex items-center justify-between hover:bg-muted/40">
                  <div className="space-y-0.5">
                    <div className="font-semibold text-foreground">{prod.name}</div>
                    <div className="text-[11px] text-muted-foreground flex items-center gap-2">
                      <span>SKU: {prod.sku || "N/A"}</span>
                      {prod.brand && <span>• Marca: {prod.brand}</span>}
                      {modality === "OUTBOUND_CONSIGNMENT" && (
                        <Badge variant="outline" className="text-[10px]">
                          Saldo Livre: {prod.availableQuantity} un
                        </Badge>
                      )}
                    </div>
                  </div>
                  <Button
                    size="sm"
                    variant="outline"
                    className="h-7 text-xs"
                    onClick={() => handleAddItem(prod)}
                  >
                    <Plus className="h-3 w-3 mr-1" /> Adicionar
                  </Button>
                </div>
              ))
            )}
          </div>

          {/* Tabela de Produtos Adicionados */}
          <div className="space-y-2">
            <div className="flex justify-between items-center">
              <Label className="text-xs font-semibold">Itens Selecionados ({items.length})</Label>
              <span className="text-xs text-muted-foreground font-mono">
                Total: {totalPieces} un | R$ {totalAgreedValue.toFixed(2)}
              </span>
            </div>

            <div className="border rounded-lg overflow-hidden">
              <Table>
                <TableHeader>
                  <TableRow className="text-xs">
                    <TableHead>Produto</TableHead>
                    <TableHead className="text-center w-28">Quantidade</TableHead>
                    <TableHead className="text-right w-36">Preço Pactuado (R$)</TableHead>
                    <TableHead className="text-right w-32">Total (R$)</TableHead>
                    <TableHead className="w-10"></TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {items.length === 0 ? (
                    <TableRow>
                      <TableCell colSpan={5} className="text-center py-6 text-muted-foreground text-xs">
                        Nenhum produto adicionado ao contrato.
                      </TableCell>
                    </TableRow>
                  ) : (
                    items.map(it => (
                      <TableRow key={it.productId} className="text-xs">
                        <TableCell>
                          <div className="font-semibold">{it.name}</div>
                          <div className="text-[11px] text-muted-foreground">SKU: {it.sku || "N/A"}</div>
                        </TableCell>
                        <TableCell className="text-center">
                          <Input
                            type="number"
                            min={1}
                            max={modality === "OUTBOUND_CONSIGNMENT" ? it.availableQuantity : 999999}
                            className="h-8 text-xs text-center font-bold"
                            value={it.quantity}
                            onChange={e => handleUpdateItemQty(it.productId, parseInt(e.target.value) || 1)}
                          />
                        </TableCell>
                        <TableCell className="text-right">
                          <Input
                            type="number"
                            step={0.01}
                            min={0}
                            className="h-8 text-xs text-right font-semibold"
                            value={it.unitAgreedPrice}
                            onChange={e => handleUpdateItemPrice(it.productId, parseFloat(e.target.value) || 0)}
                          />
                        </TableCell>
                        <TableCell className="text-right font-bold">
                          R$ {(it.quantity * it.unitAgreedPrice).toFixed(2)}
                        </TableCell>
                        <TableCell>
                          <Button
                            variant="ghost"
                            size="icon"
                            className="h-7 w-7 text-destructive hover:bg-destructive/10"
                            onClick={() => handleRemoveItem(it.productId)}
                          >
                            <Trash2 className="h-3.5 w-3.5" />
                          </Button>
                        </TableCell>
                      </TableRow>
                    ))
                  )}
                </TableBody>
              </Table>
            </div>
          </div>

          <div className="flex justify-between items-center pt-4 border-t">
            <Button variant="outline" size="sm" onClick={() => setCurrentStep(1)}>
              <ChevronLeft className="h-4 w-4 mr-1" />
              Voltar
            </Button>
            <Button size="sm" disabled={!canProceedStep2} onClick={() => setCurrentStep(3)}>
              Próximo: Condições
              <ChevronRight className="h-4 w-4 ml-1" />
            </Button>
          </div>
        </div>
      )}

      {/* ETAPA 3 */}
      {currentStep === 3 && (
        <div className="space-y-4">
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div className="space-y-1.5">
              <Label className="text-xs">Prazo de Vigência Inicial (Dias)</Label>
              <Input
                type="number"
                min={1}
                max={365}
                value={durationDays}
                onChange={e => setDurationDays(parseInt(e.target.value) || 30)}
              />
              <p className="text-[11px] text-muted-foreground">
                Data estimada de término: {new Date(Date.now() + durationDays * 24 * 60 * 60 * 1000).toLocaleDateString()}
              </p>
            </div>

            <div className="space-y-1.5">
              <Label className="text-xs">Percentual de Comissão (%)</Label>
              <Input
                type="number"
                min={0}
                max={100}
                step={0.5}
                value={commissionPercentage}
                onChange={e => setCommissionPercentage(parseFloat(e.target.value) || 0)}
              />
              <p className="text-[11px] text-muted-foreground">
                Aplicado sobre o valor liquidado no acerto financeiro
              </p>
            </div>
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Condições Comerciais e de Devolução</Label>
            <Input
              value={settlementTerms}
              onChange={e => setSettlementTerms(e.target.value)}
              placeholder="Ex: Acerto mensal, devoluções em embalagem original sem avarias"
            />
          </div>

          <div className="space-y-1.5">
            <Label className="text-xs">Observações do Contrato</Label>
            <Textarea
              rows={3}
              value={notes}
              onChange={e => setNotes(e.target.value)}
              placeholder="Cláusulas específicas, diretrizes de transporte ou seguro..."
            />
          </div>

          {/* Quadro de Requisitos Fiscais Automáticos */}
          <div className="p-3 bg-muted/40 border rounded-lg text-xs space-y-2">
            <div className="font-semibold flex items-center gap-1.5">
              <ShieldCheck className="h-4 w-4 text-primary" />
              Enquadramento Fiscal Automático do Backend
            </div>
            <div className="grid grid-cols-2 gap-2 text-[11px] text-muted-foreground">
              <div>
                Remessa / Entrada:{" "}
                <strong className="text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? "CFOP 1.917 / 2.917 (Entrada)" : "CFOP 5.917 / 6.917 (Remessa)"}
                </strong>
              </div>
              <div>
                Venda pelo Consignatário:{" "}
                <strong className="text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? "CFOP 5.115 / 6.115 (Venda da mercadoria)" : "CFOP 5.115 / 6.115 (Pelo parceiro)"}
                </strong>
              </div>
              <div>
                Devolução Simbólica / Faturamento:{" "}
                <strong className="text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? "CFOP 5.919 / 6.919 (Dev. Simbólica p/ Fornecedor)" : "CFOP 5.113 / 6.113 (Faturamento Ótica)"}
                </strong>
              </div>
              <div>
                Devolução Física (Não vendidas):{" "}
                <strong className="text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? "CFOP 5.918 / 6.918 (Retorno Fornecedor)" : "CFOP 1.918 / 2.918 (Retorno Matriz)"}
                </strong>
              </div>
              <div className="col-span-2 pt-1 border-t">
                Patrimônio Contábil:{" "}
                <strong className="text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? "Custódia de Terceiros (Patrimônio Alheio / Custo próprio zero)" : "Propriedade Própria em Poder de Terceiros (Patrimônio Ativo)"}
                </strong>
              </div>
            </div>
          </div>

          <div className="flex justify-between items-center pt-4 border-t">
            <Button variant="outline" size="sm" onClick={() => setCurrentStep(2)}>
              <ChevronLeft className="h-4 w-4 mr-1" />
              Voltar
            </Button>
            <Button size="sm" disabled={!canProceedStep3} onClick={() => setCurrentStep(4)}>
              Próximo: Revisão
              <ChevronRight className="h-4 w-4 ml-1" />
            </Button>
          </div>
        </div>
      )}

      {/* ETAPA 4 */}
      {currentStep === 4 && (
        <div className="space-y-4 text-xs">
          <div className="p-4 bg-muted/30 border rounded-xl space-y-3">
            <div className="flex items-center justify-between border-b pb-2">
              <div className="font-bold text-sm text-foreground">Resumo do Contrato de Consignação</div>
              <Badge variant="outline" className="font-semibold">
                {modality === "INBOUND_CONSIGNMENT" ? "Consignação Recebida" : "Consignação Enviada"}
              </Badge>
            </div>

            <div className="grid grid-cols-2 md:grid-cols-3 gap-3">
              <div>
                <span className="text-muted-foreground block">Filial / Depósito:</span>
                <span className="font-semibold text-foreground">
                  {selectedBranch?.name} — {selectedWarehouse?.name}
                </span>
              </div>
              <div>
                <span className="text-muted-foreground block">Parceiro / Fornecedor:</span>
                <span className="font-semibold text-foreground">
                  {modality === "INBOUND_CONSIGNMENT" ? selectedSupplier?.name : selectedPartnerBranch?.name}
                </span>
              </div>
              <div>
                <span className="text-muted-foreground block">Vigência:</span>
                <span className="font-semibold text-foreground">
                  {durationDays} dias (até {new Date(Date.now() + durationDays * 24 * 60 * 60 * 1000).toLocaleDateString()})
                </span>
              </div>
              <div>
                <span className="text-muted-foreground block">Total de Peças:</span>
                <span className="font-semibold text-foreground">{totalPieces} unidades</span>
              </div>
              <div>
                <span className="text-muted-foreground block">Valor Total Pactuado:</span>
                <span className="font-bold text-primary text-sm">R$ {totalAgreedValue.toFixed(2)}</span>
              </div>
              <div>
                <span className="text-muted-foreground block">Comissão Acordada:</span>
                <span className="font-semibold text-foreground">{commissionPercentage}%</span>
              </div>
            </div>
          </div>

          <div className="p-3 bg-blue-500/10 border border-blue-500/20 text-blue-900 dark:text-blue-300 rounded-lg flex items-start gap-2">
            <AlertCircle className="h-4 w-4 shrink-0 mt-0.5" />
            <div className="leading-relaxed">
              <strong>Importante:</strong> A criação deste contrato gera o registro contratual em status <em>RASCUNHO</em>.
              A movimentação física de mercadoria no Ledger só ocorrerá quando a consignação for expressamente <strong>Ativada (Recebida/Remetida)</strong> com o respectivo documento fiscal.
            </div>
          </div>

          <div className="flex justify-between items-center pt-4 border-t">
            <Button variant="outline" size="sm" onClick={() => setCurrentStep(3)}>
              <ChevronLeft className="h-4 w-4 mr-1" />
              Voltar
            </Button>
            <Button
              size="sm"
              className="bg-primary hover:bg-primary/90"
              disabled={createConsignment.isPending}
              onClick={handleFinish}
            >
              {createConsignment.isPending ? "Criando Contrato..." : "Criar Contrato"}
            </Button>
          </div>
        </div>
      )}
    </div>
  );
}
