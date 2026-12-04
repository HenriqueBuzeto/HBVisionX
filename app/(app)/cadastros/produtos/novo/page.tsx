"use client";

import React, { useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { createRegistryAdapter } from "@/features/registry/adapters";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";
import { produtosTabs } from "@/features/registry/entities/produtos/definitions";
import { SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { toast } from "sonner";
import {
  Barcode,
  Calendar,
  Calculator,
  ImageIcon,
  MapPin,
  Plus,
  Save,
  Search,
  Tag,
  Trash2,
  X
} from "lucide-react";
import { masterDataApi } from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { cleanDisplayString } from "@/lib/utils/productFinancials";
import { MasterDataCombobox } from "@/components/master-data/MasterDataCombobox";
import { MasterDataMultiCombobox } from "@/components/master-data/MasterDataMultiCombobox";
import { ParentChangeWarningModal } from "@/components/master-data/ParentChangeWarningModal";

export default function NovoProdutoPage() {
  const router = useRouter();
  const { can } = usePermissions();

  const canManageCategories = can("products.categories.manage") || can("products.manage") || can("catalog.manage");
  const canViewCommercialCost = can("sales.cost.view") || can("pricing.manage") || can("products.manage");

  const adapter = useMemo(() => createRegistryAdapter<ProdutoData>("produtos"), []);
  const [activeTab, setActiveTab] = useState(produtosTabs[0]?.id ?? "geral");
  const [isSaving, setIsSaving] = useState(false);

  // Modal / Drop de Busca Avançada de NCM
  const [showNcmModal, setShowNcmModal] = useState(false);
  const [ncmSearchTerm, setNcmSearchTerm] = useState("");

  // Modal de aviso de incompatibilidade Marca -> Modelo
  const [parentWarning, setParentWarning] = useState<{
    open: boolean;
    currentParentName: string;
    newParentId: string | null;
    newParentName: string;
    currentChildName: string;
  }>({
    open: false,
    currentParentName: "",
    newParentId: null,
    newParentName: "",
    currentChildName: ""
  });

  // Estados do Formulário Geral
  const [generalForm, setGeneralForm] = useState({
    name: "",
    sku: "",
    status: "active",
    brandId: "" as string | null,
    brandName: "",
    modelId: "" as string | null,
    modelName: "",
    categoryId: "" as string | null,
    categoryName: "",
    collectionId: "" as string | null,
    collectionName: "",
    description: "",
    productType: "frame",
    reference: "",
    barcode: "",
    // Campos Fiscais e Comerciais integrados na Visão Geral (padrão B15)
    ncm: "",
    cest: "",
    cost: "",
    price: "",
    profitMarginPercent: ""
  });

  // Form Comercial
  const [commercialForm, setCommercialForm] = useState({
    price: "",
    cost: ""
  });

  // Form Fiscal
  const [fiscalForm, setFiscalForm] = useState({
    ncm: "",
    cest: "",
    originCode: 0,
    taxUnit: "UN",
    cfopSaidaInterna: "5.102"
  });

  // Form de Especificação Óptica - Armação
  const [frameForm, setFrameForm] = useState({
    frontal: "",
    medidaB: "",
    ponte: "",
    ed: "",
    haste: "",
    shapeId: "" as string | null,
    shapeName: "",
    genderId: "" as string | null,
    genderName: "",
    mountTypeId: "" as string | null,
    mountTypeName: "",
    primaryColorId: "" as string | null,
    primaryColorName: "",
    materialIds: undefined as string[] | undefined,
    manufacturerCode: "",
    internalCode: ""
  });

  // Form de Especificação Óptica - Lente
  const [lensForm, setLensForm] = useState({
    manufacturerId: "" as string | null,
    manufacturerName: "",
    lineId: "" as string | null,
    lineName: "",
    designId: "" as string | null,
    designName: "",
    materialId: "" as string | null,
    materialName: "",
    refractiveIndexId: "" as string | null,
    refractiveIndexLabel: "",
    warrantyMonths: "",
    treatmentIds: undefined as string[] | undefined,
    blueLight: false,
    photosensitive: false,
    polarized: false,
    antiReflective: false
  });

  // Formatações Utilitárias
  const formatMoney = (v?: number | null) => {
    if (v === null || v === undefined) return "Não informado";
    return v.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
  };

  const getProductTypeLabel = (type?: string) => {
    if (type === "frame") return "Armação";
    if (type === "lens") return "Lente";
    if (type === "contact_lens") return "Lente de Contato";
    if (type === "sunglass") return "Óculos Solar";
    if (type === "accessory") return "Acessório";
    if (type === "service") return "Serviço";
    return "Produto";
  };

  // Cálculo Comercial Derivado
  const commercialMetrics = useMemo(() => {
    const rawPrice = commercialForm.price || generalForm.price || "0";
    const rawCost = commercialForm.cost || generalForm.cost || "";
    const pNum = parseFloat(rawPrice.replace(",", "."));
    const cNum = rawCost.trim() !== "" ? parseFloat(rawCost.replace(",", ".")) : null;

    if (cNum === null || isNaN(cNum) || cNum <= 0) {
      return {
        price: isNaN(pNum) ? 0 : pNum,
        cost: null,
        profit: null,
        margin: null,
        markup: null
      };
    }

    const profit = !isNaN(pNum) ? pNum - cNum : 0;
    const margin = !isNaN(pNum) && pNum > 0 ? (profit / pNum) * 100 : 0;
    const markup = cNum > 0 && !isNaN(pNum) ? ((pNum - cNum) / cNum) * 100 : 0;

    return {
      price: isNaN(pNum) ? 0 : pNum,
      cost: cNum,
      profit,
      margin,
      markup
    };
  }, [commercialForm, generalForm.price, generalForm.cost]);

  // Handler de Criação do Produto
  const handleSaveProduct = async () => {
    if (!generalForm.name.trim()) {
      toast.error("O nome do produto é obrigatório");
      setActiveTab("geral");
      return;
    }

    setIsSaving(true);
    try {
      const rawPrice = commercialForm.price || generalForm.price || "0";
      const rawCost = commercialForm.cost || generalForm.cost || "";
      const priceVal = parseFloat(rawPrice.replace(",", "."));
      const costVal = rawCost.trim() !== "" ? parseFloat(rawCost.replace(",", ".")) : null;

      const pType = generalForm.productType === "service" ? "service" : (generalForm.productType === "lens" ? "lens" : "frame");
      const optCat = generalForm.productType === "service" ? "outro" : (generalForm.productType === "lens" ? "lente" : generalForm.productType === "contact_lens" ? "lente_contato" : generalForm.productType === "accessory" ? "acessorio" : "armacao");

      const ncmToSave = (fiscalForm.ncm || generalForm.ncm || "").trim();
      const cestToSave = (fiscalForm.cest || generalForm.cest || "").trim();

      // 1. Criar Produto Base
      const created = await adapter.create({
        data: {
          nome: generalForm.name.trim(),
          sku: generalForm.sku.trim() || undefined,
          codigoInterno: generalForm.sku.trim() || undefined,
          codigoBarras: generalForm.barcode.trim() || undefined,
          descricao: generalForm.description.trim() || undefined,
          status: generalForm.status as any,
          tipo: generalForm.productType === "service" ? "servico" : "produto",
          categoriaOptica: optCat as any,
          marcaId: generalForm.brandId || undefined,
          marca: generalForm.brandName || undefined,
          modeloId: generalForm.modelId || undefined,
          modelo: generalForm.modelName || undefined,
          categoriaId: generalForm.categoryId || undefined,
          categoria: generalForm.categoryName || undefined,
          colecaoId: generalForm.collectionId || undefined,
          colecao: generalForm.collectionName || undefined,
          precoCustos: {
            precoVenda: isNaN(priceVal) ? 0 : priceVal,
            custo: costVal ?? 0
          },
          fiscal: {
            ncm: ncmToSave || undefined,
            cest: cestToSave || undefined,
            origemProduto: String(fiscalForm.originCode) as any,
            cfopPadrao: fiscalForm.cfopSaidaInterna || "5.102"
          },
          estoque: {
            controlaEstoque: generalForm.productType !== "service",
            branchName: "Matriz",
            estoqueAtual: 0,
            disponivel: 0
          }
        } as any,
        status: generalForm.status as any
      });

      const newId = created.id;

      // 2. Se informou código de barras, gravar na tabela de barcodes
      if (generalForm.barcode.trim()) {
        try {
          await masterDataApi.products.addBarcode(newId, {
            barcode: generalForm.barcode.trim(),
            type: "ean13",
            isPrimary: true
          });
        } catch {
          // Continua
        }
      }

      // 3. Atualizar especificação técnica óptica se preenchida
      try {
        const newRef = (generalForm.reference || frameForm.manufacturerCode || "").trim() || null;
        await masterDataApi.products.updateOpticalSpecification(newId, {
          productType: pType,
          version: created.version || 1,
          frame: pType === "frame" ? {
            eyeSize: frameForm.frontal ? parseFloat(frameForm.frontal.replace(",", ".")) : null,
            measureB: frameForm.medidaB ? parseFloat(frameForm.medidaB.replace(",", ".")) : null,
            bridge: frameForm.ponte ? parseFloat(frameForm.ponte.replace(",", ".")) : null,
            ed: frameForm.ed ? parseFloat(frameForm.ed.replace(",", ".")) : null,
            temple: frameForm.haste ? parseFloat(frameForm.haste.replace(",", ".")) : null,
            shapeId: frameForm.shapeId || null,
            genderId: frameForm.genderId || null,
            mountTypeId: frameForm.mountTypeId || null,
            primaryColorId: frameForm.primaryColorId || null,
            materialIds: frameForm.materialIds,
            manufacturerCode: newRef,
            internalCode: (frameForm.internalCode || "").trim() || newRef
          } : null,
          lens: pType === "lens" ? {
            manufacturerId: lensForm.manufacturerId || null,
            lineId: lensForm.lineId || null,
            designId: lensForm.designId || null,
            materialId: lensForm.materialId || null,
            refractiveIndexId: lensForm.refractiveIndexId || null,
            warrantyMonths: lensForm.warrantyMonths ? parseInt(lensForm.warrantyMonths, 10) : null,
            treatmentIds: lensForm.treatmentIds,
            blueLight: lensForm.blueLight,
            photosensitive: lensForm.photosensitive,
            polarized: lensForm.polarized,
            antiReflective: lensForm.antiReflective
          } : null
        });
      } catch {
        // Se a entidade for recém-criada, prossegue
      }

      toast.success("Produto cadastrado com sucesso!");
      router.push(`/cadastros/produtos/${newId}`);
    } catch (err: any) {
      toast.error("Não foi possível cadastrar o produto", {
        description: err?.message || "Verifique os campos informados."
      });
    } finally {
      setIsSaving(false);
    }
  };

  // Renderização das Abas
  const panels: Record<string, React.ReactNode> = {
    // ABA 1: VISÃO GERAL
    geral: (
      <div className="space-y-6">
        {/* Bloco 1: Catálogo & Classificação (Idêntico ao Detalhes/Edição) */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Catálogo & Classificação</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Modo Edição Ativo
                </Badge>
              </div>
              <p className="text-xs text-slate-400">Classificação taxonômica, marca, tributos fiscais e valores do produto.</p>
            </div>
          </div>

          <div className="space-y-6 pt-4">
            {/* Linha 1: Nome do produto */}
            <div>
              <Label className="text-xs font-semibold text-slate-700">Nome do produto *</Label>
              <Input
                value={generalForm.name}
                onChange={(e) => setGeneralForm((p) => ({ ...p, name: e.target.value }))}
                placeholder="Ex.: Óculos Ray-Ban Aviador RB3025"
                className="mt-1 h-10 text-sm font-medium text-slate-900 bg-white border-slate-300 focus:border-primary shadow-2xs"
                autoFocus
              />
            </div>

            {/* Linha 2: Marca e Tipo */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              {/* Marca */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Marca</Label>
                <div className="mt-1">
                  <MasterDataCombobox
                    value={generalForm.brandId}
                    selectedItemFallback={
                      generalForm.brandId
                        ? {
                            id: generalForm.brandId,
                            label: generalForm.brandName || "Marca",
                            isActive: true
                          }
                        : null
                    }
                    loadOptions={async (query) => {
                      try {
                        const list = await masterDataApi.lookups.brands({ q: query, activeOnly: true });
                        return (list || []).map((b) => ({
                          id: b.id,
                          label: b.label,
                          code: b.code,
                          isActive: b.isActive,
                          data: b
                        }));
                      } catch {
                        return [];
                      }
                    }}
                    onChange={(newBrandId, item) => {
                      if (generalForm.modelId && newBrandId !== generalForm.brandId) {
                        setParentWarning({
                          open: true,
                          currentParentName: generalForm.brandName || "Marca atual",
                          newParentId: newBrandId,
                          newParentName: item?.label || "Nova marca",
                          currentChildName: generalForm.modelName || "Modelo vinculado"
                        });
                      } else {
                        setGeneralForm((p) => ({
                          ...p,
                          brandId: newBrandId,
                          brandName: item?.label || ""
                        }));
                        if (item?.data?.defaultWarrantyMonths && !lensForm.warrantyMonths) {
                          setLensForm((lf) => ({ ...lf, warrantyMonths: String(item.data.defaultWarrantyMonths) }));
                        }
                      }
                    }}
                    quickCreateEntity="brand"
                    canQuickCreate={canManageCategories}
                    placeholder="Selecione ou busque a marca..."
                  />
                </div>
              </div>

              {/* Tipo de Produto */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Tipo</Label>
                <Select
                  value={generalForm.productType}
                  onValueChange={(v) => setGeneralForm((p) => ({ ...p, productType: v }))}
                >
                  <SelectTrigger className="mt-1 h-9 w-full bg-white border-input shadow-2xs text-xs font-medium">
                    <SelectValue placeholder="Selecione o tipo..." />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="frame">Armação</SelectItem>
                    <SelectItem value="lens">Lente</SelectItem>
                    <SelectItem value="contact_lens">Lente de Contato</SelectItem>
                    <SelectItem value="sunglass">Óculos Solar</SelectItem>
                    <SelectItem value="accessory">Acessório</SelectItem>
                    <SelectItem value="service">Serviço</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            {/* Linha 3: Referência e Código de Barras (GTIN/EAN) */}
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-5">
              <div>
                <div className="flex items-center justify-between">
                  <Label className="text-xs font-semibold text-slate-700">Referência do Produto</Label>
                  <span className="text-[10px] text-slate-400">Modelo/Cor de fábrica</span>
                </div>
                <Input
                  value={generalForm.reference}
                  onChange={(e) => setGeneralForm((p) => ({ ...p, reference: e.target.value }))}
                  placeholder="Ex.: 0KP3180U M764 49"
                  className="mt-1 h-9 font-mono text-xs bg-white text-slate-800 border-slate-300 focus:border-primary focus:ring-1 focus:ring-primary shadow-2xs"
                  title="Referência de fábrica do produto / armação."
                />
              </div>

              <div>
                <div className="flex items-center justify-between">
                  <Label className="text-xs font-semibold text-slate-700">Código de barras (GTIN ou EAN)</Label>
                  <span className="text-[10px] text-slate-400">Leitor / Etiqueta</span>
                </div>
                <Input
                  value={generalForm.barcode}
                  onChange={(e) => setGeneralForm((p) => ({ ...p, barcode: e.target.value }))}
                  placeholder="Ex.: 7891234567890"
                  className="mt-1 h-9 font-mono text-xs bg-white text-slate-800 border-slate-300 focus:border-primary focus:ring-1 focus:ring-primary shadow-2xs"
                  title="Código de barras EAN/GTIN para leitura óptica no PDV."
                />
              </div>
            </div>

            {/* Linha 4: NCM (busca com lupa) e CEST (com botão limpar) */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              {/* NCM com Lupa de Busca */}
              <div>
                <div className="flex items-center justify-between">
                  <Label className="text-xs font-semibold text-slate-700">NCM</Label>
                  <span className="text-[10px] text-slate-400">Classificação fiscal mercadológica</span>
                </div>
                <div className="relative mt-1">
                  <Input
                    value={generalForm.ncm}
                    onChange={(e) => {
                      const val = e.target.value;
                      setGeneralForm((p) => ({ ...p, ncm: val }));
                      setFiscalForm((p) => ({ ...p, ncm: val }));
                    }}
                    placeholder="Ex.: 90031100"
                    className="h-9 pr-9 font-mono text-xs bg-white border-slate-300"
                  />
                  <button
                    type="button"
                    onClick={() => setShowNcmModal(true)}
                    className="absolute right-1.5 top-1/2 -translate-y-1/2 p-1.5 rounded-md hover:bg-slate-100 text-slate-500 hover:text-primary transition-colors cursor-pointer"
                    title="Buscar NCM no catálogo de ópticas"
                  >
                    <Search className="h-4 w-4" />
                  </button>
                </div>
                <p className="mt-1 text-[11px] text-slate-400 truncate">
                  {generalForm.ncm === "90031100"
                    ? "ARMAÇÕES DE PLÁSTICO, PARA ÓCULOS"
                    : generalForm.ncm === "90031910"
                    ? "ARMAÇÕES DE METAIS COMUNS, PARA ÓCULOS"
                    : generalForm.ncm === "90015000"
                    ? "LENTES PARA ÓCULOS DE OUTRAS MATÉRIAS"
                    : generalForm.ncm === "90041000"
                    ? "ÓCULOS DE SOL"
                    : generalForm.ncm
                    ? "NCM Customizado / Informado"
                    : "Forneça o NCM do produto de 8 dígitos"}
                </p>
              </div>

              {/* CEST */}
              <div>
                <div className="flex items-center justify-between">
                  <Label className="text-xs font-semibold text-slate-700">CEST</Label>
                  <span className="text-[10px] text-slate-400">Código de Substituição Tributária</span>
                </div>
                <div className="relative mt-1 flex items-center gap-1.5">
                  <Input
                    value={generalForm.cest}
                    onChange={(e) => {
                      const val = e.target.value;
                      setGeneralForm((p) => ({ ...p, cest: val }));
                      setFiscalForm((p) => ({ ...p, cest: val }));
                    }}
                    placeholder="Forneça um CEST (7 dígitos)"
                    className="h-9 font-mono text-xs bg-white border-slate-300"
                  />
                  {generalForm.cest && (
                    <button
                      type="button"
                      onClick={() => {
                        setGeneralForm((p) => ({ ...p, cest: "" }));
                        setFiscalForm((p) => ({ ...p, cest: "" }));
                      }}
                      className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-slate-100 hover:bg-slate-200 text-slate-500 hover:text-slate-800 transition-colors shadow-2xs"
                      title="Limpar CEST"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>
                <p className="mt-1 text-[11px] text-slate-400">
                  Obrigatório para mercadorias sujeitas ao regime de ICMS ST.
                </p>
              </div>
            </div>

            {/* Seção Valores: Custo, Lucro % e Valor de venda */}
            <div className="pt-2 border-t border-slate-100">
              <h4 className="text-sm font-bold text-slate-800 tracking-tight mb-3">Valores</h4>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-5 items-end">
                {/* Custo de reposição */}
                <div>
                  <Label className="text-xs font-semibold text-slate-700">Custo de reposição (R$)</Label>
                  <Input
                    type="text"
                    value={generalForm.cost}
                    onChange={(e) => {
                      const val = e.target.value;
                      const cNum = parseFloat(val.replace(",", "."));
                      const pNum = parseFloat(generalForm.price.replace(",", "."));
                      let profit = generalForm.profitMarginPercent;
                      if (!isNaN(cNum) && !isNaN(pNum) && cNum > 0) {
                        profit = (((pNum - cNum) / cNum) * 100).toFixed(2);
                      }
                      setGeneralForm((p) => ({ ...p, cost: val, profitMarginPercent: profit }));
                      setCommercialForm((p) => ({ ...p, cost: val }));
                    }}
                    placeholder="0,00"
                    className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
                  />
                </div>

                {/* Lucro % com calculadora */}
                <div>
                  <div className="flex items-center justify-between">
                    <Label className="text-xs font-semibold text-slate-700">Lucro %</Label>
                    <Calculator className="h-3.5 w-3.5 text-blue-500" />
                  </div>
                  <div className="relative mt-1">
                    <Input
                      type="text"
                      value={generalForm.profitMarginPercent}
                      onChange={(e) => {
                        const percent = e.target.value;
                        const cNum = parseFloat(generalForm.cost.replace(",", "."));
                        const marginNum = parseFloat(percent.replace(",", "."));
                        let newPrice = generalForm.price;
                        if (!isNaN(cNum) && !isNaN(marginNum) && cNum > 0) {
                          newPrice = (cNum * (1 + marginNum / 100)).toFixed(2);
                        }
                        setGeneralForm((p) => ({
                          ...p,
                          profitMarginPercent: percent,
                          price: newPrice
                        }));
                        setCommercialForm((p) => ({ ...p, price: newPrice }));
                      }}
                      placeholder="Ex.: 66,00"
                      className="h-9 font-mono text-xs bg-white border-slate-300 pr-8"
                    />
                    <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs font-semibold text-slate-400">
                      %
                    </span>
                  </div>
                </div>

                {/* Valor de venda */}
                <div>
                  <Label className="text-xs font-semibold text-slate-700">Valor de venda (R$) *</Label>
                  <Input
                    type="text"
                    value={generalForm.price}
                    onChange={(e) => {
                      const val = e.target.value;
                      const pNum = parseFloat(val.replace(",", "."));
                      const cNum = parseFloat(generalForm.cost.replace(",", "."));
                      let profit = generalForm.profitMarginPercent;
                      if (!isNaN(cNum) && !isNaN(pNum) && cNum > 0) {
                        profit = (((pNum - cNum) / cNum) * 100).toFixed(2);
                      }
                      setGeneralForm((p) => ({ ...p, price: val, profitMarginPercent: profit }));
                      setCommercialForm((p) => ({ ...p, price: val }));
                    }}
                    placeholder="0,00"
                    className="mt-1 h-9 font-mono text-xs font-bold text-emerald-800 bg-white border-slate-300"
                  />
                </div>
              </div>
            </div>

            {/* Linha 5: Modelo e Coleção */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-5 pt-2 border-t border-slate-100">
              {/* Modelo com Cascata */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Modelo (Filtrado pela Marca)</Label>
                <div className="mt-1">
                  <MasterDataCombobox
                    value={generalForm.modelId}
                    disabled={!generalForm.brandId}
                    selectedItemFallback={
                      generalForm.modelId
                        ? {
                            id: generalForm.modelId,
                            label: generalForm.modelName || "Modelo",
                            isActive: true
                          }
                        : null
                    }
                    loadOptions={async (query) => {
                      if (!generalForm.brandId) return [];
                      try {
                        const list = await masterDataApi.lookups.models({
                          brandId: generalForm.brandId,
                          q: query,
                          activeOnly: true
                        });
                        return (list || []).map((m) => ({ id: m.id, label: m.label, code: m.code, isActive: m.isActive }));
                      } catch {
                        return [];
                      }
                    }}
                    onChange={(newModelId, item) => {
                      setGeneralForm((p) => ({
                        ...p,
                        modelId: newModelId,
                        modelName: item?.label || ""
                      }));
                    }}
                    quickCreateEntity="model"
                    quickCreateContext={{
                      brandId: generalForm.brandId || undefined,
                      brandName: generalForm.brandName || undefined
                    }}
                    canQuickCreate={canManageCategories}
                    placeholder={generalForm.brandId ? "Selecione ou busque o modelo..." : "Selecione uma marca primeiro"}
                  />
                </div>
              </div>

              {/* Coleção */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Coleção</Label>
                <div className="mt-1">
                  <MasterDataCombobox
                    value={generalForm.collectionId}
                    selectedItemFallback={
                      generalForm.collectionId
                        ? {
                            id: generalForm.collectionId,
                            label: generalForm.collectionName || "Coleção",
                            isActive: true
                          }
                        : null
                    }
                    loadOptions={async (query) => {
                      try {
                        const list = await masterDataApi.lookups.collections({ q: query });
                        return (list || []).map((c) => ({ id: c.id, label: c.name, isActive: true }));
                      } catch {
                        return [];
                      }
                    }}
                    onChange={(newColId, item) => {
                      setGeneralForm((p) => ({
                        ...p,
                        collectionId: newColId,
                        collectionName: item?.label || ""
                      }));
                    }}
                    quickCreateEntity="collection"
                    canQuickCreate={canManageCategories}
                    placeholder="Selecione ou busque a coleção..."
                  />
                </div>
              </div>
            </div>

            {/* Linha 6: Taxonomia Comercial e Status */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
              {/* Taxonomia Comercial */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Taxonomia Comercial (Categoria Canônica)</Label>
                <div className="mt-1">
                  <MasterDataCombobox
                    value={generalForm.categoryId}
                    selectedItemFallback={
                      generalForm.categoryId
                        ? {
                            id: generalForm.categoryId,
                            label: generalForm.categoryName || "Categoria",
                            isActive: true
                          }
                        : null
                    }
                    loadOptions={async (query) => {
                      try {
                        const list = await masterDataApi.lookups.categories({ q: query, activeOnly: true });
                        return (list || []).map((c) => ({
                          id: c.id,
                          label: `${c.name} (${c.nodeType})`,
                          code: c.code,
                          isActive: c.isActive
                        }));
                      } catch {
                        return [];
                      }
                    }}
                    onChange={(newCatId, item) => {
                      setGeneralForm((p) => ({
                        ...p,
                        categoryId: newCatId,
                        categoryName: item?.label || ""
                      }));
                    }}
                    placeholder="Selecione a categoria ou grupo..."
                  />
                </div>
              </div>

              {/* Status do Cadastro */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Status do Registro</Label>
                <Select
                  value={generalForm.status}
                  onValueChange={(v) => setGeneralForm((p) => ({ ...p, status: v }))}
                >
                  <SelectTrigger className="mt-1 h-9 w-full bg-white border-input shadow-2xs text-xs font-medium">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="active">Ativo (Permite Vendas e Movimentações)</SelectItem>
                    <SelectItem value="inactive">Inativo (Oculto nos catálogos)</SelectItem>
                    <SelectItem value="blocked">Bloqueado</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </div>

            {/* Linha 7: Observação / Descrição */}
            <div>
              <Label className="text-xs font-semibold text-slate-700">Observação / Descrição do Produto</Label>
              <Textarea
                value={generalForm.description}
                onChange={(e) => setGeneralForm((p) => ({ ...p, description: e.target.value }))}
                placeholder="Informações adicionais do produto, características e especificações..."
                rows={3}
                className="mt-1 text-xs bg-white border-slate-300"
              />
            </div>
          </div>
        </div>

        {/* Bloco 2: Especificação Técnica Óptica (Idêntico ao Card do Detalhes com SVGs e Inputs Ex: 140, 38, etc.) */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Especificação Técnica Óptica</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Edição Liberada
                </Badge>
              </div>
              <p className="text-xs text-slate-400">
                {generalForm.productType === "lens"
                  ? "Propriedades físicas, índice de refração e tratamentos antirreflexo."
                  : "Dimensões ISO Boxing e atributos da armação."}
              </p>
            </div>
          </div>

          <div className="pt-4">
            {generalForm.productType === "lens" ? (
              // Lente Oftálmica Inline
              <div className="space-y-4">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Fabricante de Lentes</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={lensForm.manufacturerId}
                        selectedItemFallback={
                          lensForm.manufacturerId
                            ? { id: lensForm.manufacturerId, label: lensForm.manufacturerName, isActive: true }
                            : null
                        }
                        loadOptions={async (query) => {
                          const list = await masterDataApi.lookups.lensManufacturers({ q: query, activeOnly: true });
                          return list.map((m) => ({ id: m.id, label: m.name, code: m.code, isActive: m.isActive }));
                        }}
                        onChange={(id, item) => {
                          setLensForm((p) => ({
                            ...p,
                            manufacturerId: id,
                            manufacturerName: item?.label || "",
                            lineId: null,
                            lineName: ""
                          }));
                        }}
                        quickCreateEntity="lensManufacturer"
                        canQuickCreate={canManageCategories}
                        placeholder="Selecione o fabricante..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Linha de Lente</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={lensForm.lineId}
                        disabled={!lensForm.manufacturerId}
                        selectedItemFallback={
                          lensForm.lineId
                            ? { id: lensForm.lineId, label: lensForm.lineName, isActive: true }
                            : null
                        }
                        loadOptions={async (query) => {
                          if (!lensForm.manufacturerId) return [];
                          const list = await masterDataApi.lookups.lensLines({
                            manufacturerId: lensForm.manufacturerId,
                            q: query,
                            activeOnly: true
                          });
                          return list.map((l) => ({ id: l.id, label: l.name, code: l.code, isActive: l.isActive }));
                        }}
                        onChange={(id, item) => {
                          setLensForm((p) => ({ ...p, lineId: id, lineName: item?.label || "" }));
                        }}
                        quickCreateEntity="lensLine"
                        quickCreateContext={{
                          manufacturerId: lensForm.manufacturerId || undefined,
                          manufacturerName: lensForm.manufacturerName || undefined
                        }}
                        canQuickCreate={canManageCategories}
                        placeholder={lensForm.manufacturerId ? "Selecione a linha..." : "Selecione o fabricante primeiro"}
                      />
                    </div>
                  </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Design da Lente</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={lensForm.designId}
                        selectedItemFallback={
                          lensForm.designId
                            ? { id: lensForm.designId, label: lensForm.designName, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.lensDesigns({ activeOnly: true });
                          return list.map((d) => ({ id: d.id, label: d.name, code: d.code, isActive: d.isActive }));
                        }}
                        onChange={(id, item) => {
                          setLensForm((p) => ({ ...p, designId: id, designName: item?.label || "" }));
                        }}
                        placeholder="Design da lente..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Material da Lente</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={lensForm.materialId}
                        selectedItemFallback={
                          lensForm.materialId
                            ? { id: lensForm.materialId, label: lensForm.materialName, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.lensMaterials({ activeOnly: true });
                          return list.map((m) => ({ id: m.id, label: m.name, isActive: m.isActive }));
                        }}
                        onChange={(id, item) => {
                          setLensForm((p) => ({ ...p, materialId: id, materialName: item?.label || "" }));
                        }}
                        placeholder="Material da lente..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Índice de Refração</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={lensForm.refractiveIndexId}
                        selectedItemFallback={
                          lensForm.refractiveIndexId
                            ? { id: lensForm.refractiveIndexId, label: lensForm.refractiveIndexLabel, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.lensRefractiveIndexes({ activeOnly: true });
                          return list.map((r: any) => ({
                            id: r.id,
                            label: `${r.value ? Number(r.value).toFixed(2) : ""} (${r.label})`,
                            code: r.code,
                            isActive: r.isActive
                          }));
                        }}
                        onChange={(id, item) => {
                          setLensForm((p) => ({ ...p, refractiveIndexId: id, refractiveIndexLabel: item?.label || "" }));
                        }}
                        placeholder="Índice de refração..."
                      />
                    </div>
                  </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Tratamentos da Lente</Label>
                    <div className="mt-1">
                      <MasterDataMultiCombobox
                        value={lensForm.treatmentIds}
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.lensTreatments({ activeOnly: true });
                          return list.map((t) => ({
                            id: t.id,
                            label: `${t.name} (${t.category})`,
                            isActive: t.isActive
                          }));
                        }}
                        onChange={(ids) => {
                          setLensForm((p) => ({ ...p, treatmentIds: ids }));
                        }}
                        quickCreateEntity="lensTreatment"
                        canQuickCreate={canManageCategories}
                        placeholder="Adicionar tratamentos..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Garantia (Meses)</Label>
                    <Input
                      value={lensForm.warrantyMonths}
                      onChange={(e) => setLensForm((p) => ({ ...p, warrantyMonths: e.target.value }))}
                      placeholder="Ex: 12"
                      className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
                    />
                  </div>
                </div>
              </div>
            ) : (
              // Armação Inline com Figuras Técnicas e Estilo Fiel
              <div className="space-y-4">
                <div>
                  <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3 flex items-center justify-between">
                    <span>MEDIDAS ISO BOXING & ESTRUTURA (MM)</span>
                    <span className="text-[10px] font-normal text-slate-400 lowercase">
                      clique no campo de cada dimensão para alterar
                    </span>
                  </div>

                  <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
                    {/* Haste */}
                    <div className="rounded-xl border border-slate-200/90 bg-white p-3 flex flex-col items-center justify-between shadow-2xs hover:border-primary/40 transition-colors">
                      <div className="h-16 w-full flex items-center justify-center">
                        <svg viewBox="0 0 100 45" className="h-12 w-auto select-none">
                          <path d="M 15 15 L 85 15 C 88 15 90 18 90 22 L 90 32 C 90 35 88 38 85 38" fill="none" stroke="#334155" strokeWidth="3.5" strokeLinecap="round" />
                          <path d="M 12 12 L 18 12 L 18 25 L 12 25 Z" fill="#334155" />
                          <line x1="12" y1="42" x2="88" y2="42" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 16 39 L 10 42 L 16 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 84 39 L 90 42 L 84 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                        </svg>
                      </div>
                      <div className="w-full mt-2 border-t border-slate-100 pt-2 text-left">
                        <Label className="text-[11px] text-slate-500 font-medium block mb-1">Haste</Label>
                        <div className="relative">
                          <Input
                            value={frameForm.haste}
                            onChange={(e) => setFrameForm((p) => ({ ...p, haste: e.target.value }))}
                            placeholder="Ex: 140"
                            className="h-8 font-mono text-xs bg-slate-50/70 border-slate-200 focus:bg-white pr-7"
                          />
                          <span className="absolute right-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400 font-mono select-none">mm</span>
                        </div>
                      </div>
                    </div>

                    {/* Altura (B) */}
                    <div className="rounded-xl border border-slate-200/90 bg-white p-3 flex flex-col items-center justify-between shadow-2xs hover:border-primary/40 transition-colors">
                      <div className="h-16 w-full flex items-center justify-center">
                        <svg viewBox="0 0 80 50" className="h-12 w-auto select-none">
                          <rect x="25" y="10" width="45" height="30" rx="8" fill="none" stroke="#334155" strokeWidth="2.5" />
                          <line x1="12" y1="10" x2="12" y2="40" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 9 14 L 12 8 L 15 14" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 9 36 L 12 42 L 15 36" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                        </svg>
                      </div>
                      <div className="w-full mt-2 border-t border-slate-100 pt-2 text-left">
                        <Label className="text-[11px] text-slate-500 font-medium block mb-1">Altura (B)</Label>
                        <div className="relative">
                          <Input
                            value={frameForm.medidaB}
                            onChange={(e) => setFrameForm((p) => ({ ...p, medidaB: e.target.value }))}
                            placeholder="Ex: 38"
                            className="h-8 font-mono text-xs bg-slate-50/70 border-slate-200 focus:bg-white pr-7"
                          />
                          <span className="absolute right-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400 font-mono select-none">mm</span>
                        </div>
                      </div>
                    </div>

                    {/* Ponte (DBL) */}
                    <div className="rounded-xl border border-slate-200/90 bg-white p-3 flex flex-col items-center justify-between shadow-2xs hover:border-primary/40 transition-colors">
                      <div className="h-16 w-full flex items-center justify-center">
                        <svg viewBox="0 0 100 50" className="h-12 w-auto select-none">
                          <rect x="8" y="12" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                          <rect x="56" y="12" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                          <path d="M 44 20 C 47 17 53 17 56 20" fill="none" stroke="#334155" strokeWidth="2.5" />
                          <line x1="42" y1="40" x2="58" y2="40" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 45 37 L 40 40 L 45 43" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 55 37 L 60 40 L 55 43" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                        </svg>
                      </div>
                      <div className="w-full mt-2 border-t border-slate-100 pt-2 text-left">
                        <Label className="text-[11px] text-slate-500 font-medium block mb-1">Ponte (DBL)</Label>
                        <div className="relative">
                          <Input
                            value={frameForm.ponte}
                            onChange={(e) => setFrameForm((p) => ({ ...p, ponte: e.target.value }))}
                            placeholder="Ex: 17"
                            className="h-8 font-mono text-xs bg-slate-50/70 border-slate-200 focus:bg-white pr-7"
                          />
                          <span className="absolute right-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400 font-mono select-none">mm</span>
                        </div>
                      </div>
                    </div>

                    {/* Aro (A) */}
                    <div className="rounded-xl border border-slate-200/90 bg-white p-3 flex flex-col items-center justify-between shadow-2xs hover:border-primary/40 transition-colors">
                      <div className="h-16 w-full flex items-center justify-center">
                        <svg viewBox="0 0 100 50" className="h-12 w-auto select-none">
                          <rect x="10" y="10" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                          <rect x="54" y="10" width="36" height="26" rx="6" fill="none" stroke="#334155" strokeWidth="2" />
                          <path d="M 46 18 C 48 16 52 16 54 18" fill="none" stroke="#334155" strokeWidth="2.5" />
                          <line x1="8" y1="42" x2="92" y2="42" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 12 39 L 6 42 L 12 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 88 39 L 94 42 L 88 45" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                        </svg>
                      </div>
                      <div className="w-full mt-2 border-t border-slate-100 pt-2 text-left">
                        <Label className="text-[11px] text-slate-500 font-medium block mb-1">Aro (A)</Label>
                        <div className="relative">
                          <Input
                            value={frameForm.frontal}
                            onChange={(e) => setFrameForm((p) => ({ ...p, frontal: e.target.value }))}
                            placeholder="Ex: 55"
                            className="h-8 font-mono text-xs bg-slate-50/70 border-slate-200 focus:bg-white pr-7"
                          />
                          <span className="absolute right-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400 font-mono select-none">mm</span>
                        </div>
                      </div>
                    </div>

                    {/* Diagonal (ED) */}
                    <div className="rounded-xl border border-slate-200/90 bg-white p-3 flex flex-col items-center justify-between shadow-2xs hover:border-primary/40 transition-colors">
                      <div className="h-16 w-full flex items-center justify-center">
                        <svg viewBox="0 0 80 50" className="h-12 w-auto select-none">
                          <rect x="18" y="8" width="44" height="34" rx="8" fill="none" stroke="#334155" strokeWidth="2.5" />
                          <line x1="24" y1="36" x2="56" y2="14" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 28 37 L 22 37 L 25 31" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                          <path d="M 52 13 L 58 13 L 55 19" fill="none" stroke="#2563eb" strokeWidth="1.5" />
                        </svg>
                      </div>
                      <div className="w-full mt-2 border-t border-slate-100 pt-2 text-left">
                        <Label className="text-[11px] text-slate-500 font-medium block mb-1">Diagonal (ED)</Label>
                        <div className="relative">
                          <Input
                            value={frameForm.ed}
                            onChange={(e) => setFrameForm((p) => ({ ...p, ed: e.target.value }))}
                            placeholder="Ex: 58"
                            className="h-8 font-mono text-xs bg-slate-50/70 border-slate-200 focus:bg-white pr-7"
                          />
                          <span className="absolute right-2 top-1/2 -translate-y-1/2 text-[10px] text-slate-400 font-mono select-none">mm</span>
                        </div>
                      </div>
                    </div>
                  </div>
                </div>

                {/* Linha 1 de Atributos: Cor, Formato, Gênero, Montagem */}
                <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 pt-2">
                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Cor Principal</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={frameForm.primaryColorId}
                        selectedItemFallback={
                          frameForm.primaryColorId
                            ? { id: frameForm.primaryColorId, label: frameForm.primaryColorName, isActive: true }
                            : null
                        }
                        loadOptions={async (query) => {
                          const list = await masterDataApi.lookups.colors({ q: query, activeOnly: true });
                          return list.map((c) => ({ id: c.id, label: c.name, code: c.hexCode, isActive: c.isActive }));
                        }}
                        onChange={(id, item) => {
                          setFrameForm((p) => ({ ...p, primaryColorId: id, primaryColorName: item?.label || "" }));
                        }}
                        quickCreateEntity="color"
                        canQuickCreate={canManageCategories}
                        placeholder="Cor..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Formato</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={frameForm.shapeId}
                        selectedItemFallback={
                          frameForm.shapeId
                            ? { id: frameForm.shapeId, label: frameForm.shapeName, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.shapes({ activeOnly: true });
                          return list.map((s) => ({ id: s.id, label: s.name, code: s.code, isActive: s.isActive }));
                        }}
                        onChange={(id, item) => {
                          setFrameForm((p) => ({ ...p, shapeId: id, shapeName: item?.label || "" }));
                        }}
                        quickCreateEntity="shape"
                        canQuickCreate={canManageCategories}
                        placeholder="Formato..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Gênero</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={frameForm.genderId}
                        selectedItemFallback={
                          frameForm.genderId
                            ? { id: frameForm.genderId, label: frameForm.genderName, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.genders({ activeOnly: true });
                          return list.map((g) => ({ id: g.id, label: g.name, code: g.code, isActive: g.isActive }));
                        }}
                        onChange={(id, item) => {
                          setFrameForm((p) => ({ ...p, genderId: id, genderName: item?.label || "" }));
                        }}
                        placeholder="Gênero..."
                      />
                    </div>
                  </div>

                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Tipo de Montagem</Label>
                    <div className="mt-1">
                      <MasterDataCombobox
                        value={frameForm.mountTypeId}
                        selectedItemFallback={
                          frameForm.mountTypeId
                            ? { id: frameForm.mountTypeId, label: frameForm.mountTypeName, isActive: true }
                            : null
                        }
                        loadOptions={async () => {
                          const list = await masterDataApi.lookups.mountTypes({ activeOnly: true });
                          return list.map((m) => ({ id: m.id, label: m.name, code: m.code, isActive: m.isActive }));
                        }}
                        onChange={(id, item) => {
                          setFrameForm((p) => ({ ...p, mountTypeId: id, mountTypeName: item?.label || "" }));
                        }}
                        placeholder="Montagem..."
                      />
                    </div>
                  </div>
                </div>

                {/* Linha 2 de Atributos: Materiais da Armação (N:N), Ref. Fabricante e Código Interno */}
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <Label className="text-xs font-semibold text-slate-700">Materiais da Armação (N:N)</Label>
                    <div className="mt-1">
                      <MasterDataMultiCombobox
                        value={frameForm.materialIds}
                        loadOptions={async (query) => {
                          const list = await masterDataApi.lookups.frameMaterials({ q: query, activeOnly: true });
                          return list.map((m) => ({ id: m.id, label: m.name, code: m.code, isActive: m.isActive }));
                        }}
                        onChange={(ids) => {
                          setFrameForm((p) => ({ ...p, materialIds: ids }));
                        }}
                        quickCreateEntity="frameMaterial"
                        canQuickCreate={canManageCategories}
                        placeholder="+ Adicionar material..."
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <div>
                      <Label className="text-xs font-semibold text-slate-700">Ref. Fabricante</Label>
                      <Input
                        value={frameForm.manufacturerCode}
                        onChange={(e) => setFrameForm((p) => ({ ...p, manufacturerCode: e.target.value }))}
                        placeholder="Ex: RB3300 001/55"
                        className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
                      />
                    </div>
                    <div>
                      <Label className="text-xs font-semibold text-slate-700">Código Interno</Label>
                      <Input
                        value={frameForm.internalCode}
                        onChange={(e) => setFrameForm((p) => ({ ...p, internalCode: e.target.value }))}
                        placeholder="Ex: ARM-01"
                        className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
                      />
                    </div>
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>

        {/* Bloco 3: Identificadores & Códigos de Barras GS1 / Internos */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <h3 className="text-sm font-bold text-slate-800 tracking-tight">Identificadores & Códigos de Barras</h3>
              <p className="text-xs text-slate-400">Padrões GS1 (EAN/GTIN) e códigos de rastreabilidade interna.</p>
            </div>
          </div>

          <div className="pt-4">
            <div className="rounded-lg border border-dashed border-slate-200 p-6 text-center">
              <Barcode className="h-6 w-6 text-slate-300 mx-auto mb-1.5" />
              <p className="text-xs text-slate-500">
                {generalForm.barcode.trim()
                  ? `Código informado: ${generalForm.barcode.trim()} (será salvo automaticamente)`
                  : "Nenhum código de barras cadastrado."}
              </p>
              <span className="text-[11px] text-slate-400 block mt-0.5">
                Informe o código de barras no campo acima em Catálogo & Classificação.
              </span>
            </div>
          </div>
        </div>
      </div>
    ),

    // ABA 2: COMERCIAL & ESTOQUE & VARIAÇÕES (CONSOLIDADO)
    comercial: (
      <div className="space-y-6">
        {/* Bloco 1: Precificação & Formação de Preço */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Precificação & Formação de Preço</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Edição Liberada
                </Badge>
              </div>
              <p className="text-xs text-slate-400">Preço de venda e custos autorizados para formação de margem.</p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4 pt-4">
            <div>
              <Label className="text-xs font-semibold text-slate-700">Preço de Venda (R$) *</Label>
              <Input
                type="text"
                value={commercialForm.price}
                onChange={(e) => {
                  const val = e.target.value;
                  setCommercialForm((p) => ({ ...p, price: val }));
                  setGeneralForm((p) => ({ ...p, price: val }));
                }}
                placeholder="0,00"
                className="mt-1 h-9 font-mono text-sm font-bold text-emerald-800 bg-white border-slate-300"
              />
              <span className="text-[10px] text-slate-400 mt-1 block">Praticado no PDV e balcão</span>
            </div>

            <div>
              <Label className="text-xs font-semibold text-slate-700">Custo Cadastral Base (R$)</Label>
              <Input
                type="text"
                value={commercialForm.cost}
                disabled={!canViewCommercialCost}
                onChange={(e) => {
                  const val = e.target.value;
                  setCommercialForm((p) => ({ ...p, cost: val }));
                  setGeneralForm((p) => ({ ...p, cost: val }));
                }}
                placeholder={canViewCommercialCost ? "0,00" : "Confidencial"}
                className="mt-1 h-9 font-mono text-sm font-medium bg-white border-slate-300"
              />
              <span className="text-[10px] text-slate-400 mt-1 block">Base para markup de catálogo</span>
            </div>

            <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Margem Bruta</span>
              <span className={`text-xl font-bold font-mono mt-1 block ${
                commercialMetrics?.margin != null && commercialMetrics.margin >= 25 ? "text-emerald-700" : "text-amber-700"
              }`}>
                {canViewCommercialCost && commercialMetrics?.margin != null
                  ? `${commercialMetrics.margin.toFixed(2)}%`
                  : "—"}
              </span>
              <span className="text-[10px] text-slate-400 mt-0.5 block">
                {canViewCommercialCost && commercialMetrics?.profit != null
                  ? `Lucro: ${formatMoney(commercialMetrics.profit)}`
                  : "Sob custo cadastral"}
              </span>
            </div>

            <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Markup</span>
              <span className="text-xl font-bold font-mono text-slate-900 mt-1 block">
                {canViewCommercialCost && commercialMetrics?.markup != null
                  ? `${commercialMetrics.markup.toFixed(2)}%`
                  : "—"}
              </span>
              <span className="text-[10px] text-slate-400 mt-0.5 block">Multiplicador sobre custo</span>
            </div>
          </div>
        </div>

        {/* Bloco 2: Controle de Estoque Inicial */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Posição de Estoque Inicial</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Edição Liberada
                </Badge>
              </div>
              <p className="text-xs text-slate-400">Configure os parâmetros e limites de reposição para as filiais ativas.</p>
            </div>
          </div>

          <div className="border border-slate-200 rounded-lg overflow-hidden">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase text-[10.5px]">
                <tr>
                  <th className="py-2.5 px-3">Filial</th>
                  <th className="py-2.5 px-3 w-32">Saldo Inicial</th>
                  <th className="py-2.5 px-3 w-32">Estoque Mínimo</th>
                  <th className="py-2.5 px-3 w-32">Estoque Máximo</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                <tr className="hover:bg-slate-50/50">
                  <td className="py-2.5 px-3 font-semibold text-slate-800">Matriz</td>
                  <td className="py-2.5 px-3">
                    <Input
                      type="number"
                      min="0"
                      defaultValue="0"
                      placeholder="0"
                      className="h-8 font-mono text-xs bg-white border-slate-300 w-24"
                    />
                  </td>
                  <td className="py-2.5 px-3">
                    <Input
                      type="number"
                      min="0"
                      defaultValue="1"
                      placeholder="Min"
                      className="h-8 font-mono text-xs bg-white border-slate-300 w-24"
                    />
                  </td>
                  <td className="py-2.5 px-3">
                    <Input
                      type="number"
                      min="0"
                      defaultValue="10"
                      placeholder="Max"
                      className="h-8 font-mono text-xs bg-white border-slate-300 w-24"
                    />
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
          <span className="text-[11px] text-slate-400 mt-2 block">
            * O Kardex oficial de movimentações será gerado automaticamente a partir do momento em que o produto for criado.
          </span>
        </div>

        {/* Bloco 3: Variações & Modelos Correlatos */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Variações & Modelos Correlatos</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Edição Liberada
                </Badge>
              </div>
              <p className="text-xs text-slate-400">Gere códigos correlatos para cores, aros e tamanhos adicionais.</p>
            </div>
            <Button
              variant="outline"
              size="sm"
              type="button"
              onClick={() => {
                toast.info("Variações de modelo", {
                  description: "Após salvar a referência base, adicione cores secundárias com um clique."
                });
              }}
              className="h-8 gap-1.5 text-xs text-slate-700"
            >
              <Plus className="h-3.5 w-3.5 text-slate-500" />
              Adicionar Variação
            </Button>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3">
            <div className="rounded-lg border border-slate-200 bg-slate-50/60 p-3">
              <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Variação Principal (Base)</span>
              <span className="font-mono text-xs font-bold text-slate-900 block mt-1">
                {generalForm.sku || "Auto-gerado"}
              </span>
              <span className="text-xs text-slate-500 block mt-0.5">
                Cor: {generalForm.productType === "frame" ? frameForm.primaryColorName || "Padrão" : "Padrão"} · Medida: {generalForm.productType === "frame" && frameForm.frontal ? `${frameForm.frontal}mm` : "Padrão"}
              </span>
            </div>
          </div>
        </div>
      </div>
    ),

    // ABA 3: FISCAL
    fiscal: (
      <div className="space-y-6">
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Classificação & Perfil Fiscal</h3>
                <Badge variant="outline" className="text-[10px] text-amber-700 border-amber-300 bg-amber-50 font-semibold">
                  Edição Liberada
                </Badge>
              </div>
              <p className="text-xs text-slate-400">Tributação de saída, NCM, CEST e origem da mercadoria.</p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-4 pt-4">
            <div>
              <Label className="text-xs font-semibold text-slate-700">NCM *</Label>
              <Input
                value={fiscalForm.ncm}
                onChange={(e) => {
                  const val = e.target.value;
                  setFiscalForm((p) => ({ ...p, ncm: val }));
                  setGeneralForm((p) => ({ ...p, ncm: val }));
                }}
                placeholder="Ex: 90031100"
                className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
              />
            </div>

            <div>
              <Label className="text-xs font-semibold text-slate-700">CEST</Label>
              <Input
                value={fiscalForm.cest}
                onChange={(e) => {
                  const val = e.target.value;
                  setFiscalForm((p) => ({ ...p, cest: val }));
                  setGeneralForm((p) => ({ ...p, cest: val }));
                }}
                placeholder="Ex: 1000100"
                className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
              />
            </div>

            <div>
              <Label className="text-xs font-semibold text-slate-700">CFOP Saída Interna</Label>
              <Input
                value={fiscalForm.cfopSaidaInterna}
                onChange={(e) => setFiscalForm((p) => ({ ...p, cfopSaidaInterna: e.target.value }))}
                placeholder="5.102"
                className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
              />
            </div>

            <div>
              <Label className="text-xs font-semibold text-slate-700">Origem da Mercadoria</Label>
              <Select
                value={String(fiscalForm.originCode)}
                onValueChange={(v) => setFiscalForm((p) => ({ ...p, originCode: parseInt(v, 10) }))}
              >
                <SelectTrigger className="mt-1 h-9 bg-white border-slate-300 text-xs">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="0">0 — Nacional</SelectItem>
                  <SelectItem value="1">1 — Estrangeira (Importação direta)</SelectItem>
                  <SelectItem value="2">2 — Estrangeira (Mercado interno)</SelectItem>
                </SelectContent>
              </Select>
            </div>

            <div>
              <Label className="text-xs font-semibold text-slate-700">Unidade Tributável</Label>
              <Input
                value={fiscalForm.taxUnit}
                onChange={(e) => setFiscalForm((p) => ({ ...p, taxUnit: e.target.value }))}
                placeholder="UN"
                className="mt-1 h-9 font-mono text-xs bg-white border-slate-300"
              />
            </div>
          </div>
        </div>
      </div>
    ),

    // ABA 4: FORNECEDORES
    fornecedores: (
      <div className="rounded-xl border border-slate-200/80 bg-white p-6 shadow-sm text-center">
        <p className="text-sm font-semibold text-slate-800">Vínculo de Fornecedores</p>
        <p className="text-xs text-slate-500 mt-1 max-w-md mx-auto">
          Vincule fornecedores com prazos de entrega, referências e últimos preços de compra na página de detalhes após salvar o produto.
        </p>
      </div>
    ),

    // ABA 5: MÍDIA & AUDITORIA
    midia: (
      <div className="space-y-6">
        <div className="rounded-xl border border-slate-200/80 bg-white p-6 shadow-sm text-center">
          <p className="text-sm font-semibold text-slate-800">Fotos e Mídias do Produto</p>
          <p className="text-xs text-slate-500 mt-1 max-w-md mx-auto">
            O upload de fotos e manuais técnicos estará disponível na página de detalhes após a gravação inicial.
          </p>
        </div>

        <div className="rounded-xl border border-slate-200/80 bg-white p-6 shadow-sm text-center">
          <p className="text-sm font-semibold text-slate-800">Trilha de Auditoria & Registro</p>
          <p className="text-xs text-slate-500 mt-1 max-w-md mx-auto">
            O histórico de alterações e auditoria será iniciado a partir do momento em que o produto for criado.
          </p>
        </div>
      </div>
    )
  };

  return (
    <SecondScreenLayout
      title="Produtos"
      description="Visualização operacional consolidada e gestão de catálogo."
      backHref="/cadastros/produtos"
      onBack={() => router.push("/cadastros/produtos")}
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/produtos" },
        { label: "Produtos", href: "/cadastros/produtos" },
        { label: "Novo" }
      ]}
      secondaryActions={
        <div className="flex items-center gap-2">
          {/* Botão Cancelar / Descartar Alterações */}
          <Button
            variant="outline"
            size="sm"
            onClick={() => router.push("/cadastros/produtos")}
            disabled={isSaving}
            className="h-10 gap-1.5 text-xs font-semibold bg-slate-50 hover:bg-slate-100 text-slate-700 border-slate-200 hover:border-slate-300 shadow-sm transition-all"
            type="button"
          >
            <X className="h-3.5 w-3.5 text-slate-500" />
            Descartar
          </Button>

          {/* Botão Salvar Produto */}
          <Button
            variant="default"
            size="sm"
            onClick={handleSaveProduct}
            disabled={isSaving || !generalForm.name.trim()}
            className="h-10 gap-1.5 text-xs font-semibold bg-primary hover:bg-primary/90 text-primary-foreground shadow-sm transition-all"
            type="button"
          >
            <Save className="h-3.5 w-3.5" />
            {isSaving ? "Salvando..." : "Salvar"}
          </Button>
        </div>
      }
    >
      {/* ========================================================
          CARD DE INFORMAÇÃO DO PRODUTO (SENIOR OPERATIONAL CARD)
          Posicionado diretamente acima da grid de abas (Visão Geral, etc.)
          Padrão visual 100% idêntico à tela de detalhes
          ======================================================== */}
      <div className="rounded-2xl border border-slate-200/90 bg-white p-5 lg:p-6 shadow-sm mb-6 transition-all hover:shadow-md">
        <div className="flex flex-col md:flex-row items-stretch gap-6">
          
          {/* Bloco Esquerda: Foto / Thumbnail */}
          <div className="relative shrink-0 w-36 h-36 sm:w-44 sm:h-44 md:w-48 md:h-48 rounded-2xl border border-slate-200 bg-gradient-to-br from-slate-50 to-slate-100/90 p-2.5 flex items-center justify-center overflow-hidden shadow-inner group self-start md:self-stretch">
            <div className="flex flex-col items-center justify-center text-slate-400 gap-1.5">
              <ImageIcon className="h-14 w-14 text-slate-300 stroke-[1.5]" />
              <span className="text-[11px] font-bold tracking-wider uppercase text-slate-400">Sem Foto</span>
            </div>
          </div>

          {/* Bloco Direita: Informações Textuais + Metadados */}
          <div className="min-w-0 flex-1 flex flex-col justify-between">
            {/* Linha 1: Nome do Produto à esquerda + Código do Produto no canto superior direito */}
            <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-3">
              <h1 className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-slate-900 break-words leading-snug flex-1" title={generalForm.name.trim() || "Produto"}>
                {generalForm.name.trim() || "Nome do Produto"}
              </h1>

              <div className="shrink-0 flex items-center gap-1.5 self-start">
                <span className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-slate-400">CÓD:</span>
                <span className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-indigo-700">
                  {generalForm.sku.trim() || "—"}
                </span>
              </div>
            </div>

            {/* Linha 2: Grade de Metadados Principais (Referência, Código de Barras, Marca/Modelo) */}
            <div className="mt-3 flex flex-wrap items-center gap-x-4 gap-y-1.5 text-xs text-slate-600">
              {/* Referência */}
              <div className="flex items-center gap-1.5 bg-slate-50 border border-slate-200/70 rounded-md px-2.5 py-1">
                <Tag className="h-3.5 w-3.5 text-slate-400" />
                <span className="text-[11px] font-medium text-slate-500">Referência:</span>
                <strong className="font-mono text-slate-800 font-bold">
                  {cleanDisplayString(generalForm.reference, "Não informada")}
                </strong>
              </div>

              {/* Código de Barras / GTIN */}
              <div className="flex items-center gap-1.5 bg-slate-50 border border-slate-200/70 rounded-md px-2.5 py-1">
                <Barcode className="h-3.5 w-3.5 text-slate-400" />
                <span className="text-[11px] font-medium text-slate-500">Código de Barras:</span>
                <strong className="font-mono text-slate-800 font-semibold">
                  {cleanDisplayString(generalForm.barcode, "Nenhum")}
                </strong>
              </div>

              {/* Marca / Modelo */}
              {(generalForm.brandName || generalForm.modelName) && (
                <div className="text-slate-500 text-[11px] hidden sm:flex items-center gap-1.5 bg-slate-50 border border-slate-200/70 rounded-md px-2.5 py-1">
                  <span className="text-[11px] font-medium text-slate-500">Marca/Modelo:</span>
                  <span className="font-semibold text-slate-800">
                    {cleanDisplayString(generalForm.brandName, "")}
                    {generalForm.modelName ? ` / ${cleanDisplayString(generalForm.modelName, "")}` : ""}
                  </span>
                </div>
              )}
            </div>

            {/* Linha 3: Badges de Status & Categoria */}
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <Badge
                className={
                  generalForm.status === "active"
                    ? "bg-emerald-50 text-emerald-700 border-emerald-200 font-medium"
                    : "bg-slate-100 text-slate-600 border-slate-200 font-medium"
                }
              >
                {generalForm.status === "active" ? "Ativo" : "Inativo"}
              </Badge>

              <Badge variant="outline" className="text-slate-700 border-slate-200 bg-slate-50 text-xs">
                {getProductTypeLabel(generalForm.productType)}
              </Badge>

              {generalForm.categoryName && (
                <Badge variant="outline" className="text-slate-700 border-slate-200 bg-slate-50 text-xs">
                  {cleanDisplayString(generalForm.categoryName, "")}
                </Badge>
              )}

              <Badge className="bg-rose-50 text-rose-700 border-rose-200 text-xs">
                Sem Estoque
              </Badge>
            </div>

            {/* Linha Inferior do Card: Criado/Atualizado + Filial */}
            <div className="mt-4 pt-3 border-t border-slate-100 flex flex-col sm:flex-row sm:items-center justify-between gap-3 text-xs text-slate-500">
              <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-slate-500">
                <span className="inline-flex items-center gap-1.5">
                  <Calendar className="h-3.5 w-3.5 text-slate-400" />
                  Criado em: <strong className="font-semibold text-slate-700">{new Date().toLocaleDateString("pt-BR")}</strong>
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <Calendar className="h-3.5 w-3.5 text-slate-400" />
                  Atualizado em: <strong className="font-semibold text-slate-700">—</strong>
                </span>
              </div>

              <div className="flex items-center sm:justify-end">
                <span className="inline-flex items-center gap-1.5 text-slate-600 font-medium">
                  <MapPin className="h-3.5 w-3.5 text-slate-400" />
                  Filial: <strong className="font-semibold text-slate-800">Matriz</strong>
                </span>
              </div>
            </div>

          </div>
        </div>
      </div>

      {/* TABS DE CONTEÚDO */}
      <SecondScreenTabs items={produtosTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />

      {/* MODAL DE BUSCA AVANÇADA DE NCM */}
      <Dialog
        open={showNcmModal}
        onOpenChange={(open) => {
          if (!open) {
            setShowNcmModal(false);
            setNcmSearchTerm("");
          }
        }}
      >
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-slate-900 flex items-center gap-2">
              <Search className="h-4 w-4 text-primary" />
              Busca de Classificação Fiscal (NCM)
            </DialogTitle>
            <DialogDescription className="text-xs text-slate-500">
              Selecione o NCM apropriado para armações, lentes ou insumos ópticos.
            </DialogDescription>
          </DialogHeader>

          <div className="py-2 space-y-3">
            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-slate-400" />
              <Input
                value={ncmSearchTerm}
                onChange={(e) => setNcmSearchTerm(e.target.value)}
                placeholder="Pesquisar por código NCM ou descrição (ex: plástico, lente)..."
                className="pl-9 h-9 text-xs"
                autoFocus
              />
            </div>

            <div className="max-h-60 overflow-y-auto space-y-1 rounded-lg border border-slate-100 p-1">
              {[
                { code: "90031100", desc: "Armações de plástico, para óculos e artigos semelhantes", cat: "Armações" },
                { code: "90031910", desc: "Armações de metais comuns, para óculos e artigos semelhantes", cat: "Armações" },
                { code: "90031990", desc: "Outras armações de outras matérias", cat: "Armações" },
                { code: "90015000", desc: "Lentes para óculos de outras matérias (resina, policarbonato, etc.)", cat: "Lentes" },
                { code: "90014000", desc: "Lentes de vidro para óculos", cat: "Lentes" },
                { code: "90013000", desc: "Lentes de contato", cat: "Contato" },
                { code: "90041000", desc: "Óculos de sol", cat: "Solar" },
                { code: "90049010", desc: "Óculos para correção", cat: "Óculos" },
                { code: "90039090", desc: "Partes e acessórios para armações de óculos", cat: "Peças" },
                { code: "33079000", desc: "Soluções de limpeza para lentes de contato e óculos", cat: "Acessórios" }
              ]
                .filter((item) => {
                  if (!ncmSearchTerm.trim()) return true;
                  const q = ncmSearchTerm.toLowerCase();
                  return item.code.includes(q) || item.desc.toLowerCase().includes(q) || item.cat.toLowerCase().includes(q);
                })
                .map((item) => (
                  <div
                    key={item.code}
                    onClick={() => {
                      setGeneralForm((p) => ({ ...p, ncm: item.code }));
                      setFiscalForm((p) => ({ ...p, ncm: item.code }));
                      setShowNcmModal(false);
                      setNcmSearchTerm("");
                    }}
                    className="flex items-center justify-between p-2.5 rounded-lg hover:bg-slate-50 cursor-pointer border border-transparent hover:border-slate-200 transition-colors"
                  >
                    <div className="min-w-0 pr-3">
                      <div className="flex items-center gap-2">
                        <span className="font-mono text-xs font-bold text-slate-900 bg-slate-100 px-1.5 py-0.5 rounded">
                          {item.code}
                        </span>
                        <Badge variant="outline" className="text-[10px] py-0 px-1 text-slate-500 border-slate-200">
                          {item.cat}
                        </Badge>
                      </div>
                      <p className="mt-1 text-xs text-slate-600 line-clamp-1">{item.desc}</p>
                    </div>
                    <Button variant="ghost" size="sm" className="h-7 text-xs text-primary font-semibold shrink-0">
                      Selecionar
                    </Button>
                  </div>
                ))}
            </div>
          </div>
        </DialogContent>
      </Dialog>

      {/* MODAL DE AVISO DE DESVÍNCULO MARCA -> MODELO */}
      <ParentChangeWarningModal
        open={parentWarning.open}
        onOpenChange={(open) => setParentWarning((p) => ({ ...p, open }))}
        parentLabel="Marca"
        childLabel="Modelo"
        currentParentName={parentWarning.currentParentName}
        newParentName={parentWarning.newParentName}
        currentChildName={parentWarning.currentChildName}
        onConfirmChangeAndClearChild={() => {
          setGeneralForm((p) => ({
            ...p,
            brandId: parentWarning.newParentId,
            brandName: parentWarning.newParentName,
            modelId: null,
            modelName: ""
          }));
          setParentWarning((p) => ({ ...p, open: false }));
        }}
        onCancel={() => setParentWarning((p) => ({ ...p, open: false }))}
      />
    </SecondScreenLayout>
  );
}
