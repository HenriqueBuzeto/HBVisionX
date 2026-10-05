"use client";

import { useState, useEffect, useRef } from "react";
import { useRouter } from "next/navigation";
import { useAuth } from "@/components/providers/AuthProvider";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { Select as UISelect, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { formatCurrency } from "@/lib/utils";
import { toast } from "sonner";
import { ArrowLeft, Save, Trash2, Search } from "lucide-react";
import { apiFetch } from "@/lib/apiFetch";

// Existing Modals
import { CustomerSearchModal, type CustomerRow } from "@/features/pdv/nfce/components/CustomerSearchModal";
import { ProductSearchModal } from "@/features/pdv/cash/ProductSearchModal";
import type { ProductSearchRow } from "@/features/pdv/components/ProductSearchBar";
import { fetchSellerProfileByUser, type AdminSellerProfile } from "@/features/admin/rbac/api";
import type { Quote } from "@/features/commercial/quotes/types";

import { SellerSelect } from "./SellerSelect";

// Types
interface QuoteItemInput {
  localId: string;
  productId: string;
  productName: string;
  sku?: string;
  productVariantId?: string;
  quantity: number;
  unitPricePreview: number;
}

interface QuoteBuilderProps {
  mode: "create" | "edit";
  quoteId?: string;
}

interface VariantData {
  id: string;
  name: string;
  sku: string;
  color?: string;
  size?: string;
}

function VariantSelector({ productId, value, onChange, disabled }: { productId: string, value?: string, onChange: (val?: string) => void, disabled?: boolean }) {
  const [variants, setVariants] = useState<VariantData[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    apiFetch<VariantData[]>(`/api/catalog/products/${productId}/variants`)
      .then(data => {
        if (!cancelled) {
          setVariants(data || []);
          if (data && data.length === 1 && !value) {
            onChange(data[0].id);
          } else if (data && data.length === 0 && value) {
            onChange(undefined);
          }
        }
      })
      .catch(() => {})
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, [productId]);

  if (loading) return <span className="text-xs text-muted-foreground block mt-1">Carregando variantes...</span>;
  if (variants.length === 0) return <span className="text-xs text-muted-foreground block mt-1">Sem variantes</span>;

  // Preserve historical variant if it is no longer in the list
  const hasHistorical = value && !variants.find(v => v.id === value);

  return (
    <div className="mt-1">
      <UISelect value={value || ""} onValueChange={onChange} disabled={disabled}>
        <SelectTrigger className="h-7 text-xs w-[250px]">
          <SelectValue placeholder="Selecione a variante" />
        </SelectTrigger>
        <SelectContent>
          {hasHistorical && <SelectItem value={value!}>Variante Histórica (Desativada)</SelectItem>}
          {variants.map(v => (
            <SelectItem key={v.id} value={v.id}>
              {v.name} {v.sku ? `(${v.sku})` : ""}
            </SelectItem>
          ))}
        </SelectContent>
      </UISelect>
    </div>
  );
}

export function QuoteBuilder({ mode, quoteId }: QuoteBuilderProps) {
  const router = useRouter();
  const { user, loading: authLoading } = useAuth();

  // Idempotency Key (Create mode only)
  const idempotencyKey = useRef(crypto.randomUUID());
  
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isLoadingQuote, setIsLoadingQuote] = useState(mode === "edit");
  const [quoteVersion, setQuoteVersion] = useState<string | undefined>(undefined);

  // Form State
  const [isProspectMode, setIsProspectMode] = useState(false);
  const [customer, setCustomer] = useState<CustomerRow | null>(null);
  const [prospectName, setProspectName] = useState("");
  const [prospectContact, setProspectContact] = useState("");
  const [sellerId, setSellerId] = useState<string>("");
  const [validUntil, setValidUntil] = useState("");
  const [paymentTerms, setPaymentTerms] = useState("Pix");
  const [externalObservation, setExternalObservation] = useState("");
  const [items, setItems] = useState<QuoteItemInput[]>([]);

  // Modals
  const [customerModalOpen, setCustomerModalOpen] = useState(false);
  const [productModalOpen, setProductModalOpen] = useState(false);

  // Load Edit Data
  useEffect(() => {
    if (mode === "edit" && quoteId) {
      // Fetch existing quote
      const loadQuote = async () => {
        try {
          const data = await apiFetch<Quote>(`/api/quotes/${quoteId}`);
          setQuoteVersion(data.version as string | undefined);
          
          if (data.customerId) {
            setIsProspectMode(false);
            setCustomer({ id: data.customerId, name: data.customerNameSnapshot || "", code: "" } as CustomerRow);
          } else {
            setIsProspectMode(true);
            setProspectName(String(data.prospectName || ""));
            setProspectContact(String(data.prospectContact || ""));
          }

          setSellerId(String(data.sellerId || ""));
          setValidUntil(data.validUntil ? String(data.validUntil).split("T")[0] : "");
          setPaymentTerms(String(data.paymentTerms || "Pix"));
          setExternalObservation(String(data.externalObservation || ""));

          setItems(
            (data.items as any[]).map((i: any) => ({
              localId: crypto.randomUUID(),
              productId: i.productId ?? "",
              productName: i.productNameSnapshot,
              sku: i.skuSnapshot,
              productVariantId: i.productVariantId || undefined,
              quantity: i.quantity,
              unitPricePreview: i.unitPriceSnapshot
            }))
          );
        } catch (error: any) {
          toast.error(error.message || "Falha ao carregar orçamento.");
        } finally {
          setIsLoadingQuote(false);
        }
      };
      loadQuote();
    }
  }, [mode, quoteId]);

  // Try to load current user's SellerProfile
  useEffect(() => {
    if (mode === "create" && user?.userId) {
      let cancelled = false;
      fetchSellerProfileByUser(user.userId)
        .then((profile) => {
          if (!cancelled && profile) {
            setSellerId(profile.id);
          }
        })
        .catch(() => {
          // Ignore, seller will just be empty and required
        });
      return () => {
        cancelled = true;
      };
    }
  }, [mode, user?.userId]);

  if (authLoading || isLoadingQuote) {
    return <div className="p-8 text-center text-muted-foreground">Carregando...</div>;
  }

  if (!user) {
    return <div className="p-8 text-center text-muted-foreground">Acesso negado.</div>;
  }

  const handleSelectCustomer = (row: CustomerRow) => {
    setCustomer(row);
    setIsProspectMode(false);
    setProspectName("");
    setProspectContact("");
    setCustomerModalOpen(false);
  };

  const handleSelectProduct = (row: ProductSearchRow) => {
    const newItem: QuoteItemInput = {
      localId: crypto.randomUUID(),
      productId: row.id,
      productName: row.name,
      sku: row.sku,
      productVariantId: undefined, // variant selection would be implemented here in a real scenario
      quantity: 1,
      unitPricePreview: row.price,
    };
    
    const existing = items.find((i) => i.productId === newItem.productId && i.productVariantId === newItem.productVariantId);
    if (existing) {
      handleQuantityChange(existing.localId, existing.quantity + 1);
    } else {
      setItems([...items, newItem]);
    }
    setProductModalOpen(false);
  };

  const handleRemoveItem = (localId: string) => setItems(items.filter((i) => i.localId !== localId));
  
  const handleQuantityChange = (localId: string, q: number) => {
    if (q < 1) return;
    setItems(items.map((i) => (i.localId === localId ? { ...i, quantity: q } : i)));
  };

  const handleVariantChange = (localId: string, variantId?: string) => {
    setItems(items.map((i) => (i.localId === localId ? { ...i, productVariantId: variantId } : i)));
  };

  const setValidityDays = (days: number) => {
    const d = new Date();
    d.setDate(d.getDate() + days);
    setValidUntil(d.toISOString().split("T")[0]);
  };

  const subtotalPreview = items.reduce((acc, curr) => acc + curr.unitPricePreview * curr.quantity, 0);

  const handleSubmit = async () => {
    if (!isProspectMode && !customer) {
      toast.error("Selecione um Cliente existente.");
      return;
    }
    if (isProspectMode && !prospectName) {
      toast.error("Informe o Nome do Prospect.");
      return;
    }
    if (!sellerId) {
      toast.error("Selecione um Vendedor.");
      return;
    }
    if (items.length === 0) {
      toast.error("O orçamento deve ter pelo menos um item.");
      return;
    }

    setIsSubmitting(true);

    const payload = {
      customerId: !isProspectMode && customer ? customer.id : null,
      prospectName: isProspectMode ? prospectName : null,
      prospectContact: isProspectMode ? prospectContact : null,
      sellerId,
      validUntil: validUntil ? new Date(validUntil).toISOString() : null,
      paymentTerms: paymentTerms || null,
      externalObservation: externalObservation || null,
      items: items.map((i) => ({
        productId: i.productId,
        productVariantId: i.productVariantId || null,
        quantity: i.quantity,
      })),
      ...(mode === "edit" ? { version: quoteVersion } : {})
    };

    try {
      let response: Response;
      if (mode === "create") {
        response = await apiFetch("/api/quotes", {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "Idempotency-Key": idempotencyKey.current,
          },
          body: JSON.stringify(payload),
        }) as unknown as Response;
      } else {
        response = await apiFetch(`/api/quotes/${quoteId}`, {
          method: "PUT",
          headers: {
            "Content-Type": "application/json",
          },
          body: JSON.stringify(payload),
        }) as unknown as Response;
      }

      if (!response.ok) {
        if (response.status === 409) {
          throw new Error("O orçamento foi alterado por outro processo. Atualize os dados.");
        }
        const errorData = await response.json().catch(() => null);
        throw new Error(errorData?.message || "Erro desconhecido ao salvar orçamento.");
      }

      const savedQuote = await response.json();
      toast.success(`Orçamento ${mode === "create" ? "criado" : "atualizado"} com sucesso!`);
      
      router.push(`/comercial/orcamentos/${savedQuote.id}`);
      
    } catch (error: any) {
      toast.error(error.message || "Falha na comunicação com a API.");
      setIsSubmitting(false);
    }
  };

  return (
    <div className="space-y-6 pb-20">
      <div className="flex items-center justify-between">
        <div className="space-y-1">
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial" },
              { label: "Orçamentos", href: "/comercial/orcamentos" },
              { label: mode === "create" ? "Novo" : "Editar" },
            ]}
          />
          <div className="flex items-center gap-3">
            <Button variant="ghost" size="icon" onClick={() => router.back()}>
              <ArrowLeft className="h-5 w-5" />
            </Button>
            <h1 className="text-2xl font-bold tracking-tight">
              {mode === "create" ? "Novo orçamento" : "Editar orçamento"}
            </h1>
            <Badge variant="outline" className="ml-2">RASCUNHO</Badge>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-6">
          <Card>
            <CardHeader>
              <CardTitle>Identificação</CardTitle>
            </CardHeader>
            <CardContent className="space-y-6">
              <div className="flex bg-muted/50 p-1 rounded-lg w-full max-w-sm">
                <Button 
                  variant={!isProspectMode ? "secondary" : "ghost"} 
                  className="flex-1"
                  onClick={() => setIsProspectMode(false)}
                >
                  Cliente Existente
                </Button>
                <Button 
                  variant={isProspectMode ? "secondary" : "ghost"} 
                  className="flex-1"
                  onClick={() => {
                    setIsProspectMode(true);
                    setCustomer(null);
                  }}
                >
                  Novo Prospect
                </Button>
              </div>

              {isProspectMode ? (
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-2">
                    <Label>Nome do Prospect</Label>
                    <Input value={prospectName} onChange={(e) => setProspectName(e.target.value)} placeholder="Ex: Empresa XYZ" />
                  </div>
                  <div className="space-y-2">
                    <Label>Contato</Label>
                    <Input value={prospectContact} onChange={(e) => setProspectContact(e.target.value)} placeholder="(11) 99999-9999" />
                  </div>
                </div>
              ) : (
                <div className="space-y-2">
                  <Label>Cliente Selecionado</Label>
                  <div className="flex items-center gap-2">
                    <div className="flex-1 border rounded-md px-3 py-2 bg-muted/20 text-sm h-10 flex items-center">
                      {customer ? customer.name : <span className="text-muted-foreground">Nenhum cliente selecionado</span>}
                    </div>
                    <Button variant="outline" onClick={() => setCustomerModalOpen(true)}>
                      <Search className="h-4 w-4 mr-2" /> Buscar
                    </Button>
                  </div>
                </div>
              )}

              <div className="space-y-2 pt-4 border-t">
                <Label>Vendedor</Label>
                <SellerSelect value={sellerId} onValueChange={setSellerId} />
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="flex flex-row items-center justify-between pb-2">
              <CardTitle>Produtos</CardTitle>
              <Button onClick={() => setProductModalOpen(true)} size="sm">
                <Search className="h-4 w-4 mr-2" /> Buscar Produto
              </Button>
            </CardHeader>
            <CardContent>
              {items.length === 0 ? (
                <div className="text-center py-8 text-muted-foreground border border-dashed rounded-lg">
                  Nenhum produto adicionado. Use o botão acima para buscar no catálogo.
                </div>
              ) : (
                <div className="border rounded-md divide-y">
                  {items.map((item) => (
                    <div key={item.localId} className="flex items-center justify-between p-3 hover:bg-muted/10">
                      <div>
                        <p className="font-medium text-sm">{item.productName}</p>
                        <p className="text-xs text-muted-foreground">SKU: {item.sku || "N/A"}</p>
                        <VariantSelector
                          productId={item.productId}
                          value={item.productVariantId}
                          onChange={(vId) => handleVariantChange(item.localId, vId)}
                        />
                      </div>
                      <div className="flex items-center gap-4">
                        <div className="text-right">
                          <p className="text-sm">{formatCurrency(item.unitPricePreview)}</p>
                        </div>
                        <div className="flex items-center gap-2">
                          <Button variant="outline" size="icon" className="h-7 w-7" onClick={() => handleQuantityChange(item.localId, item.quantity - 1)}>-</Button>
                          <span className="w-8 text-center text-sm">{item.quantity}</span>
                          <Button variant="outline" size="icon" className="h-7 w-7" onClick={() => handleQuantityChange(item.localId, item.quantity + 1)}>+</Button>
                        </div>
                        <div className="w-24 text-right font-medium">
                          {formatCurrency(item.unitPricePreview * item.quantity)}
                        </div>
                        <Button variant="ghost" size="icon" className="text-destructive" onClick={() => handleRemoveItem(item.localId)}>
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Condições e Observações</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div className="space-y-2">
                  <div className="flex items-center justify-between">
                    <Label>Validade</Label>
                    <div className="flex gap-1">
                      <Button type="button" variant="ghost" size="sm" className="h-6 px-2 text-xs" onClick={() => setValidityDays(7)}>+7d</Button>
                      <Button type="button" variant="ghost" size="sm" className="h-6 px-2 text-xs" onClick={() => setValidityDays(15)}>+15d</Button>
                      <Button type="button" variant="ghost" size="sm" className="h-6 px-2 text-xs" onClick={() => setValidityDays(30)}>+30d</Button>
                    </div>
                  </div>
                  <Input type="date" value={validUntil} onChange={(e) => setValidUntil(e.target.value)} />
                </div>
                <div className="space-y-2">
                  <Label>Pagamento</Label>
                  <UISelect value={paymentTerms} onValueChange={setPaymentTerms}>
                    <SelectTrigger><SelectValue /></SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Pix">Pix</SelectItem>
                      <SelectItem value="Dinheiro">Dinheiro</SelectItem>
                      <SelectItem value="Cartão de Crédito 1x">Cartão Crédito 1x</SelectItem>
                      <SelectItem value="Cartão de Crédito Parcelado">Cartão Crédito Parcelado</SelectItem>
                      <SelectItem value="Boleto">Boleto</SelectItem>
                    </SelectContent>
                  </UISelect>
                </div>
              </div>
              <div className="space-y-2">
                <Label>Observações Externas</Label>
                <Textarea 
                  value={externalObservation} 
                  onChange={(e) => setExternalObservation(e.target.value)} 
                  placeholder="Garantias, prazos específicos de entrega..." 
                  className="resize-none h-24"
                />
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-1">
          <div className="sticky top-6">
            <Card className="border-primary/20 bg-primary/5">
              <CardHeader>
                <CardTitle>Resumo</CardTitle>
              </CardHeader>
              <CardContent className="space-y-4">
                <div className="flex justify-between text-sm">
                  <span className="text-muted-foreground">Itens</span>
                  <span className="font-medium">{items.length} un.</span>
                </div>
                <div className="flex justify-between text-sm">
                  <span className="text-muted-foreground">Subtotal (Preview)</span>
                  <span className="font-medium">{formatCurrency(subtotalPreview)}</span>
                </div>
                <div className="border-t pt-4 mt-2">
                  <div className="flex justify-between items-center">
                    <span className="font-semibold text-lg">Total Visual</span>
                    <span className="font-bold text-xl text-primary">{formatCurrency(subtotalPreview)}</span>
                  </div>
                  <p className="text-xs text-muted-foreground text-right mt-1 leading-tight">
                    O cálculo final exato com descontos oficiais será retornado pelo backend.
                  </p>
                </div>
                <Button 
                  className="w-full mt-4" 
                  size="lg"
                  onClick={handleSubmit}
                  disabled={isSubmitting || items.length === 0}
                >
                  {isSubmitting ? "Salvando..." : <><Save className="mr-2 h-4 w-4" /> Salvar Orçamento</>}
                </Button>
              </CardContent>
            </Card>
          </div>
        </div>
      </div>

      <CustomerSearchModal
        open={customerModalOpen}
        onOpenChange={setCustomerModalOpen}
        onSelect={handleSelectCustomer}
      />
      <ProductSearchModal
        open={productModalOpen}
        onOpenChange={setProductModalOpen}
        onSelect={(row) => handleSelectProduct(row as any)}
      />
    </div>
  );
}
