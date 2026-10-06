"use client";

import React, { useEffect, useMemo, useState, useCallback } from "react";
import { useParams, useRouter } from "next/navigation";
import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import type { ProdutoData, ProdutoTipo, ProdutoCategoriaOptica } from "@/features/registry/entities/produtos/types";
import { produtosTabs } from "@/features/registry/entities/produtos/definitions";
import { SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from "@/components/ui/dropdown-menu";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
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
  Calendar,
  Copy,
  MapPin,
  MoreHorizontal,
  Pencil,
  Power,
  Trash2,
  Plus,
  ArrowRight,
  Barcode,
  Layers,
  Sparkles,
  ExternalLink,
  ShieldCheck,
  Check,
  X,
  AlertCircle,
  PackagePlus,
  ImageIcon,
  Tag,
  Eye,
  Save,
  Search,
  Calculator
} from "lucide-react";
import { masterDataApi } from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { cleanDisplayString } from "@/lib/utils/productFinancials";
import { MasterDataCombobox } from "@/components/master-data/MasterDataCombobox";
import { MasterDataMultiCombobox } from "@/components/master-data/MasterDataMultiCombobox";
import { ParentChangeWarningModal } from "@/components/master-data/ParentChangeWarningModal";
import { ConcurrencyConflictDialog } from "@/components/registry/ConcurrencyConflictDialog";
import { SectionEditDrawer } from "@/components/master-data/SectionEditDrawer";
import { OpticalFrameTechnicalPanel } from "@/components/optical/OpticalFrameTechnicalPanel";
import { OpticalLensTechnicalPanel } from "@/components/optical/OpticalLensTechnicalPanel";
import { OpticalContactLensTechnicalPanel } from "@/components/optical/OpticalContactLensTechnicalPanel";
import { StockAdjustmentDialog } from "@/components/stock/StockAdjustmentDialog";
import { StockKardexTable } from "@/components/stock/StockKardexTable";
import { AddProductSupplierDialog } from "@/components/suppliers/AddProductSupplierDialog";

export default function ProdutoDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const { can } = usePermissions();

  // Permissões Reais Canônicas (com fallback hierárquico products.manage / catalog.manage)
  const canEditProduct = can("products.edit") || can("products.manage") || can("catalog.manage");
  const canDeleteProduct = can("products.delete") || can("products.manage") || can("catalog.manage");
  const canCreateProduct = can("products.create") || can("products.manage") || can("catalog.manage");
  const canManageCategories = can("products.categories.manage") || can("products.manage") || can("catalog.manage");
  const canViewCommercialCost = can("sales.cost.view") || can("pricing.manage") || can("products.manage");
  const canViewStockCost = can("stock.cost.view") || can("products.manage");
  const canManagePricing = can("pricing.manage") || can("products.manage");
  const canAdjustStock = can("stock.adjustment.create") || can("stock.manage");
  const canManageSuppliers = can("suppliers.manage") || can("products.manage");

  const adapter = useMemo(() => createRegistryAdapter<ProdutoData>("produtos"), []);
  const [record, setRecord] = useState<RegistryRecord<ProdutoData> | null>(null);
  const [loading, setLoading] = useState(true);
  const [activeTab, setActiveTab] = useState(produtosTabs[0]?.id ?? "geral");

  // Dialogs de Ações do Sistema
  const [showConflictDialog, setShowConflictDialog] = useState(false);
  const [conflictMessage, setConflictMessage] = useState<string>("");
  const [isReloading, setIsReloading] = useState(false);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [showAdjustmentDialog, setShowAdjustmentDialog] = useState(false);
  const [showAddSupplierDialog, setShowAddSupplierDialog] = useState(false);
  const [supplierToDelete, setSupplierToDelete] = useState<{ id: string; name: string } | null>(null);
  const [isDeletingSupplier, setIsDeletingSupplier] = useState(false);
  const [kardexRefreshKey, setKardexRefreshKey] = useState(0);

  // Edição Direta nos Campos (Liberado sob demanda via botão Editar)
  const [isEditing, setIsEditing] = useState(false);
  const [showDiscardDialog, setShowDiscardDialog] = useState(false);
  const [pendingNavigation, setPendingNavigation] = useState<string | null>(null);
  const [drawerGeneralOpen, setDrawerGeneralOpen] = useState(false);
  const [drawerOpticalOpen, setDrawerOpticalOpen] = useState(false);
  const [drawerCommercialOpen, setDrawerCommercialOpen] = useState(false);
  const [drawerFiscalOpen, setDrawerFiscalOpen] = useState(false);
  const [drawerBarcodeOpen, setDrawerBarcodeOpen] = useState(false);

  // Estados de Edição Seccional (com dirty state tracking)
  const [isSavingGeneral, setIsSavingGeneral] = useState(false);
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
    // Campos Fiscais e Comerciais integrados na Visão Geral (padrão B15)
    ncm: "",
    cest: "",
    cost: "",
    price: "",
    profitMarginPercent: ""
  });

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

  // Form de Especificação Óptica
  const [isSavingOptical, setIsSavingOptical] = useState(false);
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

  // Form Comercial
  const [isSavingCommercial, setIsSavingCommercial] = useState(false);
  const [commercialForm, setCommercialForm] = useState({
    price: "",
    cost: ""
  });

  // Form Fiscal
  const [isSavingFiscal, setIsSavingFiscal] = useState(false);
  const [fiscalForm, setFiscalForm] = useState({
    ncm: "",
    cest: "",
    originCode: 0,
    taxUnit: "UN",
    cfopSaidaInterna: "5.102"
  });

  // Form Novo Barcode
  const [isAddingBarcode, setIsAddingBarcode] = useState(false);
  const [newBarcode, setNewBarcode] = useState({
    barcode: "",
    type: "ean13",
    isPrimary: false
  });

  // Carregamento do Produto
  const loadProduct = useCallback(async () => {
    try {
      setIsReloading(true);
      const res = await adapter.getById(id);
      setRecord(res);
    } catch (err: any) {
      const msg = typeof err?.message === "string" && !err.message.includes("42703")
        ? err.message
        : "Não foi possível carregar os dados detalhados do produto. Tente atualizar a página.";
      toast.error("Não foi possível carregar o produto", {
        description: msg
      });
    } finally {
      setIsReloading(false);
      setLoading(false);
    }
  }, [adapter, id]);

  useEffect(() => {
    loadProduct();
  }, [loadProduct]);

  // Formatações Utilitárias
  const formatMoney = (v?: number | null) => {
    if (v === null || v === undefined) return "Não informado";
    return v.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
  };

  const getProductTypeLabel = (type?: string, optCat?: string) => {
    if (type === "frame" || optCat === "armacao") return "Armação";
    if (type === "lens" || optCat === "lente") return "Lente";
    if (type === "contact_lens" || optCat === "lente_contato") return "Lente de Contato";
    if (type === "sunglass" || optCat === "solar") return "Óculos Solar";
    if (type === "accessory" || optCat === "acessorio") return "Acessório";
    if (type === "service") return "Serviço";
    return "Produto";
  };

  // Cálculo Comercial Derivado
  const commercialMetrics = useMemo(() => {
    if (!record) return null;
    const price = record.data.precoCustos?.precoVenda ?? 0;
    const cost = record.data.precoCustos?.custo ?? null;

    if (cost === null || cost === undefined) {
      return {
        price,
        cost: null,
        profit: null,
        margin: null,
        markup: null
      };
    }

    const profit = price - cost;
    const margin = price > 0 ? (profit / price) * 100 : 0;
    const markup = cost > 0 ? (profit / cost) * 100 : 0;

    return {
      price,
      cost,
      profit,
      margin,
      markup
    };
  }, [record]);

  // Resumo de Estoque Consolidado
  const stockSummary = useMemo(() => {
    const est = record?.data.estoque;
    const balances = est?.balancesByBranch ?? [];
    const totalPhysical = est?.estoqueAtual ?? 0;
    const totalReserved = est?.reservado ?? 0;
    const totalAvailable = est?.disponivel ?? Math.max(0, totalPhysical - totalReserved);

    return {
      totalPhysical,
      totalReserved,
      totalAvailable,
      balances
    };
  }, [record]);

  // Branches extraídas para modais
  const branches = useMemo(() => {
    if (!record?.data.estoque?.balancesByBranch) return [{ id: "matriz", name: "Matriz" }];
    return record.data.estoque.balancesByBranch.map((b) => ({
      id: b.branchId || "matriz",
      name: b.branchName || "Matriz"
    }));
  }, [record]);

  // Identificação de Barcodes (GS1 vs Interno)
  const barcodesList = useMemo(() => {
    return record?.data.barcodes ?? [];
  }, [record]);

  const primaryGtin = useMemo(() => {
    const primary = barcodesList.find((b) => b.isPrimary);
    if (primary) return primary.barcode;
    const firstEan = barcodesList.find((b) => b.type?.startsWith("ean") || b.type?.startsWith("gtin"));
    return firstEan?.barcode ?? record?.data.codigoBarras ?? null;
  }, [barcodesList, record]);

  // Imagem Principal / Foto do Produto
  const primaryImage = useMemo(() => {
    if (!record) return null;
    if (record.data.midia?.imagemPrincipalUrl) return record.data.midia.imagemPrincipalUrl;
    if (record.data.midia?.galeriaUrls?.length) return record.data.midia.galeriaUrls[0];
    const imageAttachment = record.attachments?.find((att) =>
      att.mimeType?.startsWith("image/") || /\.(png|jpe?g|webp|gif|svg)$/i.test(att.name || att.url || "")
    );
    return imageAttachment?.url ?? null;
  }, [record]);

  // Referência do Produto (Fabricante ou Interna)
  const productReference = useMemo(() => {
    if (!record) return null;
    return record.data.opticoArmacao?.codigoFabricante ||
      record.data.codigoInterno ||
      record.data.fornecedores?.[0]?.referenciaFornecedor ||
      record.data.sku ||
      null;
  }, [record]);

  // --- Handlers de Ações Globais ---
  const handleToggleActive = async () => {
    if (!record) return;
    const nextStatus = record.status === "active" ? "inactive" : "active";
    try {
      await masterDataApi.products.updateGeneral(record.id, {
        sku: record.data.sku,
        name: record.data.nome,
        description: record.data.descricao,
        brandId: record.data.marcaId || null,
        modelId: record.data.modeloId || null,
        categoryId: record.data.categoriaId || null,
        collectionId: record.data.colecaoId || null,
        status: nextStatus,
        stockControl: record.data.estoque?.controlaEstoque ?? true,
        productType: record.data.tipo === "servico" ? "service" : (record.data.categoriaOptica === "lente" ? "lens" : "frame"),
        version: record.version
      });
      await loadProduct();
      toast.success(nextStatus === "active" ? "Produto ativado com sucesso" : "Produto inativado com sucesso");
    } catch (err: any) {
      if (err?.status === 409 || err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err?.message);
        setShowConflictDialog(true);
      } else {
        toast.error("Erro ao alterar status do produto", { description: err?.message });
      }
    }
  };

  // Inicialização e Controle de Edição de Todos os Containers
  const initializeGeneralForm = useCallback(() => {
    if (!record) return;
    const d = record.data;
    const priceVal = d.precoCustos?.precoVenda != null ? String(d.precoCustos.precoVenda) : "";
    const costVal = d.precoCustos?.custo != null ? String(d.precoCustos.custo) : "";
    const pNum = parseFloat(priceVal.replace(",", "."));
    const cNum = parseFloat(costVal.replace(",", "."));
    let profitPercent = "";
    if (!isNaN(pNum) && !isNaN(cNum) && cNum > 0) {
      profitPercent = (((pNum - cNum) / cNum) * 100).toFixed(2);
    }

    const currentRef = d.opticoArmacao?.codigoFabricante ||
      d.codigoInterno ||
      d.fornecedores?.[0]?.referenciaFornecedor ||
      "";

    setGeneralForm({
      name: d.nome || "",
      sku: d.sku || "",
      status: record.status,
      brandId: d.marcaId || d.brandLookup?.id || null,
      brandName: d.brandLookup?.name || d.marca || "",
      modelId: d.modeloId || d.modelLookup?.id || null,
      modelName: d.modelLookup?.name ? `${d.modelLookup.code} - ${d.modelLookup.name}` : (d.modelo || ""),
      categoryId: d.categoriaId || d.categoryLookup?.id || null,
      categoryName: d.categoryLookup?.name || d.categoria || "",
      collectionId: d.colecaoId || d.collectionLookup?.id || null,
      collectionName: d.collectionLookup?.name || d.colecao || "",
      description: d.descricao || "",
      productType: d.tipo === "servico" ? "service" : (d.categoriaOptica === "lente" ? "lens" : "frame"),
      reference: currentRef,
      ncm: d.fiscal?.ncm || "",
      cest: d.fiscal?.cest || "",
      cost: costVal,
      price: priceVal,
      profitMarginPercent: profitPercent
    });

    // Sincroniza formulário Comercial
    setCommercialForm({
      price: priceVal,
      cost: costVal
    });

    // Sincroniza formulário Fiscal
    setFiscalForm({
      ncm: d.fiscal?.ncm || "",
      cest: d.fiscal?.cest || "",
      originCode: d.fiscal?.originCode ?? 0,
      taxUnit: d.fiscal?.taxUnit || "UN",
      cfopSaidaInterna: d.fiscal?.cfopSaidaInterna || d.fiscal?.cfopPadrao || "5.102"
    });

    // Sincroniza formulário Óptico - Armação
    const f = d.opticoArmacao;
    setFrameForm({
      frontal: f?.frontal != null ? String(f.frontal) : "",
      medidaB: f?.medidaB != null ? String(f.medidaB) : "",
      ponte: f?.ponte != null ? String(f.ponte) : "",
      ed: f?.ed != null ? String(f.ed) : "",
      haste: f?.haste != null ? String(f.haste) : "",
      shapeId: f?.shapeId || null,
      shapeName: f?.shapeName || f?.formato || "",
      genderId: f?.genderId || null,
      genderName: f?.genderName || f?.genero || "",
      mountTypeId: f?.mountTypeId || null,
      mountTypeName: f?.mountTypeName || "",
      primaryColorId: f?.primaryColorId || null,
      primaryColorName: f?.primaryColorName || f?.cor || "",
      materialIds: f?.materials ? f.materials.map((m) => m.id) : undefined,
      manufacturerCode: f?.codigoFabricante || "",
      internalCode: f?.codigoInterno || ""
    });

    // Sincroniza formulário Óptico - Lente
    const l = d.opticoLente;
    setLensForm({
      manufacturerId: l?.manufacturerId || null,
      manufacturerName: l?.manufacturerName || l?.fabricante || "",
      lineId: l?.lineId || null,
      lineName: l?.lineName || l?.linha || "",
      designId: l?.designId || null,
      designName: l?.designName || "",
      materialId: l?.materialId || null,
      materialName: l?.materialName || l?.material || "",
      refractiveIndexId: l?.refractiveIndexId || null,
      refractiveIndexLabel: l?.refractiveIndexLabel || l?.indice || "",
      warrantyMonths: l?.garantiaMeses ? String(l.garantiaMeses) : "",
      treatmentIds: l?.treatments ? l.treatments.map((t) => t.id) : undefined,
      blueLight: Boolean(l?.luzAzul),
      photosensitive: Boolean(l?.fotossensivel),
      polarized: Boolean(l?.polarizada),
      antiReflective: Boolean(l?.antirreflexo)
    });
  }, [record]);

  // Sincronização inicial automática dos campos para edição imediata (modelo B15)
  useEffect(() => {
    if (record) {
      initializeGeneralForm();
    }
  }, [record, initializeGeneralForm]);

  // Auditoria detalhada de alterações (Antigo > Novo) para a confirmação de descarte
  const modifiedFields = useMemo(() => {
    if (!record) return [];
    const d = record.data;
    const diffs: { field: string; oldVal: string; newVal: string }[] = [];

    const checkDiff = (field: string, oldVal: any, newVal: any) => {
      const oStr = (oldVal ?? "").toString().trim();
      const nStr = (newVal ?? "").toString().trim();
      if (oStr !== nStr) {
        diffs.push({
          field,
          oldVal: oStr || "(vazio)",
          newVal: nStr || "(vazio)"
        });
      }
    };

    // Dados Gerais
    checkDiff("Nome do Produto", d.nome, generalForm.name);
    checkDiff("Status", record.status === "active" ? "Ativo" : "Inativo", generalForm.status === "active" ? "Ativo" : "Inativo");
    checkDiff("Marca", d.brandLookup?.name || d.marca, generalForm.brandName);
    checkDiff("Modelo", d.modelLookup?.name || d.modelo, generalForm.modelName);
    checkDiff("Categoria", d.categoryLookup?.name || d.categoria, generalForm.categoryName);
    checkDiff("Coleção", d.collectionLookup?.name || d.colecao, generalForm.collectionName);
    checkDiff("Descrição", d.descricao, generalForm.description);

    const origRef = d.opticoArmacao?.codigoFabricante ||
      d.codigoInterno ||
      d.fornecedores?.[0]?.referenciaFornecedor ||
      "";
    checkDiff("Referência", origRef, generalForm.reference);

    // Comercial (Preço e Custo)
    const origPrice = d.precoCustos?.precoVenda != null ? String(d.precoCustos.precoVenda) : "";
    const origCost = d.precoCustos?.custo != null ? String(d.precoCustos.custo) : "";
    checkDiff("Preço de Venda", origPrice, commercialForm.price || generalForm.price);
    checkDiff("Custo Cadastral", origCost, commercialForm.cost || generalForm.cost);

    // Fiscal
    checkDiff("NCM", d.fiscal?.ncm, fiscalForm.ncm || generalForm.ncm);
    checkDiff("CEST", d.fiscal?.cest, fiscalForm.cest || generalForm.cest);
    checkDiff("CFOP Saída Interna", d.fiscal?.cfopSaidaInterna || d.fiscal?.cfopPadrao || "5.102", fiscalForm.cfopSaidaInterna);
    checkDiff("Origem da Mercadoria", String(d.fiscal?.originCode ?? 0), String(fiscalForm.originCode));
    checkDiff("Unidade Tributável", d.fiscal?.taxUnit || "UN", fiscalForm.taxUnit);

    // Especificação Técnica Óptica
    if (d.categoriaOptica === "lente") {
      const l = d.opticoLente;
      checkDiff("Fabricante de Lente", l?.manufacturerName || l?.fabricante, lensForm.manufacturerName);
      checkDiff("Linha da Lente", l?.lineName || l?.linha, lensForm.lineName);
      checkDiff("Design da Lente", l?.designName, lensForm.designName);
      checkDiff("Material da Lente", l?.materialName || l?.material, lensForm.materialName);
      checkDiff("Garantia (Meses)", l?.garantiaMeses ? String(l.garantiaMeses) : "", lensForm.warrantyMonths);
    } else {
      const f = d.opticoArmacao;
      checkDiff("Aro (A)", f?.frontal != null ? String(f.frontal) : "", frameForm.frontal);
      checkDiff("Altura (B)", f?.medidaB != null ? String(f.medidaB) : "", frameForm.medidaB);
      checkDiff("Ponte (DBL)", f?.ponte != null ? String(f.ponte) : "", frameForm.ponte);
      checkDiff("Diagonal (ED)", f?.ed != null ? String(f.ed) : "", frameForm.ed);
      checkDiff("Haste", f?.haste != null ? String(f.haste) : "", frameForm.haste);
      checkDiff("Formato", f?.shapeName || f?.formato, frameForm.shapeName);
      checkDiff("Gênero", f?.genderName || f?.genero, frameForm.genderName);
      checkDiff("Cor Principal", f?.primaryColorName || f?.cor, frameForm.primaryColorName);
      checkDiff("Tipo de Montagem", f?.mountTypeName, frameForm.mountTypeName);
      checkDiff("Ref. Fabricante", f?.codigoFabricante, frameForm.manufacturerCode);
      checkDiff("Código Interno", f?.codigoInterno, frameForm.internalCode);
    }

    return diffs;
  }, [record, generalForm, commercialForm, fiscalForm, frameForm, lensForm]);

  const isGeneralDirty = useMemo(() => {
    return modifiedFields.length > 0;
  }, [modifiedFields]);

  const handleStartEditing = () => {
    initializeGeneralForm();
    setIsEditing(true);
  };

  const handleCancelEditing = (targetHref?: string) => {
    if (isGeneralDirty) {
      if (targetHref) {
        setPendingNavigation(targetHref);
      } else {
        setPendingNavigation(null);
      }
      setShowDiscardDialog(true);
    } else {
      if (targetHref) {
        router.push(targetHref);
      } else {
        initializeGeneralForm();
        setIsEditing(false);
      }
    }
  };

  const handleConfirmDiscard = () => {
    initializeGeneralForm();
    setIsEditing(false);
    setShowDiscardDialog(false);
    if (pendingNavigation) {
      const dest = pendingNavigation;
      setPendingNavigation(null);
      router.push(dest);
    }
  };

  // --- Handlers de Abertura dos Drawers com Inicialização Segura ---
  const openGeneralDrawer = () => {
    initializeGeneralForm();
    setDrawerGeneralOpen(true);
  };

  // Salva TODOS os containers consolidados (mesmo que alterados ou não)
  const handleSaveGeneral = async (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    if (!record) return;
    setIsSavingGeneral(true);
    try {
      let currentVersion = record.version;

      // 1. Atualizar Geral (Nome, SKU, Marca, Modelo, Categoria, Coleção, etc.)
      const updatedGeneral = await masterDataApi.products.updateGeneral(record.id, {
        sku: generalForm.sku || null,
        name: generalForm.name.trim(),
        description: generalForm.description.trim() || null,
        brandId: generalForm.brandId || null,
        modelId: generalForm.modelId || null,
        categoryId: generalForm.categoryId || null,
        collectionId: generalForm.collectionId || null,
        status: generalForm.status,
        stockControl: record.data.estoque?.controlaEstoque ?? true,
        productType: generalForm.productType,
        version: currentVersion
      });
      if (updatedGeneral?.version) currentVersion = updatedGeneral.version;

      // 2. Atualizar Fiscal (Consolidado: valores do fiscalForm sincronizados com generalForm)
      const ncmToSave = (fiscalForm.ncm || generalForm.ncm || "").trim();
      const cestToSave = (fiscalForm.cest || generalForm.cest || "").trim();
      const updatedFiscal = await masterDataApi.products.updateFiscal(record.id, {
        ncm: ncmToSave || null,
        cest: cestToSave || null,
        originCode: fiscalForm.originCode ?? record.data.fiscal?.originCode ?? 0,
        taxUnit: (fiscalForm.taxUnit || record.data.fiscal?.taxUnit || "UN").trim(),
        cfopSaidaInterna: (fiscalForm.cfopSaidaInterna || record.data.fiscal?.cfopSaidaInterna || record.data.fiscal?.cfopPadrao || "5.102").trim(),
        version: currentVersion
      });
      if (updatedFiscal?.version) currentVersion = updatedFiscal.version;

      // 3. Atualizar Comercial (Consolidado: valores de commercialForm ou generalForm)
      const rawPrice = commercialForm.price || generalForm.price || "";
      const rawCost = commercialForm.cost || generalForm.cost || "";
      const priceVal = parseFloat(rawPrice.replace(",", "."));
      const costVal = rawCost.trim() !== "" ? parseFloat(rawCost.replace(",", ".")) : null;

      const updatedCommercial = await masterDataApi.products.updateCommercial(record.id, {
        price: isNaN(priceVal) ? 0 : priceVal,
        cost: costVal,
        version: currentVersion
      });
      if (updatedCommercial?.version) currentVersion = updatedCommercial.version;

      // 4. Atualizar Especificação Técnica Óptica (Armação ou Lente)
      const pType = record.data.categoriaOptica === "lente" ? "lens" : "frame";
      const newRef = (generalForm.reference || frameForm.manufacturerCode || "").trim() || null;

      const updatedOpt = await masterDataApi.products.updateOpticalSpecification(record.id, {
        productType: pType,
        version: currentVersion,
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
      if (updatedOpt?.version) currentVersion = updatedOpt.version;

      toast.success("Todos os containers e dados do produto salvos com sucesso");
      setDrawerGeneralOpen(false);
      setDrawerOpticalOpen(false);
      setDrawerCommercialOpen(false);
      setDrawerFiscalOpen(false);
      setShowDiscardDialog(false);
      setIsEditing(false);
      await loadProduct();
      if (pendingNavigation) {
        const dest = pendingNavigation;
        setPendingNavigation(null);
        router.push(dest);
      }
    } catch (err: any) {
      if (err?.status === 409 || err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err?.message);
        setShowConflictDialog(true);
      } else {
        toast.error("Não foi possível salvar alterações", {
          description: err?.message || "Verifique as validações de catálogo."
        });
      }
    } finally {
      setIsSavingGeneral(false);
    }
  };

  const openOpticalDrawer = () => {
    if (!record) return;
    const f = record.data.opticoArmacao;
    setFrameForm({
      frontal: f?.frontal || "",
      medidaB: f?.medidaB || "",
      ponte: f?.ponte || "",
      ed: f?.ed || "",
      haste: f?.haste || "",
      shapeId: f?.shapeId || null,
      shapeName: f?.shapeName || f?.formato || "",
      genderId: f?.genderId || null,
      genderName: f?.genderName || f?.genero || "",
      mountTypeId: f?.mountTypeId || null,
      mountTypeName: f?.mountTypeName || "",
      primaryColorId: f?.primaryColorId || null,
      primaryColorName: f?.primaryColorName || f?.cor || "",
      materialIds: f?.materials ? f.materials.map((m) => m.id) : undefined,
      manufacturerCode: f?.codigoFabricante || "",
      internalCode: f?.codigoInterno || ""
    });

    const l = record.data.opticoLente;
    setLensForm({
      manufacturerId: l?.manufacturerId || null,
      manufacturerName: l?.manufacturerName || l?.fabricante || "",
      lineId: l?.lineId || null,
      lineName: l?.lineName || l?.linha || "",
      designId: l?.designId || null,
      designName: l?.designName || "",
      materialId: l?.materialId || null,
      materialName: l?.materialName || l?.material || "",
      refractiveIndexId: l?.refractiveIndexId || null,
      refractiveIndexLabel: l?.refractiveIndexLabel || l?.indice || "",
      warrantyMonths: l?.garantiaMeses ? String(l.garantiaMeses) : "",
      treatmentIds: l?.treatments ? l.treatments.map((t) => t.id) : undefined,
      blueLight: Boolean(l?.luzAzul),
      photosensitive: Boolean(l?.fotossensivel),
      polarized: Boolean(l?.polarizada),
      antiReflective: Boolean(l?.antirreflexo)
    });

    setDrawerOpticalOpen(true);
  };

  const handleSaveOptical = async () => {
    if (!record) return;
    setIsSavingOptical(true);
    const pType = record.data.categoriaOptica === "lente" ? "lens" : "frame";

    try {
      await masterDataApi.products.updateOpticalSpecification(record.id, {
        productType: pType,
        version: record.version,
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
          manufacturerCode: frameForm.manufacturerCode.trim() || null,
          internalCode: frameForm.internalCode.trim() || null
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

      toast.success("Especificação técnica salva com sucesso");
      setDrawerOpticalOpen(false);
      await loadProduct();
    } catch (err: any) {
      if (err?.status === 409 || err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err?.message);
        setShowConflictDialog(true);
      } else {
        toast.error("Não foi possível salvar especificação óptica", {
          description: err?.message
        });
      }
    } finally {
      setIsSavingOptical(false);
    }
  };

  const openCommercialDrawer = () => {
    if (!record) return;
    setCommercialForm({
      price: String(record.data.precoCustos?.precoVenda ?? 0),
      cost: record.data.precoCustos?.custo !== null && record.data.precoCustos?.custo !== undefined
        ? String(record.data.precoCustos.custo)
        : ""
    });
    setDrawerCommercialOpen(true);
  };

  const handleSaveCommercial = async () => {
    if (!record) return;
    setIsSavingCommercial(true);
    try {
      const priceVal = parseFloat(commercialForm.price.replace(",", "."));
      const costVal = commercialForm.cost.trim() !== "" ? parseFloat(commercialForm.cost.replace(",", ".")) : null;

      await masterDataApi.products.updateCommercial(record.id, {
        price: isNaN(priceVal) ? 0 : priceVal,
        cost: costVal,
        version: record.version
      });

      toast.success("Dados comerciais atualizados com sucesso");
      setDrawerCommercialOpen(false);
      await loadProduct();
    } catch (err: any) {
      if (err?.status === 409 || err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err?.message);
        setShowConflictDialog(true);
      } else {
        toast.error("Erro ao atualizar preço comercial", { description: err?.message });
      }
    } finally {
      setIsSavingCommercial(false);
    }
  };

  const openFiscalDrawer = () => {
    if (!record) return;
    const f = record.data.fiscal;
    setFiscalForm({
      ncm: f.ncm || "",
      cest: f.cest || "",
      originCode: f.originCode ?? 0,
      taxUnit: f.taxUnit || "UN",
      cfopSaidaInterna: f.cfopSaidaInterna || f.cfopPadrao || "5.102"
    });
    setDrawerFiscalOpen(true);
  };

  const handleSaveFiscal = async () => {
    if (!record) return;
    setIsSavingFiscal(true);
    try {
      await masterDataApi.products.updateFiscal(record.id, {
        ncm: fiscalForm.ncm.trim() || null,
        cest: fiscalForm.cest.trim() || null,
        originCode: fiscalForm.originCode,
        taxUnit: fiscalForm.taxUnit.trim() || "UN",
        cfopSaidaInterna: fiscalForm.cfopSaidaInterna.trim() || "5.102",
        version: record.version
      });

      toast.success("Perfil fiscal atualizado com sucesso");
      setDrawerFiscalOpen(false);
      await loadProduct();
    } catch (err: any) {
      if (err?.status === 409 || err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err?.message);
        setShowConflictDialog(true);
      } else {
        toast.error("Erro ao salvar dados fiscais", { description: err?.message });
      }
    } finally {
      setIsSavingFiscal(false);
    }
  };

  const handleAddBarcode = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!record || !newBarcode.barcode.trim()) return;
    setIsAddingBarcode(true);
    try {
      await masterDataApi.products.addBarcode(record.id, {
        barcode: newBarcode.barcode.trim(),
        type: newBarcode.type,
        isPrimary: newBarcode.isPrimary
      });
      toast.success("Código de barras cadastrado com sucesso");
      setNewBarcode({ barcode: "", type: "ean13", isPrimary: false });
      setDrawerBarcodeOpen(false);
      await loadProduct();
    } catch (err: any) {
      toast.error("Falha ao adicionar código de barras", { description: err?.message });
    } finally {
      setIsAddingBarcode(false);
    }
  };

  const handleDeleteBarcode = async (barcodeId?: string) => {
    if (!record || !barcodeId) return;
    try {
      await masterDataApi.products.deleteBarcode(record.id, barcodeId);
      toast.success("Código de barras removido");
      await loadProduct();
    } catch (err: any) {
      toast.error("Erro ao remover código de barras", { description: err?.message });
    }
  };

  const handleDeleteSupplier = async () => {
    if (!record || !supplierToDelete) return;
    setIsDeletingSupplier(true);
    try {
      await masterDataApi.products.deleteSupplier(record.id, supplierToDelete.id);
      toast.success("Fornecedor desvinculado com sucesso");
      setSupplierToDelete(null);
      await loadProduct();
    } catch (err: any) {
      toast.error("Erro ao desvincular fornecedor", { description: err?.message });
    } finally {
      setIsDeletingSupplier(false);
    }
  };

  // Renderização das Abas
  const panels: Record<string, React.ReactNode> = {
    // ABA 1: VISÃO GERAL
    geral: (
      <div className="space-y-6">
        {/* Bloco 1: Identificação & Classificação de Catálogo */}
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Catálogo & Classificação</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Modo Edição Ativo
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">Classificação taxonômica, marca, tributos fiscais e valores do produto.</p>
            </div>
          </div>

          {isEditing ? (
            /* Formulário Inline Direto nos Campos de Catálogo & Classificação (Padrão Senior B15) */
            <div className="space-y-6 pt-4">
              {/* Linha 1: Nome do produto */}
              <div>
                <Label className="text-xs font-semibold text-slate-700">Nome do produto *</Label>
                <Input
                  value={generalForm.name}
                  onChange={(e) => setGeneralForm((p) => ({ ...p, name: e.target.value }))}
                  placeholder="Ex.: Óculos Ray-Ban Aviador RB3025"
                  className="mt-1 h-10 text-sm font-medium text-slate-900 bg-white border-slate-300 focus:border-primary shadow-2xs"
                />
              </div>

              {/* Linha 2: Marca (drop + clear + add) e Tipo (drop) */}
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
                          return (list || []).map((b) => ({ id: b.id, label: b.label, code: b.code, isActive: b.isActive }));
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

              {/* Linha 3: Referência (editável) e Código de Barras (GTIN/EAN) */}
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
                    value={primaryGtin || ""}
                    disabled
                    readOnly
                    placeholder="Não cadastrado"
                    className="mt-1 h-9 font-mono text-xs bg-slate-50 text-slate-700 border-slate-200 cursor-not-allowed"
                    title="Gerenciado na aba de Código de Barras."
                  />
                </div>
              </div>

              {/* Linha 4: NCM (busca com lupa) e CEST (com botão limpar) */}
              <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
                {/* NCM com Lupa de Busca estilo B15 */}
                <div>
                  <div className="flex items-center justify-between">
                    <Label className="text-xs font-semibold text-slate-700">NCM</Label>
                    <span className="text-[10px] text-slate-400">Classificação fiscal mercadológica</span>
                  </div>
                  <div className="relative mt-1">
                    <Input
                      value={generalForm.ncm}
                      onChange={(e) => setGeneralForm((p) => ({ ...p, ncm: e.target.value }))}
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

                {/* CEST com botão Limpar estilo B15 */}
                <div>
                  <div className="flex items-center justify-between">
                    <Label className="text-xs font-semibold text-slate-700">CEST</Label>
                    <span className="text-[10px] text-slate-400">Código de Substituição Tributária</span>
                  </div>
                  <div className="relative mt-1 flex items-center gap-1.5">
                    <Input
                      value={generalForm.cest}
                      onChange={(e) => setGeneralForm((p) => ({ ...p, cest: e.target.value }))}
                      placeholder="Forneça um CEST (7 dígitos)"
                      className="h-9 font-mono text-xs bg-white border-slate-300"
                    />
                    {generalForm.cest && (
                      <button
                        type="button"
                        onClick={() => setGeneralForm((p) => ({ ...p, cest: "" }))}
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

              {/* Seção Valores estilo B15: Custo, Lucro % e Valor de venda */}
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
                    <Label className="text-xs font-semibold text-slate-700">Valor de venda (R$)</Label>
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
                  placeholder="Informações adicionais do produto, detalhes de importação XML, características..."
                  rows={3}
                  className="mt-1 text-xs bg-white border-slate-300"
                />
              </div>
            </div>
          ) : (
            /* Modo Leitura / Normal */
            <>
              <div className="grid grid-cols-2 md:grid-cols-4 gap-4 pt-4">
                {/* Nome */}
                <div className="border-b border-slate-100 pb-2 md:col-span-2">
                  <span className="block text-[11px] font-medium text-slate-400">Nome do Produto</span>
                  <span className="block mt-0.5 text-xs font-semibold text-slate-900 truncate">
                    {cleanDisplayString(record?.data.nome, "—")}
                  </span>
                </div>

                {/* Código do Produto */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Código do Produto</span>
                  <span className="block mt-0.5 text-xs font-mono font-bold text-slate-900">
                    {record?.data.sku || "—"}
                  </span>
                </div>

                {/* Status */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Status</span>
                  <div className="mt-0.5">
                    <Badge
                      className={
                        record?.status === "active"
                          ? "bg-emerald-50 text-emerald-700 border-emerald-200 text-[10px] font-medium"
                          : "bg-slate-100 text-slate-600 border-slate-200 text-[10px] font-medium"
                      }
                    >
                      {record?.status === "active" ? "Ativo" : "Inativo"}
                    </Badge>
                  </div>
                </div>

                {/* Marca */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Marca</span>
                  <div className="mt-0.5 text-xs font-semibold text-slate-900 flex items-center gap-1.5">
                    <span>{record?.data.brandLookup?.name || record?.data.marca || "—"}</span>
                    {record?.data.brandLookup && !record.data.brandLookup.isActive && (
                      <Badge variant="outline" className="text-[10px] text-amber-700 bg-amber-50 border-amber-200">
                        Inativa
                      </Badge>
                    )}
                  </div>
                </div>

                {/* Modelo */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Modelo</span>
                  <div className="mt-0.5 text-xs font-semibold text-slate-900 flex items-center gap-1.5">
                    <span>
                      {record?.data.modelLookup
                        ? `${record.data.modelLookup.code} - ${record.data.modelLookup.name}`
                        : (record?.data.modelo || "—")}
                    </span>
                    {record?.data.modelLookup && !record.data.modelLookup.isActive && (
                      <Badge variant="outline" className="text-[10px] text-amber-700 bg-amber-50 border-amber-200">
                        Inativo
                      </Badge>
                    )}
                  </div>
                </div>

                {/* Taxonomia Comercial Canônica */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Taxonomia Comercial</span>
                  <div className="mt-0.5 text-xs font-semibold text-slate-900 flex items-center gap-1">
                    <span>{record?.data.categoryLookup?.name || record?.data.categoria || "Não categorizado"}</span>
                    {record?.data.categoryLookup && (
                      <span className="text-[10px] font-medium text-slate-400 font-mono">
                        ({record.data.categoryLookup.nodeType})
                      </span>
                    )}
                    {record?.data.categoryLookup && !record.data.categoryLookup.isActive && (
                      <Badge variant="outline" className="text-[10px] text-amber-700 bg-amber-50 border-amber-200 ml-1">
                        Inativa
                      </Badge>
                    )}
                  </div>
                </div>

                {/* Coleção */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Coleção</span>
                  <span className="block mt-0.5 text-xs font-semibold text-slate-900">
                    {record?.data.collectionLookup?.name || record?.data.colecao || "—"}
                  </span>
                </div>

                {/* Referência */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Referência</span>
                  <span className="block mt-0.5 text-xs font-mono font-semibold text-slate-900">
                    {productReference || "Não informada"}
                  </span>
                </div>

                {/* Tipo de Controle */}
                <div className="border-b border-slate-100 pb-2">
                  <span className="block text-[11px] font-medium text-slate-400">Controle de Estoque</span>
                  <span className="block mt-0.5 text-xs font-semibold text-slate-900">
                    {record?.data.estoque?.controlaEstoque ? "Ativo por Filial" : "Desativado"}
                  </span>
                </div>

                {/* GTIN Principal */}
                <div className="border-b border-slate-100 pb-2 md:col-span-2">
                  <span className="block text-[11px] font-medium text-slate-400">GTIN Principal</span>
                  <span className="block mt-0.5 text-xs font-mono font-semibold text-slate-900">
                    {primaryGtin || "Nenhum código cadastrado"}
                  </span>
                </div>
              </div>

              {/* Descrição */}
              {record?.data.descricao?.trim() && (
                <div className="mt-4 pt-3 border-t border-slate-100 text-xs text-slate-600">
                  <span className="font-semibold text-slate-700 block mb-1">Descrição:</span>
                  <p className="whitespace-pre-wrap leading-relaxed">{record.data.descricao}</p>
                </div>
              )}
            </>
          )}
        </div>

        {/* Bloco 2: Especificação Técnica Óptica Integrada na Visão Geral */}
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Especificação Técnica Óptica</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Edição Liberada
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">
                {record?.data.categoriaOptica === "lente"
                  ? "Parâmetros ópticos da lente, tratamentos e índice de refração."
                  : record?.data.categoriaOptica === "lente_contato"
                    ? "Parâmetros e hidratação da lente de contato."
                    : "Dimensões ISO Boxing e atributos da armação."}
              </p>
            </div>
          </div>

          <div className="pt-4">
            {isEditing ? (
              // MODO EDIÇÃO INLINE: ESPECIFICAÇÃO ÓPTICA
              record?.data.categoriaOptica === "lente" ? (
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
                            return list.map((idx) => ({
                              id: idx.id,
                              label: `${idx.value.toFixed(2)} (${idx.label})`,
                              isActive: idx.isActive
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
                      <Label className="text-xs font-semibold text-slate-700">Tratamentos Vinculados (N:N)</Label>
                      <div className="mt-1">
                        <MasterDataMultiCombobox
                          value={lensForm.treatmentIds}
                          initialItems={record?.data.opticoLente?.treatments?.map((t) => ({
                            id: t.id,
                            label: t.name,
                            isActive: t.isActive
                          }))}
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
                // Armação Inline
                <div className="space-y-4">
                  {/* Medidas ISO Boxing com Figuras Técnicas e Inputs Integrados */}
                  <div>
                    <div className="text-[11px] font-bold uppercase tracking-wider text-slate-500 mb-3 flex items-center justify-between">
                      <span>Medidas ISO Boxing & Estrutura (mm)</span>
                      <span className="text-[10px] font-normal text-slate-400 lowercase">
                        clique no campo de cada dimensão para alterar
                      </span>
                    </div>

                    <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-5 gap-3">
                      {/* Card 1: Haste */}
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

                      {/* Card 2: Altura (B) */}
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

                      {/* Card 3: Ponte (DBL) */}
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

                      {/* Card 4: Aro (A) */}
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

                      {/* Card 5: Diagonal (ED) */}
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

                  {/* Atributos da Armação */}
                  <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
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
                          loadOptions={async (query) => {
                            const list = await masterDataApi.lookups.shapes({ q: query, activeOnly: true });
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

                  {/* Materiais e Referências */}
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    <div>
                      <Label className="text-xs font-semibold text-slate-700">Materiais da Armação (N:N)</Label>
                      <div className="mt-1">
                        <MasterDataMultiCombobox
                          value={frameForm.materialIds}
                          initialItems={record?.data.opticoArmacao?.materials?.map((m) => ({
                            id: m.id,
                            label: m.name,
                            isActive: m.isActive
                          }))}
                          loadOptions={async (query) => {
                            const list = await masterDataApi.lookups.frameMaterials({ q: query, activeOnly: true });
                            return list.map((m) => ({ id: m.id, label: m.name, code: m.code, isActive: m.isActive }));
                          }}
                          onChange={(ids) => {
                            setFrameForm((p) => ({ ...p, materialIds: ids }));
                          }}
                          quickCreateEntity="frameMaterial"
                          canQuickCreate={canManageCategories}
                          placeholder="Adicionar material..."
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
              )
            ) : (
              // MODO LEITURA
              record?.data.categoriaOptica === "lente" ? (
                <OpticalLensTechnicalPanel data={record.data.opticoLente} />
              ) : record?.data.categoriaOptica === "lente_contato" ? (
                <OpticalContactLensTechnicalPanel data={record.data.opticoLenteContato} />
              ) : (
                <OpticalFrameTechnicalPanel data={record?.data.opticoArmacao} />
              )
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
            {canEditProduct && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => setDrawerBarcodeOpen(true)}
                className="h-8 gap-1.5 text-xs text-slate-700"
              >
                <Plus className="h-3.5 w-3.5 text-slate-500" />
                Adicionar Código
              </Button>
            )}
          </div>

          <div className="pt-4">
            {barcodesList.length === 0 ? (
              <div className="rounded-lg border border-dashed border-slate-200 p-4 text-center">
                <Barcode className="h-6 w-6 text-slate-300 mx-auto mb-1.5" />
                <p className="text-xs text-slate-500">Nenhum código de barras cadastrado.</p>
                <span className="text-[11px] text-slate-400 block mt-0.5">
                  O SKU do produto ({record?.data.sku || "—"}) não é utilizado como código GS1.
                </span>
              </div>
            ) : (
              <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3">
                {barcodesList.map((b) => (
                  <div
                    key={b.id || b.barcode}
                    className="flex items-center justify-between p-3 rounded-lg border border-slate-200/80 bg-slate-50/50"
                  >
                    <div>
                      <div className="flex items-center gap-1.5">
                        <span className="font-mono text-xs font-bold text-slate-900">{b.barcode}</span>
                        {b.isPrimary && (
                          <Badge className="bg-emerald-50 text-emerald-700 border-emerald-200 text-[10px] py-0 px-1.5">
                            Principal
                          </Badge>
                        )}
                      </div>
                      <span className="text-[10px] text-slate-400 font-mono block mt-0.5">
                        Tipo: {b.type?.toUpperCase() || "EAN"}
                      </span>
                    </div>

                    {canEditProduct && (
                      <Button
                        variant="ghost"
                        size="icon"
                        onClick={() => handleDeleteBarcode(b.id)}
                        className="h-7 w-7 text-slate-400 hover:text-destructive"
                        title="Remover código de barras"
                        type="button"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </Button>
                    )}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
    ),

    // ABA 2: COMERCIAL & ESTOQUE & VARIAÇÕES (CONSOLIDADO)
    comercial: (
      <div className="space-y-6">
        {/* Bloco 1: Precificação & Formação de Preço */}
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Precificação & Formação de Preço</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Edição Liberada
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">Preço de venda e custos autorizados para formação de margem.</p>
            </div>
          </div>

          {isEditing ? (
            /* Formulário Inline Direto no Card Comercial */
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
          ) : (
            /* Modo Leitura / Normal */
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4 pt-4">
              {/* Preço de Venda */}
              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Preço de Venda</span>
                <span className="text-xl font-bold font-mono text-slate-900 mt-1 block">
                  {formatMoney(commercialMetrics?.price)}
                </span>
                <span className="text-[10px] text-slate-400 mt-0.5 block">Praticado no PDV e balcão</span>
              </div>

              {/* Custo Cadastral */}
              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Custo Cadastral</span>
                <span className="text-xl font-bold font-mono text-slate-900 mt-1 block">
                  {canViewCommercialCost ? formatMoney(commercialMetrics?.cost) : "Confidencial"}
                </span>
                <span className="text-[10px] text-slate-400 mt-0.5 block">Base para markup de catálogo</span>
              </div>

              {/* Margem de Lucro */}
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

              {/* Markup */}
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
          )}

          {/* Custos Operacionais e Históricos (fontes isoladas) */}
          <div className="mt-5 border-t border-slate-100 pt-4">
            <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block mb-3">
              Custos Operacionais & Históricos (Auditoria)
            </span>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <div className="border border-slate-200/80 rounded-lg p-3 bg-white">
                <span className="text-[11px] text-slate-400 font-medium block">Custo Médio de Estoque</span>
                <span className="text-sm font-semibold font-mono text-slate-800 mt-0.5 block">
                  {canViewStockCost ? "Calculado via Estoque V2" : "Acesso restrito"}
                </span>
                <span className="text-[10px] text-slate-400 block mt-1">Gerado a partir das entradas de NFe</span>
              </div>

              <div className="border border-slate-200/80 rounded-lg p-3 bg-white">
                <span className="text-[11px] text-slate-400 font-medium block">Último Preço de Compra</span>
                <span className="text-sm font-semibold font-mono text-slate-800 mt-0.5 block">
                  {canViewCommercialCost
                    ? formatMoney(record?.data.fornecedores?.[0]?.precoCompra ?? null)
                    : "Confidencial"}
                </span>
                <span className="text-[10px] text-slate-400 block mt-1">Última movimentação de suprimentos</span>
              </div>

              <div className="border border-slate-200/80 rounded-lg p-3 bg-white">
                <span className="text-[11px] text-slate-400 font-medium block">Fornecedor Preferencial</span>
                <span className="text-sm font-semibold text-slate-800 mt-0.5 block">
                  {record?.data.fornecedores?.find((f) => f.principal)?.fornecedorNome || "Não definido"}
                </span>
                <span className="text-[10px] text-slate-400 block mt-1">Vínculo principal do produto</span>
              </div>
            </div>
          </div>
        </div>

        {/* Bloco 2: Posição de Estoque por Filial & Kardex */}
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Posição de Estoque por Filial</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Edição Liberada
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">Saldos físicos, reservas de venda/OS e quantidade disponível real.</p>
            </div>
            {canAdjustStock && (
              <Button
                variant={isEditing ? "default" : "outline"}
                size="sm"
                onClick={() => setShowAdjustmentDialog(true)}
                className={`h-8 gap-1.5 text-xs ${isEditing ? "bg-primary text-white" : "text-slate-700"}`}
              >
                <Plus className="h-3.5 w-3.5" />
                Lançar Ajuste de Estoque
              </Button>
            )}
          </div>

          <div className="pt-4">
            <div className="grid grid-cols-1 md:grid-cols-3 gap-3 mb-4">
              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Saldo Físico Geral</span>
                <span className="text-2xl font-bold font-mono text-slate-900 mt-1 block">
                  {stockSummary.totalPhysical} <span className="text-xs font-normal text-slate-500">un.</span>
                </span>
              </div>

              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Total Reservado</span>
                <span className="text-2xl font-bold font-mono text-amber-600 mt-1 block">
                  {stockSummary.totalReserved} <span className="text-xs font-normal text-slate-500">un.</span>
                </span>
              </div>

              <div className="rounded-xl border border-slate-200 bg-slate-50/70 p-3.5">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block">Disponível para Venda</span>
                <span className="text-2xl font-bold font-mono text-emerald-700 mt-1 block">
                  {stockSummary.totalAvailable} <span className="text-xs font-normal text-slate-500">un.</span>
                </span>
              </div>
            </div>

            {/* Tabela de Filiais */}
            <div className="border border-slate-200 rounded-lg overflow-hidden">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase text-[10.5px]">
                  <tr>
                    <th className="py-2.5 px-3">Filial</th>
                    <th className="py-2.5 px-3 text-right">Físico</th>
                    <th className="py-2.5 px-3 text-right">Reservado</th>
                    <th className="py-2.5 px-3 text-right">Disponível</th>
                    <th className="py-2.5 px-3 text-right">{isEditing ? "Estoque Mín / Máx" : "Mín / Máx"}</th>
                    {isEditing && <th className="py-2.5 px-3 text-right">Ação</th>}
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {stockSummary.balances.length === 0 ? (
                    <tr>
                      <td colSpan={isEditing ? 6 : 5} className="py-3 px-3 text-center text-slate-400">
                        Nenhum saldo registrado nas filiais.
                      </td>
                    </tr>
                  ) : (
                    stockSummary.balances.map((b) => (
                      <tr key={b.branchId || b.branchName} className="hover:bg-slate-50/50">
                        <td className="py-2.5 px-3 font-semibold text-slate-800">{b.branchName}</td>
                        <td className="py-2.5 px-3 text-right font-mono font-medium">{b.balance}</td>
                        <td className="py-2.5 px-3 text-right font-mono text-amber-600 font-medium">{b.reserved}</td>
                        <td className="py-2.5 px-3 text-right font-mono text-emerald-700 font-bold">{b.available}</td>
                        <td className="py-2.5 px-3 text-right font-mono text-slate-700">
                          {b.minStock != null ? b.minStock : "0"} / {b.maxStock != null ? b.maxStock : "—"}
                        </td>
                        {isEditing && (
                          <td className="py-2.5 px-3 text-right">
                            <Button
                              variant="ghost"
                              size="sm"
                              onClick={() => setShowAdjustmentDialog(true)}
                              className="h-7 text-[11px] text-primary hover:text-primary font-semibold px-2"
                              title="Ajustar saldo desta filial"
                            >
                              Ajustar Saldo
                            </Button>
                          </td>
                        )}
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>

        {/* Bloco 3: Kardex de Movimentações */}
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="pb-3 border-b border-slate-100 mb-4">
            <h3 className="text-sm font-bold text-slate-800 tracking-tight">Kardex de Movimentações</h3>
            <p className="text-xs text-slate-400">Extrato oficial de entradas, saídas, vendas e ajustes.</p>
          </div>
          <StockKardexTable key={kardexRefreshKey} productId={id} />
        </div>

        {/* Bloco 4: Variações & Modelos Correlatos */}
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Variações & Modelos Correlatos</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Edição Liberada
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">Produtos do mesmo modelo ou variantes legadas vinculadas.</p>
            </div>
            {isEditing && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => {
                  toast.info("Vincular variação", {
                    description: "Abra a criação de produto com mesma referência para gerar nova variação."
                  });
                }}
                className="h-8 gap-1.5 text-xs text-slate-700"
              >
                <Plus className="h-3.5 w-3.5 text-slate-500" />
                Adicionar Variação
              </Button>
            )}
          </div>

          {(record?.data.variacoes ?? []).length === 0 ? (
            <div className="rounded-lg border border-dashed border-slate-200 p-6 text-center text-slate-400 text-xs">
              Nenhuma variação cadastrada para este produto.
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
              {record?.data.variacoes.map((v) => (
                <div key={v.sku} className="rounded-lg border border-slate-200 p-3 bg-slate-50/50 flex items-center justify-between">
                  <div>
                    <span className="font-mono text-xs font-bold text-slate-900 block">{v.sku}</span>
                    <span className="text-xs text-slate-600 block mt-1">
                      Cor: {v.cor || "—"} · Tamanho: {v.tamanho || "—"} · Material: {v.material || "—"}
                    </span>
                  </div>
                  {isEditing && (
                    <Button
                      variant="ghost"
                      size="icon"
                      className="h-7 w-7 text-slate-400 hover:text-rose-600"
                      title="Remover variação"
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </Button>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    ),

    // ABA 3: FISCAL
    fiscal: (
      <div className="space-y-6">
        <div className={`rounded-xl border bg-white p-5 shadow-sm transition-all ${isEditing ? "border-primary/40 ring-1 ring-primary/20" : "border-slate-200/80"}`}>
          <div className="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <div className="flex items-center gap-2">
                <h3 className="text-sm font-bold text-slate-800 tracking-tight">Classificação & Perfil Fiscal</h3>
                {isEditing && (
                  <Badge variant="outline" className="text-[10px] text-primary border-primary/30 bg-primary/10 font-semibold animate-pulse">
                    Edição Liberada
                  </Badge>
                )}
              </div>
              <p className="text-xs text-slate-400">Tributação de saída, NCM, CEST e origem da mercadoria.</p>
            </div>
          </div>

          {isEditing ? (
            /* Formulário Inline Direto no Card Fiscal */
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
                  placeholder="Ex: 9003.11.00"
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
                  placeholder="Ex: 10.001.00"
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
          ) : (
            /* Modo Leitura / Normal */
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4 pt-4">
              <div className="border-b border-slate-100 pb-2">
                <span className="block text-[11px] font-medium text-slate-400">NCM</span>
                <span className="block mt-0.5 text-xs font-mono font-bold text-slate-900">
                  {record?.data?.fiscal?.ncm || "Não informado"}
                </span>
              </div>

              <div className="border-b border-slate-100 pb-2">
                <span className="block text-[11px] font-medium text-slate-400">CEST</span>
                <span className="block mt-0.5 text-xs font-mono font-semibold text-slate-900">
                  {record?.data?.fiscal?.cest || "Não se aplica"}
                </span>
              </div>

              <div className="border-b border-slate-100 pb-2">
                <span className="block text-[11px] font-medium text-slate-400">CFOP Saída Interna</span>
                <span className="block mt-0.5 text-xs font-mono font-semibold text-slate-900">
                  {record?.data?.fiscal?.cfopSaidaInterna || record?.data?.fiscal?.cfopPadrao || "5.102"}
                </span>
              </div>

              <div className="border-b border-slate-100 pb-2">
                <span className="block text-[11px] font-medium text-slate-400">Origem da Mercadoria</span>
                <span className="block mt-0.5 text-xs font-semibold text-slate-900">
                  {record?.data?.fiscal?.originCode === 0 ? "0 — Nacional" :
                   record?.data?.fiscal?.originCode === 1 ? "1 — Estrangeira (Importação direta)" :
                   record?.data?.fiscal?.originCode === 2 ? "2 — Estrangeira (Mercado interno)" :
                   `${record?.data?.fiscal?.originCode ?? 0} — Origem cadastrada`}
                </span>
              </div>

              <div className="border-b border-slate-100 pb-2">
                <span className="block text-[11px] font-medium text-slate-400">Unidade Tributável</span>
                <span className="block mt-0.5 text-xs font-mono font-semibold text-slate-900">
                  {record?.data?.fiscal?.taxUnit || "UN"}
                </span>
              </div>
            </div>
          )}
        </div>
      </div>
    ),

    // ABA 4: FORNECEDORES
    fornecedores: (
      <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
        <div className="flex items-center justify-between pb-3 border-b border-slate-100 mb-4">
          <div>
            <h3 className="text-sm font-bold text-slate-800 tracking-tight">Fornecedores Vinculados</h3>
            <p className="text-xs text-slate-400">Fontes de suprimento com referências de compra e prazos de entrega.</p>
          </div>
          {canManageSuppliers && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => setShowAddSupplierDialog(true)}
              className="h-8 gap-1.5 text-xs text-slate-700"
            >
              <Plus className="h-3.5 w-3.5 text-slate-500" />
              Vincular Fornecedor
            </Button>
          )}
        </div>

        {(record?.data.fornecedores ?? []).length === 0 ? (
          <div className="rounded-lg border border-dashed border-slate-200 p-6 text-center text-slate-400 text-xs">
            Nenhum fornecedor vinculado a este produto.
          </div>
        ) : (
          <div className="border border-slate-200 rounded-lg overflow-hidden">
            <table className="w-full text-left text-xs">
              <thead className="bg-slate-50 border-b border-slate-200 text-slate-500 font-semibold uppercase text-[10.5px]">
                <tr>
                  <th className="py-2.5 px-3">Fornecedor</th>
                  <th className="py-2.5 px-3">Código no Fornecedor</th>
                  <th className="py-2.5 px-3">Ref. Fornecedor</th>
                  <th className="py-2.5 px-3 text-right">Último Custo</th>
                  <th className="py-2.5 px-3 text-right">Prazo</th>
                  <th className="py-2.5 px-3 text-center">Preferencial</th>
                  {canManageSuppliers && <th className="py-2.5 px-3 text-right">Ações</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {record?.data.fornecedores.map((f, idx) => (
                  <tr key={f.id || `${f.supplierId}-${idx}`} className="hover:bg-slate-50/50">
                    <td className="py-2.5 px-3 font-semibold text-slate-800">{f.fornecedorNome}</td>
                    <td className="py-2.5 px-3 font-mono text-slate-600">{f.codigoFornecedor || "—"}</td>
                    <td className="py-2.5 px-3 font-mono text-slate-600">{f.referenciaFornecedor || "—"}</td>
                    <td className="py-2.5 px-3 text-right font-mono font-medium text-slate-800">
                      {canViewCommercialCost ? formatMoney(f.precoCompra) : "Confidencial"}
                    </td>
                    <td className="py-2.5 px-3 text-right font-mono text-slate-600">
                      {f.prazoEntregaDias != null ? `${f.prazoEntregaDias} dias` : "—"}
                    </td>
                    <td className="py-2.5 px-3 text-center">
                      {f.principal ? (
                        <Badge className="bg-emerald-50 text-emerald-700 border-emerald-200 text-[10px] py-0 px-1.5">
                          Sim
                        </Badge>
                      ) : (
                        <span className="text-slate-400">—</span>
                      )}
                    </td>
                    {canManageSuppliers && (
                      <td className="py-2.5 px-3 text-right">
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={() => setSupplierToDelete({ id: f.id!, name: f.fornecedorNome })}
                          className="h-7 w-7 text-slate-400 hover:text-destructive"
                          title="Desvincular fornecedor"
                          type="button"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    ),

    // ABA 5: MÍDIA & AUDITORIA
    midia: (
      <div className="space-y-6">
        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="pb-3 border-b border-slate-100 mb-4">
            <h3 className="text-sm font-bold text-slate-800 tracking-tight">Fotos & Arquivos Técnicos</h3>
            <p className="text-xs text-slate-400">Anexos de especificações, manuais e fotos de catálogo.</p>
          </div>
          <RegistryAttachmentsPanel attachments={record?.attachments ?? []} />
        </div>

        <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
          <div className="pb-3 border-b border-slate-100 mb-4">
            <h3 className="text-sm font-bold text-slate-800 tracking-tight">Trilha de Auditoria & Registro</h3>
            <p className="text-xs text-slate-400">Histórico de edições, versões e movimentações do registro.</p>
          </div>
          <RegistryAuditPanel entries={record?.audit ?? []} />
        </div>
        {record?.data.historicoResumo && (
          <div className="rounded-xl border border-slate-200/80 bg-white p-5 shadow-sm">
            <RegistryNotesPanel value={record.data.historicoResumo} />
          </div>
        )}
      </div>
    )
  };

  return (
    <SecondScreenLayout
      title="Produtos"
      description="Visualização operacional consolidada e gestão de catálogo."
      backHref="/cadastros/produtos"
      onBack={() => {
        if (isEditing) {
          handleCancelEditing("/cadastros/produtos");
        } else {
          router.push("/cadastros/produtos");
        }
      }}
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/produtos" },
        { label: "Produtos" },
        { label: "Detalhes" }
      ]}
      secondaryActions={
        record ? (
          <div className="flex items-center gap-2">
            {/* Botão Editar Cadastro (Habilita a edição de todos os campos e grids) */}
            {canEditProduct && !isEditing && (
              <Button
                variant="outline"
                size="sm"
                onClick={handleStartEditing}
                className="h-10 gap-1.5 text-xs font-semibold bg-white hover:bg-slate-50 text-slate-800 border-slate-300 hover:border-slate-400 shadow-sm transition-all"
                type="button"
              >
                <Pencil className="h-3.5 w-3.5 text-primary" />
                Editar
              </Button>
            )}

            {/* Botão Cancelar / Descartar Alterações (visível quando em modo de edição) */}
            {canEditProduct && isEditing && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => handleCancelEditing()}
                disabled={isSavingGeneral}
                className="h-10 gap-1.5 text-xs font-semibold bg-slate-50 hover:bg-slate-100 text-slate-700 border-slate-200 hover:border-slate-300 shadow-sm transition-all"
                type="button"
              >
                <X className="h-3.5 w-3.5 text-slate-500" />
                Descartar
              </Button>
            )}

            {/* Botão Salvar Alterações */}
            {canEditProduct && (
              <Button
                variant="default"
                size="sm"
                onClick={() => handleSaveGeneral()}
                disabled={isSavingGeneral || !isEditing}
                className={`h-10 gap-1.5 text-xs font-semibold shadow-sm transition-all ${
                  isEditing && isGeneralDirty
                    ? "bg-primary hover:bg-primary/90 text-primary-foreground animate-pulse"
                    : isEditing
                    ? "bg-primary hover:bg-primary/90 text-primary-foreground"
                    : "bg-slate-100 text-slate-400 border border-slate-200 cursor-not-allowed hover:bg-slate-100"
                }`}
                type="button"
              >
                <Save className="h-3.5 w-3.5" />
                {isSavingGeneral ? "Salvando..." : isGeneralDirty ? "Salvar Alterações *" : isEditing ? "Salvar" : "Salvo"}
              </Button>
            )}

            {/* Botão Inativar / Ativar - Âmbar/Verde */}
            {canEditProduct && (
              <Button
                variant="outline"
                size="sm"
                onClick={handleToggleActive}
                className={`h-10 gap-1.5 text-xs font-semibold shadow-sm transition-all ${
                  record.status === "active"
                    ? "bg-amber-50 hover:bg-amber-100 text-amber-700 border-amber-200 hover:border-amber-300"
                    : "bg-emerald-50 hover:bg-emerald-100 text-emerald-700 border-emerald-200 hover:border-emerald-300"
                }`}
                type="button"
              >
                <Power className="h-3.5 w-3.5" />
                {record.status === "active" ? "Inativar" : "Ativar"}
              </Button>
            )}

            {/* Botão Excluir Produtos - Vermelho/Rose Destrutivo */}
            {canDeleteProduct && (
              <Button
                variant="outline"
                size="sm"
                onClick={() => setShowDeleteConfirm(true)}
                className="h-10 gap-1.5 text-xs font-semibold bg-rose-50 hover:bg-rose-100 text-rose-700 border-rose-200 hover:border-rose-300 shadow-sm transition-all"
                type="button"
              >
                <Trash2 className="h-3.5 w-3.5 text-rose-600" />
                Excluir
              </Button>
            )}

            {/* Botão Novo Produto - Verde/Esmeralda */}
            {canCreateProduct && (
              <Button
                variant="default"
                size="sm"
                onClick={() => router.push("/cadastros/produtos/novo")}
                className="h-10 gap-1.5 text-xs font-semibold bg-emerald-600 hover:bg-emerald-700 text-white shadow-sm transition-all"
                type="button"
              >
                <Plus className="h-3.5 w-3.5" />
                Novo Produto
              </Button>
            )}
          </div>
        ) : null
      }
    >
      {/* ========================================================
          CARD DE INFORMAÇÃO DO PRODUTO (SENIOR OPERATIONAL CARD)
          Posicionado diretamente acima da grid de abas (Visão Geral, etc.)
          Puxa: Foto/Avatar, Nome, Referência, Código de Barras, SKU, Badges e Botões de Ação
          ======================================================== */}
      {record ? (
        <div className="rounded-2xl border border-slate-200/90 bg-white p-5 lg:p-6 shadow-sm mb-6 transition-all hover:shadow-md">
          <div className="flex flex-col md:flex-row items-stretch gap-6">
            
            {/* Bloco Esquerda: Foto / Thumbnail ampliada em destaque ocupando a proporção de destaque */}
            <div className="relative shrink-0 w-36 h-36 sm:w-44 sm:h-44 md:w-48 md:h-48 rounded-2xl border border-slate-200 bg-gradient-to-br from-slate-50 to-slate-100/90 p-2.5 flex items-center justify-center overflow-hidden shadow-inner group self-start md:self-stretch">
              {primaryImage ? (
                // eslint-disable-next-line @next/next/no-img-element
                <img
                  src={primaryImage}
                  alt={cleanDisplayString(record.data.nome, "Produto")}
                  className="w-full h-full object-contain rounded-xl transition-transform duration-300 group-hover:scale-105"
                />
              ) : (
                <div className="flex flex-col items-center justify-center text-slate-400 gap-1.5">
                  <ImageIcon className="h-14 w-14 text-slate-300 stroke-[1.5]" />
                  <span className="text-[11px] font-bold tracking-wider uppercase text-slate-400">Sem Foto</span>
                </div>
              )}
            </div>

            {/* Bloco Direita: Informações Textuais + Metadados + Auditoria integrados lateralmente */}
            <div className="min-w-0 flex-1 flex flex-col justify-between">
                {/* Linha 1: Nome do Produto à esquerda + Código do Produto no canto superior direito */}
                <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-3">
                  <h1 className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-slate-900 break-words leading-snug flex-1" title={cleanDisplayString(record.data.nome, "Produto")}>
                    {cleanDisplayString(record.data.nome, "Produto")}
                  </h1>

                  <div className="shrink-0 flex items-center gap-1.5 self-start">
                    <span className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-slate-400">CÓD:</span>
                    <span className="text-lg sm:text-xl lg:text-2xl font-bold tracking-tight text-indigo-700">
                      {cleanDisplayString(record.data.sku, "—")}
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
                      {cleanDisplayString(generalForm.reference || productReference, "Não informada")}
                    </strong>
                  </div>

                  {/* Código de Barras / GTIN */}
                  <div className="flex items-center gap-1.5 bg-slate-50 border border-slate-200/70 rounded-md px-2.5 py-1">
                    <Barcode className="h-3.5 w-3.5 text-slate-400" />
                    <span className="text-[11px] font-medium text-slate-500">Código de Barras:</span>
                    <strong className="font-mono text-slate-800 font-semibold">
                      {cleanDisplayString(primaryGtin, "Nenhum")}
                    </strong>
                  </div>

                  {/* Marca / Modelo */}
                  {(record.data.brandLookup?.name || record.data.marca || record.data.modelo) && (
                    <div className="text-slate-500 text-[11px] hidden sm:flex items-center gap-1.5 bg-slate-50 border border-slate-200/70 rounded-md px-2.5 py-1">
                      <span className="text-[11px] font-medium text-slate-500">Marca/Modelo:</span>
                      <span className="font-semibold text-slate-800">
                        {cleanDisplayString(record.data.brandLookup?.name || record.data.marca, "")}
                        {record.data.modelo ? ` / ${cleanDisplayString(record.data.modelo, "")}` : ""}
                      </span>
                    </div>
                  )}
                </div>

                {/* Linha 3: Badges de Status & Categoria (Sem duplicação de Tipo e Categoria) */}
                <div className="mt-3 flex flex-wrap items-center gap-2">
                  <Badge
                    className={
                      record.status === "active"
                        ? "bg-emerald-50 text-emerald-700 border-emerald-200 font-medium"
                        : "bg-slate-100 text-slate-600 border-slate-200 font-medium"
                    }
                  >
                    {record.status === "active" ? "Ativo" : "Inativo"}
                  </Badge>

                  <Badge variant="outline" className="text-slate-700 border-slate-200 bg-slate-50 text-xs">
                    {getProductTypeLabel(record.data.tipo, record.data.categoriaOptica)}
                  </Badge>

                  {record.data.categoria && 
                   record.data.categoria.trim().toLowerCase() !== getProductTypeLabel(record.data.tipo, record.data.categoriaOptica).toLowerCase() && (
                    <Badge variant="outline" className="text-slate-700 border-slate-200 bg-slate-50 text-xs">
                      {cleanDisplayString(record.data.categoria, "")}
                    </Badge>
                  )}

                  {stockSummary.totalAvailable <= 0 ? (
                    <Badge className="bg-rose-50 text-rose-700 border-rose-200 text-xs">
                      Sem Estoque
                    </Badge>
                  ) : (
                    <Badge className="bg-blue-50 text-blue-700 border-blue-200 text-xs">
                      Estoque: {stockSummary.totalAvailable} un.
                    </Badge>
                  )}
                </div>
              </div>

              {/* Linha Inferior do Card: Criado/Atualizado no canto esquerdo, Filial limpa */}
              <div className="mt-4 pt-3 border-t border-slate-100 flex flex-col sm:flex-row sm:items-center justify-between gap-3 text-xs text-slate-500">
                {/* Lado Esquerdo: Datas de Criação e Atualização */}
                <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-slate-500">
                  <span className="inline-flex items-center gap-1.5">
                    <Calendar className="h-3.5 w-3.5 text-slate-400" />
                    Criado em: <strong className="font-semibold text-slate-700">{record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}</strong>
                  </span>
                  <span className="inline-flex items-center gap-1.5">
                    <Calendar className="h-3.5 w-3.5 text-slate-400" />
                    Atualizado em: <strong className="font-semibold text-slate-700">{record.updatedAt ? new Date(record.updatedAt).toLocaleDateString("pt-BR") : "—"}</strong>
                  </span>
                </div>

                {/* Lado Direito: Filial limpa (sem v1 e sem ID) */}
                <div className="flex items-center sm:justify-end">
                  <span className="inline-flex items-center gap-1.5 text-slate-600 font-medium">
                    <MapPin className="h-3.5 w-3.5 text-slate-400" />
                    Filial: <strong className="font-semibold text-slate-800">{record.branchName ?? "Matriz"}</strong>
                  </span>
                </div>
              </div>
            </div>
          </div>
      ) : loading ? (
        <div className="rounded-2xl border border-slate-200/90 bg-white p-5 lg:p-6 shadow-sm mb-6 animate-pulse">
          <div className="flex flex-col lg:flex-row items-start lg:items-center justify-between gap-6">
            <div className="flex items-center gap-4 flex-1">
              <div className="w-20 h-20 sm:w-24 sm:h-24 rounded-xl bg-slate-200" />
              <div className="space-y-2 flex-1">
                <div className="h-6 w-2/5 bg-slate-200 rounded" />
                <div className="h-4 w-3/5 bg-slate-100 rounded" />
                <div className="h-4 w-1/4 bg-slate-100 rounded" />
              </div>
            </div>
            <div className="flex items-center gap-2">
              <div className="h-9 w-24 bg-slate-200 rounded-lg" />
              <div className="h-9 w-24 bg-slate-200 rounded-lg" />
            </div>
          </div>
        </div>
      ) : null}

      {/* TABS DE CONTEÚDO */}
      <SecondScreenTabs items={produtosTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />

      {/* ========================================================
          DRAWERS DE EDIÇÃO SECCIONAL CONTEXTUAL
          ======================================================== */}



      {/* 2. DRAWER: EDITAR ESPECIFICAÇÃO ÓPTICA (Armação ou Lente) */}
      <SectionEditDrawer
        open={drawerOpticalOpen}
        onOpenChange={setDrawerOpticalOpen}
        title={record?.data.categoriaOptica === "lente" ? "Editar Especificação de Lente" : "Editar Especificação de Armação"}
        description="Ajuste as medidas ISO Boxing e atributos técnicos canônicos."
        isSaving={isSavingOptical}
        onSave={handleSaveOptical}
        widthClassName="sm:max-w-xl"
      >
        <div className="space-y-4 p-4 text-xs">
          {record?.data.categoriaOptica === "lente" ? (
            // Lente Oftálmica
            <>
              <div>
                <Label className="text-xs font-semibold">Fabricante de Lentes</Label>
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
                <Label className="text-xs font-semibold">Linha de Lente</Label>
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

              <div>
                <Label className="text-xs font-semibold">Design da Lente</Label>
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
                <Label className="text-xs font-semibold">Material da Lente</Label>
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
                <Label className="text-xs font-semibold">Índice de Refração Canônico</Label>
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
                      return list.map((idx) => ({
                        id: idx.id,
                        label: `${idx.value.toFixed(2)} (${idx.label})`,
                        isActive: idx.isActive
                      }));
                    }}
                    onChange={(id, item) => {
                      setLensForm((p) => ({ ...p, refractiveIndexId: id, refractiveIndexLabel: item?.label || "" }));
                    }}
                    placeholder="Índice de refração..."
                  />
                </div>
              </div>

              {/* MultiCombobox N:N de Tratamentos */}
              <div>
                <Label className="text-xs font-semibold">Tratamentos Vinculados (N:N)</Label>
                <div className="mt-1">
                  <MasterDataMultiCombobox
                    value={lensForm.treatmentIds}
                    initialItems={record?.data.opticoLente?.treatments?.map((t) => ({
                      id: t.id,
                      label: t.name,
                      isActive: t.isActive
                    }))}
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
            </>
          ) : (
            // Armação
            <>
              <div className="rounded-lg border border-slate-100 bg-slate-50/60 p-3 mb-2">
                <span className="text-[11px] font-bold uppercase tracking-wider text-slate-500 block mb-2">
                  Medidas ISO Boxing (mm)
                </span>
                <div className="grid grid-cols-3 gap-2">
                  <div>
                    <Label className="text-[11px]">Aro (A)</Label>
                    <Input
                      value={frameForm.frontal}
                      onChange={(e) => setFrameForm((p) => ({ ...p, frontal: e.target.value }))}
                      placeholder="Ex: 55"
                      className="mt-0.5 h-8 font-mono text-xs"
                    />
                  </div>
                  <div>
                    <Label className="text-[11px]">Altura (B)</Label>
                    <Input
                      value={frameForm.medidaB}
                      onChange={(e) => setFrameForm((p) => ({ ...p, medidaB: e.target.value }))}
                      placeholder="Ex: 38"
                      className="mt-0.5 h-8 font-mono text-xs"
                    />
                  </div>
                  <div>
                    <Label className="text-[11px]">Ponte (DBL)</Label>
                    <Input
                      value={frameForm.ponte}
                      onChange={(e) => setFrameForm((p) => ({ ...p, ponte: e.target.value }))}
                      placeholder="Ex: 17"
                      className="mt-0.5 h-8 font-mono text-xs"
                    />
                  </div>
                  <div>
                    <Label className="text-[11px]">Diagonal (ED)</Label>
                    <Input
                      value={frameForm.ed}
                      onChange={(e) => setFrameForm((p) => ({ ...p, ed: e.target.value }))}
                      placeholder="Ex: 58"
                      className="mt-0.5 h-8 font-mono text-xs"
                    />
                  </div>
                  <div>
                    <Label className="text-[11px]">Haste</Label>
                    <Input
                      value={frameForm.haste}
                      onChange={(e) => setFrameForm((p) => ({ ...p, haste: e.target.value }))}
                      placeholder="Ex: 140"
                      className="mt-0.5 h-8 font-mono text-xs"
                    />
                  </div>
                </div>
              </div>

              {/* Materiais N:N */}
              <div>
                <Label className="text-xs font-semibold">Materiais da Armação (N:N)</Label>
                <div className="mt-1">
                  <MasterDataMultiCombobox
                    value={frameForm.materialIds}
                    initialItems={record?.data.opticoArmacao?.materials?.map((m) => ({
                      id: m.id,
                      label: m.name,
                      isActive: m.isActive
                    }))}
                    loadOptions={async (query) => {
                      const list = await masterDataApi.lookups.frameMaterials({ q: query, activeOnly: true });
                      return list.map((m) => ({ id: m.id, label: m.name, code: m.code, isActive: m.isActive }));
                    }}
                    onChange={(ids) => {
                      setFrameForm((p) => ({ ...p, materialIds: ids }));
                    }}
                    quickCreateEntity="frameMaterial"
                    canQuickCreate={canManageCategories}
                    placeholder="Adicionar material..."
                  />
                </div>
              </div>

              {/* Cor Principal */}
              <div>
                <Label className="text-xs font-semibold">Cor Principal</Label>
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
                    placeholder="Selecione a cor..."
                  />
                </div>
              </div>

              {/* Formato */}
              <div>
                <Label className="text-xs font-semibold">Formato</Label>
                <div className="mt-1">
                  <MasterDataCombobox
                    value={frameForm.shapeId}
                    selectedItemFallback={
                      frameForm.shapeId
                        ? { id: frameForm.shapeId, label: frameForm.shapeName, isActive: true }
                        : null
                    }
                    loadOptions={async (query) => {
                      const list = await masterDataApi.lookups.shapes({ q: query, activeOnly: true });
                      return list.map((s) => ({ id: s.id, label: s.name, code: s.code, isActive: s.isActive }));
                    }}
                    onChange={(id, item) => {
                      setFrameForm((p) => ({ ...p, shapeId: id, shapeName: item?.label || "" }));
                    }}
                    quickCreateEntity="shape"
                    canQuickCreate={canManageCategories}
                    placeholder="Formato da armação..."
                  />
                </div>
              </div>

              {/* Montagem */}
              <div>
                <Label className="text-xs font-semibold">Tipo de Montagem</Label>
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
                    placeholder="Tipo de montagem..."
                  />
                </div>
              </div>

              {/* Gênero */}
              <div>
                <Label className="text-xs font-semibold">Gênero</Label>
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
                    placeholder="Gênero comercial..."
                  />
                </div>
              </div>

              {/* Códigos de Fabricante */}
              <div className="grid grid-cols-2 gap-3 pt-1">
                <div>
                  <Label className="text-xs font-semibold">Ref. Fabricante</Label>
                  <Input
                    value={frameForm.manufacturerCode}
                    onChange={(e) => setFrameForm((p) => ({ ...p, manufacturerCode: e.target.value }))}
                    placeholder="Ex: RB3300 001/55"
                    className="mt-1 h-9 font-mono"
                  />
                </div>
                <div>
                  <Label className="text-xs font-semibold">Código Interno</Label>
                  <Input
                    value={frameForm.internalCode}
                    onChange={(e) => setFrameForm((p) => ({ ...p, internalCode: e.target.value }))}
                    placeholder="Ex: ARM-01"
                    className="mt-1 h-9 font-mono"
                  />
                </div>
              </div>
            </>
          )}
        </div>
      </SectionEditDrawer>

      {/* 3. DRAWER: EDITAR COMERCIAL */}
      <SectionEditDrawer
        open={drawerCommercialOpen}
        onOpenChange={setDrawerCommercialOpen}
        title="Editar Precificação Comercial"
        description="Ajuste o preço de venda e o custo cadastral base."
        isSaving={isSavingCommercial}
        onSave={handleSaveCommercial}
        widthClassName="sm:max-w-md"
      >
        <div className="space-y-4 p-4 text-xs">
          <div>
            <Label className="text-xs font-semibold">Preço de Venda (R$) *</Label>
            <Input
              value={commercialForm.price}
              onChange={(e) => setCommercialForm((p) => ({ ...p, price: e.target.value }))}
              placeholder="0,00"
              className="mt-1 h-9 font-mono"
            />
          </div>

          {canViewCommercialCost && (
            <div>
              <Label className="text-xs font-semibold">Custo Cadastral Base (R$)</Label>
              <Input
                value={commercialForm.cost}
                onChange={(e) => setCommercialForm((p) => ({ ...p, cost: e.target.value }))}
                placeholder="Deixe em branco se não informado"
                className="mt-1 h-9 font-mono"
              />
              <span className="text-[11px] text-slate-400 mt-1 block">
                Se deixado em branco, o custo permanecerá como Não informado (sem distorcer margem).
              </span>
            </div>
          )}
        </div>
      </SectionEditDrawer>

      {/* 4. DRAWER: EDITAR FISCAL */}
      <SectionEditDrawer
        open={drawerFiscalOpen}
        onOpenChange={setDrawerFiscalOpen}
        title="Editar Perfil Fiscal"
        description="Altere NCM, CEST, CFOP e Origem tributária."
        isSaving={isSavingFiscal}
        onSave={handleSaveFiscal}
        widthClassName="sm:max-w-md"
      >
        <div className="space-y-4 p-4 text-xs">
          <div>
            <Label className="text-xs font-semibold">NCM *</Label>
            <Input
              value={fiscalForm.ncm}
              onChange={(e) => setFiscalForm((p) => ({ ...p, ncm: e.target.value }))}
              placeholder="Ex: 9003.11.00"
              className="mt-1 h-9 font-mono"
            />
          </div>

          <div>
            <Label className="text-xs font-semibold">CEST</Label>
            <Input
              value={fiscalForm.cest}
              onChange={(e) => setFiscalForm((p) => ({ ...p, cest: e.target.value }))}
              placeholder="Ex: 10.001.00"
              className="mt-1 h-9 font-mono"
            />
          </div>

          <div>
            <Label className="text-xs font-semibold">CFOP Saída Interna</Label>
            <Input
              value={fiscalForm.cfopSaidaInterna}
              onChange={(e) => setFiscalForm((p) => ({ ...p, cfopSaidaInterna: e.target.value }))}
              placeholder="5.102"
              className="mt-1 h-9 font-mono"
            />
          </div>

          <div>
            <Label className="text-xs font-semibold">Origem da Mercadoria</Label>
            <Select
              value={String(fiscalForm.originCode)}
              onValueChange={(v) => setFiscalForm((p) => ({ ...p, originCode: parseInt(v, 10) }))}
            >
              <SelectTrigger className="mt-1 h-9">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="0">0 — Nacional</SelectItem>
                <SelectItem value="1">1 — Estrangeira (Importação direta)</SelectItem>
                <SelectItem value="2">2 — Estrangeira (Adquirida no mercado interno)</SelectItem>
              </SelectContent>
            </Select>
          </div>

          <div>
            <Label className="text-xs font-semibold">Unidade Tributável</Label>
            <Input
              value={fiscalForm.taxUnit}
              onChange={(e) => setFiscalForm((p) => ({ ...p, taxUnit: e.target.value }))}
              placeholder="UN"
              className="mt-1 h-9 font-mono"
            />
          </div>
        </div>
      </SectionEditDrawer>

      {/* 5. DIALOG: ADICIONAR CÓDIGO DE BARRAS GS1 */}
      <Dialog open={drawerBarcodeOpen} onOpenChange={setDrawerBarcodeOpen}>
        <DialogContent className="max-w-md">
          <form onSubmit={handleAddBarcode}>
            <DialogHeader>
              <DialogTitle className="text-sm font-semibold">Adicionar Código de Barras</DialogTitle>
              <DialogDescription className="text-xs text-muted-foreground pt-1.5">
                Cadastre um código EAN/GTIN válido ou identificador interno para o produto.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3 py-4 text-xs">
              <div>
                <Label className="text-xs font-semibold">Código de Barras *</Label>
                <Input
                  value={newBarcode.barcode}
                  onChange={(e) => setNewBarcode((p) => ({ ...p, barcode: e.target.value }))}
                  placeholder="Ex: 8056262563533"
                  className="mt-1 h-9 font-mono"
                  required
                />
              </div>

              <div>
                <Label className="text-xs font-semibold">Tipo do Código</Label>
                <Select
                  value={newBarcode.type}
                  onValueChange={(v) => setNewBarcode((p) => ({ ...p, type: v }))}
                >
                  <SelectTrigger className="mt-1 h-9">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="ean13">EAN-13 / GTIN-13</SelectItem>
                    <SelectItem value="ean8">EAN-8</SelectItem>
                    <SelectItem value="upca">UPC-A</SelectItem>
                    <SelectItem value="internal">Código Interno</SelectItem>
                  </SelectContent>
                </Select>
              </div>

              <div className="flex items-center gap-2 pt-1">
                <input
                  type="checkbox"
                  id="barcodeIsPrimary"
                  checked={newBarcode.isPrimary}
                  onChange={(e) => setNewBarcode((p) => ({ ...p, isPrimary: e.target.checked }))}
                  className="rounded border-slate-300 text-primary"
                />
                <Label htmlFor="barcodeIsPrimary" className="text-xs cursor-pointer">
                  Definir como código principal para busca rápida e etiquetas
                </Label>
              </div>
            </div>

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setDrawerBarcodeOpen(false)}
                className="h-8 text-xs"
              >
                Cancelar
              </Button>
              <Button type="submit" size="sm" disabled={isAddingBarcode} className="h-8 text-xs">
                {isAddingBarcode ? "Salvando..." : "Salvar Código"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* MODAL DE CONFLITO OCC (HTTP 409) */}
      <ConcurrencyConflictDialog
        open={showConflictDialog}
        onOpenChange={setShowConflictDialog}
        onReload={loadProduct}
        message={conflictMessage}
        isReloading={isReloading}
      />

      {/* MODAL DE INCOMPATIBILIDADE DE MARCA -> MODELO */}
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
        onCancel={() => {
          setParentWarning((p) => ({ ...p, open: false }));
        }}
      />

      {/* MODAL OFICIAL DE AJUSTE DE ESTOQUE V2 */}
      {record && (
        <StockAdjustmentDialog
          open={showAdjustmentDialog}
          onOpenChange={setShowAdjustmentDialog}
          productId={record.id}
          productName={record.data.nome}
          sku={record.data.sku}
          branches={branches}
          onSuccess={async () => {
            await loadProduct();
            setKardexRefreshKey((k) => k + 1);
          }}
        />
      )}

      {/* MODAL OFICIAL DE ADICIONAR FORNECEDOR */}
      {record && (
        <AddProductSupplierDialog
          open={showAddSupplierDialog}
          onOpenChange={setShowAddSupplierDialog}
          productId={record.id}
          productName={record.data.nome}
          canViewCost={canViewCommercialCost}
          onSuccess={async () => {
            await loadProduct();
          }}
        />
      )}

      {/* MODAL DE CONFIRMAÇÃO DE DESVINCULAÇÃO DE FORNECEDOR */}
      <Dialog
        open={Boolean(supplierToDelete)}
        onOpenChange={(open) => {
          if (!open && !isDeletingSupplier) setSupplierToDelete(null);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-sm font-semibold text-destructive">Desvincular Fornecedor</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1.5 leading-relaxed">
              Deseja remover o vínculo com o fornecedor <strong className="text-foreground">{supplierToDelete?.name}</strong>?
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              size="sm"
              disabled={isDeletingSupplier}
              onClick={() => setSupplierToDelete(null)}
              type="button"
              className="h-8 text-xs"
            >
              Cancelar
            </Button>
            <Button
              variant="destructive"
              size="sm"
              disabled={isDeletingSupplier}
              onClick={handleDeleteSupplier}
              type="button"
              className="h-8 text-xs"
            >
              {isDeletingSupplier ? "Removendo..." : "Sim, desvincular"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* MODAL DE CONFIRMAÇÃO DE EXCLUSÃO DO PRODUTO */}
      <Dialog
        open={showDeleteConfirm}
        onOpenChange={(open) => {
          if (!open && !isDeleting) setShowDeleteConfirm(false);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-sm font-semibold text-destructive">Excluir Produto</DialogTitle>
            <DialogDescription className="text-xs text-muted-foreground pt-1.5 leading-relaxed">
              Tem certeza de que deseja excluir o produto <strong className="text-foreground">{record?.data?.nome}</strong>? Esta ação removerá o produto do catálogo ativo.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              size="sm"
              disabled={isDeleting}
              onClick={() => setShowDeleteConfirm(false)}
              className="h-8 text-xs"
            >
              Cancelar
            </Button>
            <Button
              variant="destructive"
              size="sm"
              disabled={isDeleting}
              onClick={async () => {
                if (!record || isDeleting) return;
                setIsDeleting(true);
                try {
                  await adapter.remove(record.id);
                  toast.success("Produto excluído com sucesso");
                  router.push("/cadastros/produtos");
                } catch (err: any) {
                  toast.error("Falha ao excluir produto", {
                    description: err?.message ?? "Você não possui permissão ou ocorreu um erro."
                  });
                  setIsDeleting(false);
                  setShowDeleteConfirm(false);
                }
              }}
              className="h-8 text-xs"
            >
              {isDeleting ? "Excluindo..." : "Sim, excluir produto"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* MODAL DE CONFIRMAÇÃO DE ALTERAÇÕES PENDENTES (FORMATO RETANGULAR / ANTES > DEPOIS) */}
      <Dialog
        open={showDiscardDialog}
        onOpenChange={(open) => {
          if (!open) setShowDiscardDialog(false);
        }}
      >
        <DialogContent className="max-w-2xl sm:max-w-3xl w-full p-0 overflow-hidden border border-slate-200/90 shadow-2xl rounded-2xl bg-white">
          {/* Header limpo e harmonioso */}
          <div className="bg-slate-50/70 px-7 py-5 border-b border-slate-100 flex items-center justify-between gap-4">
            <div className="flex items-center gap-3.5">
              <div className="h-10 w-10 rounded-xl bg-amber-500/10 border border-amber-500/20 flex items-center justify-center shrink-0 text-amber-600 shadow-2xs">
                <AlertCircle className="h-5 w-5" />
              </div>
              <div>
                <DialogTitle className="text-base font-bold tracking-tight text-slate-900">
                  {modifiedFields.length > 0 ? "Alterações não salvas detectadas" : "Deseja sair do modo de edição?"}
                </DialogTitle>
                <DialogDescription className="text-xs text-slate-500 mt-0.5">
                  {modifiedFields.length > 0
                    ? "Existem alterações pendentes. Deseja salvá-las ou descartar e sair?"
                    : "Nenhum campo foi alterado. Deseja sair do modo de edição?"}
                </DialogDescription>
              </div>
            </div>
            {modifiedFields.length > 0 && (
              <Badge variant="outline" className="hidden sm:inline-flex bg-amber-50 text-amber-700 border-amber-200 text-xs px-2.5 py-1 font-semibold shrink-0">
                {modifiedFields.length} {modifiedFields.length === 1 ? "alteração" : "alterações"}
              </Badge>
            )}
          </div>

          <div className="px-7 py-5 space-y-5">
            {/* Lista limpa e elegante: Antes > Depois */}
            {modifiedFields.length > 0 && (
              <div className="space-y-2">
                <div className="grid grid-cols-12 gap-4 px-4 py-2 text-[11px] font-bold uppercase tracking-wider text-slate-400 border-b border-slate-100">
                  <span className="col-span-3">Campo</span>
                  <span className="col-span-4 sm:col-span-4 text-rose-700/80">Antes</span>
                  <span className="col-span-5 sm:col-span-5 text-emerald-700/80">Depois</span>
                </div>

                <div className="max-h-72 overflow-y-auto divide-y divide-slate-100 rounded-xl border border-slate-100 bg-slate-50/40">
                  {modifiedFields.map((diff, index) => (
                    <div
                      key={`${diff.field}-${index}`}
                      className="grid grid-cols-12 gap-4 items-start px-4 py-3 text-xs hover:bg-white transition-colors"
                    >
                      <span className="col-span-3 font-semibold text-slate-700 pt-0.5 leading-snug">
                        {diff.field}
                      </span>
                      <div className="col-span-4 sm:col-span-4">
                        <div className="p-2 rounded-lg bg-rose-50/90 border border-rose-200/90 text-rose-800 font-mono text-[11.5px] leading-relaxed line-through break-words whitespace-normal selection:bg-rose-200">
                          {diff.oldVal}
                        </div>
                      </div>
                      <div className="col-span-5 sm:col-span-5">
                        <div className="p-2 rounded-lg bg-emerald-50/90 border border-emerald-200/90 text-emerald-800 font-mono text-[11.5px] font-semibold leading-relaxed break-words whitespace-normal selection:bg-emerald-200">
                          {diff.newVal}
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {/* Rodapé retangular espaçado com botões bem alinhados */}
            <div className="pt-2 flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-slate-100">
              <Button
                variant="ghost"
                size="sm"
                onClick={() => setShowDiscardDialog(false)}
                className="w-full sm:w-auto h-9 text-xs font-medium text-slate-600 hover:text-slate-900 hover:bg-slate-100 rounded-lg px-4"
              >
                Continuar editando
              </Button>

              <div className="w-full sm:w-auto flex items-center justify-end gap-2.5">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={handleConfirmDiscard}
                  className="flex-1 sm:flex-none h-9 text-xs font-semibold text-rose-600 hover:text-rose-700 bg-white hover:bg-rose-50 border-rose-200 hover:border-rose-300 rounded-lg px-4 transition-all"
                >
                  Sair sem salvar
                </Button>
                {modifiedFields.length > 0 && (
                  <Button
                    variant="default"
                    size="sm"
                    onClick={() => handleSaveGeneral()}
                    disabled={isSavingGeneral}
                    className="flex-1 sm:flex-none h-9 text-xs font-semibold gap-1.5 bg-primary hover:bg-primary/90 text-primary-foreground shadow-sm rounded-lg px-4 transition-all"
                  >
                    <Save className="h-3.5 w-3.5" />
                    {isSavingGeneral ? "Salvando..." : "Salvar alterações"}
                  </Button>
                )}
              </div>
            </div>
          </div>
        </DialogContent>
      </Dialog>
      {/* MODAL DE BUSCA AVANÇADA DE NCM (PADRÃO ÓPTICA / B15) */}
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

          <DialogFooter>
            <Button variant="outline" size="sm" onClick={() => setShowNcmModal(false)} className="text-xs">
              Fechar
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </SecondScreenLayout>
  );
}
