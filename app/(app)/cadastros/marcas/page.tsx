"use client";

import React, { useState, useEffect, useMemo } from "react";
import {
  masterDataApi,
  ProductBrandAdminDto,
  ProductModelAdminDto,
  CreateProductBrandRequest,
  UpdateProductBrandRequest,
  CreateProductModelRequest,
  UpdateProductModelRequest
} from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Label } from "@/components/ui/label";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { MasterDataEditDrawer } from "@/components/master-data/MasterDataEditDrawer";
import { DeleteOrInactivateModal } from "@/components/master-data/DeleteOrInactivateModal";
import { ConcurrencyConflictDialog } from "@/components/registry/ConcurrencyConflictDialog";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";
import { toast } from "sonner";
import {
  Tag,
  Plus,
  Edit2,
  PowerOff,
  CheckCircle2,
  Search,
  RefreshCw,
  Box,
  Glasses,
  ChevronRight,
  Loader2,
  Building2,
  Mail,
  Phone,
  User,
  Percent,
  ShieldCheck,
  FileText,
  Truck
} from "lucide-react";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue
} from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { cn } from "@/lib/utils";

export default function MarcasModelosPage() {
  const { can } = usePermissions();
  const canManage = can("products.categories.manage");

  // Brands State
  const [brands, setBrands] = useState<ProductBrandAdminDto[]>([]);
  const [brandsLoading, setBrandsLoading] = useState(true);
  const [selectedBrand, setSelectedBrand] = useState<ProductBrandAdminDto | null>(null);
  const [brandSearch, setBrandSearch] = useState("");
  const [brandActiveOnly, setBrandActiveOnly] = useState<boolean | undefined>(undefined);

  // Models State
  const [models, setModels] = useState<ProductModelAdminDto[]>([]);
  const [modelsLoading, setModelsLoading] = useState(false);
  const [modelSearch, setModelSearch] = useState("");
  const [modelActiveOnly, setModelActiveOnly] = useState<boolean | undefined>(undefined);

  // Drawer Create / Edit Brand
  const [brandDrawerOpen, setBrandDrawerOpen] = useState(false);
  const [editingBrand, setEditingBrand] = useState<ProductBrandAdminDto | null>(null);
  const [brandName, setBrandName] = useState("");
  const [brandCode, setBrandCode] = useState("");
  const [brandManufacturer, setBrandManufacturer] = useState("");
  const [brandSegment, setBrandSegment] = useState("");
  const [brandDefaultSupplierId, setBrandDefaultSupplierId] = useState<string | null>(null);
  const [brandWarrantyMonths, setBrandWarrantyMonths] = useState<string>("");
  const [brandSuggestedMarkup, setBrandSuggestedMarkup] = useState<string>("");
  const [brandRepName, setBrandRepName] = useState("");
  const [brandRepPhone, setBrandRepPhone] = useState("");
  const [brandRepEmail, setBrandRepEmail] = useState("");
  const [brandNotes, setBrandNotes] = useState("");
  const [brandSuppliers, setBrandSuppliers] = useState<Array<{
    supplierId: string;
    supplierName: string;
    isDefault: boolean;
    isActive: boolean;
    notes?: string | null;
  }>>([]);
  const [availableSuppliers, setAvailableSuppliers] = useState<Array<{ id: string; name: string }>>([]);
  const [loadingAvailableSuppliers, setLoadingAvailableSuppliers] = useState(false);
  const [brandIsActive, setBrandIsActive] = useState(true);
  const [brandSaving, setBrandSaving] = useState(false);
  const [brandTab, setBrandTab] = useState<"geral" | "fornecedores" | "contato">("geral");

  // Carregar lista de fornecedores disponíveis para seleção
  const loadSuppliersList = async () => {
    if (availableSuppliers.length > 0) return;
    setLoadingAvailableSuppliers(true);
    try {
      const res = await fetch("/api/cadastros/fornecedores?pageSize=100");
      if (res.ok) {
        const data = await res.json();
        const list = data.items || data || [];
        setAvailableSuppliers(
          list.map((s: any) => ({
            id: s.id,
            name: s.data?.razaoSocial || s.data?.nomeFantasia || s.nome || s.name || "Fornecedor"
          }))
        );
      }
    } catch {
      // continua sem quebrar
    } finally {
      setLoadingAvailableSuppliers(false);
    }
  };

  // Drawer Create / Edit Model
  const [modelDrawerOpen, setModelDrawerOpen] = useState(false);
  const [editingModel, setEditingModel] = useState<ProductModelAdminDto | null>(null);
  const [modelName, setModelName] = useState("");
  const [modelCode, setModelCode] = useState("");
  const [modelDesc, setModelDesc] = useState("");
  const [modelIsActive, setModelIsActive] = useState(true);
  const [modelSaving, setModelSaving] = useState(false);

  // Delete / Inactivate Modal State
  const [deleteTarget, setDeleteTarget] = useState<{
    type: "brand" | "model";
    id: string;
    name: string;
    usageCount: number;
    version: number;
    brandId?: string;
  } | null>(null);
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [isProcessingDelete, setIsProcessingDelete] = useState(false);

  // OCC Conflict State
  const [conflictOpen, setConflictOpen] = useState(false);
  const [conflictMessage, setConflictMessage] = useState("");

  const loadBrands = async () => {
    setBrandsLoading(true);
    try {
      const res = await masterDataApi.brands.list({
        q: brandSearch.trim() || undefined,
        isActive: brandActiveOnly,
        pageSize: 100
      });
      setBrands(res.items);
      // Preserve or set selected brand
      if (selectedBrand) {
        const refreshed = res.items.find((b) => b.id === selectedBrand.id);
        setSelectedBrand(refreshed || res.items[0] || null);
      } else if (res.items.length > 0) {
        setSelectedBrand(res.items[0]);
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar marcas."));
    } finally {
      setBrandsLoading(false);
    }
  };

  const loadModels = async (brandId: string) => {
    setModelsLoading(true);
    try {
      const res = await masterDataApi.models.list({
        brandId,
        q: modelSearch.trim() || undefined,
        isActive: modelActiveOnly,
        pageSize: 100
      });
      setModels(res.items);
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar modelos."));
    } finally {
      setModelsLoading(false);
    }
  };

  useEffect(() => {
    loadBrands();
  }, [brandSearch, brandActiveOnly]);

  useEffect(() => {
    if (selectedBrand) {
      loadModels(selectedBrand.id);
    } else {
      setModels([]);
    }
  }, [selectedBrand?.id, modelSearch, modelActiveOnly]);

  // Brand Actions
  const handleOpenCreateBrand = () => {
    loadSuppliersList();
    setEditingBrand(null);
    setBrandName("");
    setBrandCode("");
    setBrandManufacturer("");
    setBrandSegment("");
    setBrandDefaultSupplierId(null);
    setBrandWarrantyMonths("");
    setBrandSuggestedMarkup("");
    setBrandRepName("");
    setBrandRepPhone("");
    setBrandRepEmail("");
    setBrandNotes("");
    setBrandSuppliers([]);
    setBrandIsActive(true);
    setBrandTab("geral");
    setBrandDrawerOpen(true);
  };

  const handleOpenEditBrand = (brand: ProductBrandAdminDto, e?: React.MouseEvent) => {
    e?.stopPropagation();
    loadSuppliersList();
    setEditingBrand(brand);
    setBrandName(brand.name);
    setBrandCode(brand.code || "");
    setBrandManufacturer(brand.manufacturerName || "");
    setBrandSegment(brand.segment || "");
    setBrandDefaultSupplierId(brand.defaultSupplierId || null);
    setBrandWarrantyMonths(brand.defaultWarrantyMonths !== undefined && brand.defaultWarrantyMonths !== null ? String(brand.defaultWarrantyMonths) : "");
    setBrandSuggestedMarkup(brand.suggestedMarkupPercent !== undefined && brand.suggestedMarkupPercent !== null ? String(brand.suggestedMarkupPercent) : "");
    setBrandRepName(brand.representativeName || "");
    setBrandRepPhone(brand.representativePhone || "");
    setBrandRepEmail(brand.representativeEmail || "");
    setBrandNotes(brand.notes || "");
    setBrandSuppliers(
      (brand.suppliers || []).map((s) => ({
        supplierId: s.supplierId,
        supplierName: s.supplierName,
        isDefault: s.isDefault,
        isActive: s.isActive,
        notes: s.notes
      }))
    );
    setBrandIsActive(brand.isActive);
    setBrandTab("geral");
    setBrandDrawerOpen(true);
  };

  const handleSaveBrand = async () => {
    if (!brandName.trim()) {
      toast.error("O nome da marca é obrigatório.");
      return;
    }
    setBrandSaving(true);
    try {
      const warrantyNum = brandWarrantyMonths.trim() !== "" ? parseInt(brandWarrantyMonths, 10) : null;
      const markupNum = brandSuggestedMarkup.trim() !== "" ? parseFloat(brandSuggestedMarkup.replace(",", ".")) : null;

      const payloadSuppliers = brandSuppliers.map((s) => ({
        supplierId: s.supplierId,
        isDefault: s.isDefault || brandDefaultSupplierId === s.supplierId,
        isActive: s.isActive,
        notes: s.notes || null
      }));

      if (editingBrand) {
        await masterDataApi.brands.update(editingBrand.id, {
          name: brandName.trim(),
          code: brandCode.trim() || null,
          manufacturerName: brandManufacturer.trim() || null,
          segment: brandSegment.trim() || null,
          defaultSupplierId: brandDefaultSupplierId,
          defaultWarrantyMonths: isNaN(warrantyNum as any) ? null : warrantyNum,
          suggestedMarkupPercent: isNaN(markupNum as any) ? null : markupNum,
          representativeName: brandRepName.trim() || null,
          representativePhone: brandRepPhone.trim() || null,
          representativeEmail: brandRepEmail.trim() || null,
          notes: brandNotes.trim() || null,
          isActive: brandIsActive,
          version: editingBrand.version,
          suppliers: payloadSuppliers
        });
        toast.success("Marca atualizada com sucesso.");
      } else {
        await masterDataApi.brands.create({
          name: brandName.trim(),
          code: brandCode.trim() || null,
          manufacturerName: brandManufacturer.trim() || null,
          segment: brandSegment.trim() || null,
          defaultSupplierId: brandDefaultSupplierId,
          defaultWarrantyMonths: isNaN(warrantyNum as any) ? null : warrantyNum,
          suggestedMarkupPercent: isNaN(markupNum as any) ? null : markupNum,
          representativeName: brandRepName.trim() || null,
          representativePhone: brandRepPhone.trim() || null,
          representativeEmail: brandRepEmail.trim() || null,
          notes: brandNotes.trim() || null,
          suppliers: payloadSuppliers
        });
        toast.success("Marca criada com sucesso.");
      }
      setBrandDrawerOpen(false);
      await loadBrands();
    } catch (err: any) {
      if (err?.status === 409 && err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err.message || "A marca foi modificada por outro usuário.");
        setConflictOpen(true);
      } else {
        toast.error(getFriendlyErrorMessage(err));
      }
    } finally {
      setBrandSaving(false);
    }
  };

  // Model Actions
  const handleOpenCreateModel = () => {
    if (!selectedBrand) {
      toast.error("Selecione uma marca primeiro.");
      return;
    }
    setEditingModel(null);
    setModelName("");
    setModelCode("");
    setModelDesc("");
    setModelIsActive(true);
    setModelDrawerOpen(true);
  };

  const handleOpenEditModel = (model: ProductModelAdminDto, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditingModel(model);
    setModelName(model.name);
    setModelCode(model.code);
    setModelDesc(model.description || "");
    setModelIsActive(model.isActive);
    setModelDrawerOpen(true);
  };

  const handleSaveModel = async () => {
    if (!modelName.trim() || !modelCode.trim()) {
      toast.error("Nome e código do modelo são obrigatórios.");
      return;
    }
    if (!selectedBrand) return;

    setModelSaving(true);
    try {
      if (editingModel) {
        await masterDataApi.models.update(editingModel.id, {
          name: modelName.trim(),
          code: modelCode.trim(),
          description: modelDesc.trim() || null,
          isActive: modelIsActive,
          version: editingModel.version
        });
        toast.success("Modelo atualizado com sucesso.");
      } else {
        await masterDataApi.models.create({
          brandId: selectedBrand.id,
          name: modelName.trim(),
          code: modelCode.trim(),
          description: modelDesc.trim() || null
        });
        toast.success("Modelo criado com sucesso.");
      }
      setModelDrawerOpen(false);
      await loadModels(selectedBrand.id);
    } catch (err: any) {
      if (err?.status === 409 && err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err.message || "O modelo foi modificado por outro usuário.");
        setConflictOpen(true);
      } else {
        toast.error(getFriendlyErrorMessage(err));
      }
    } finally {
      setModelSaving(false);
    }
  };

  // Inactivation / Deletion
  const handleOpenInactivate = (
    type: "brand" | "model",
    item: { id: string; name: string; usageCount: number; version: number; brandId?: string },
    e?: React.MouseEvent
  ) => {
    e?.stopPropagation();
    setDeleteTarget({ type, ...item });
    setDeleteModalOpen(true);
  };

  const handleExecuteInactivate = async () => {
    if (!deleteTarget) return;
    setIsProcessingDelete(true);
    try {
      if (deleteTarget.type === "brand") {
        const current = brands.find((b) => b.id === deleteTarget.id);
        if (current) {
          await masterDataApi.brands.update(deleteTarget.id, {
            name: current.name,
            code: current.code,
            isActive: false,
            version: deleteTarget.version
          });
          toast.success("Marca inativada com sucesso.");
          await loadBrands();
        }
      } else {
        const current = models.find((m) => m.id === deleteTarget.id);
        if (current) {
          await masterDataApi.models.update(deleteTarget.id, {
            name: current.name,
            code: current.code,
            description: current.description,
            isActive: false,
            version: deleteTarget.version
          });
          toast.success("Modelo inativado com sucesso.");
          if (selectedBrand) await loadModels(selectedBrand.id);
        }
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsProcessingDelete(false);
    }
  };

  const handleExecuteDelete = async () => {
    if (!deleteTarget) return;
    setIsProcessingDelete(true);
    try {
      if (deleteTarget.type === "brand") {
        await masterDataApi.brands.delete(deleteTarget.id);
        toast.success("Marca excluída com sucesso.");
        await loadBrands();
      } else {
        await masterDataApi.models.delete(deleteTarget.id);
        toast.success("Modelo excluído com sucesso.");
        if (selectedBrand) await loadModels(selectedBrand.id);
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsProcessingDelete(false);
    }
  };

  const handleReactivateBrand = async (brand: ProductBrandAdminDto, e: React.MouseEvent) => {
    e.stopPropagation();
    try {
      await masterDataApi.brands.update(brand.id, {
        name: brand.name,
        code: brand.code,
        isActive: true,
        version: brand.version
      });
      toast.success(`Marca ${brand.name} reativada.`);
      await loadBrands();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    }
  };

  const handleReactivateModel = async (model: ProductModelAdminDto, e: React.MouseEvent) => {
    e.stopPropagation();
    try {
      await masterDataApi.models.update(model.id, {
        name: model.name,
        code: model.code,
        description: model.description,
        isActive: true,
        version: model.version
      });
      toast.success(`Modelo ${model.name} reativado.`);
      if (selectedBrand) await loadModels(selectedBrand.id);
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    }
  };

  return (
    <div className="flex-1 space-y-6 p-6 md:p-8 max-w-7xl mx-auto">
      {/* Top Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-4 border-b border-slate-200/80">
        <div>
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary/10 text-primary shadow-xs">
              <Glasses className="h-5 w-5" />
            </div>
            <div>
              <h1 className="text-xl font-bold text-slate-900 tracking-tight">
                Marcas &amp; Modelos
              </h1>
              <p className="text-xs text-slate-500 mt-0.5">
                Gestão integrada de marcas e famílias de modelos ópticos do catálogo
              </p>
            </div>
          </div>
        </div>

        {canManage && (
          <Button
            type="button"
            size="sm"
            onClick={handleOpenCreateBrand}
            className="h-9 px-4 text-xs font-semibold gap-2 shadow-sm"
          >
            <Plus className="h-4 w-4" />
            Nova Marca
          </Button>
        )}
      </div>

      {/* Master-Detail Layout */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6">
        {/* Painel Esquerdo: Marcas (Master) */}
        <div className="lg:col-span-5 flex flex-col border border-slate-200/80 rounded-2xl bg-white shadow-xs overflow-hidden">
          <div className="p-4 border-b border-slate-100 bg-slate-50/50 space-y-3">
            <div className="flex items-center justify-between">
              <span className="text-xs font-bold text-slate-800 flex items-center gap-2">
                <Tag className="h-3.5 w-3.5 text-primary" />
                Marcas ({brands.length})
              </span>
              <button
                type="button"
                onClick={loadBrands}
                className="text-slate-400 hover:text-slate-700 p-1.5 rounded-lg hover:bg-slate-200/60 transition-colors"
                title="Recarregar"
              >
                <RefreshCw className={cn("h-3.5 w-3.5", brandsLoading && "animate-spin")} />
              </button>
            </div>

            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-slate-400" />
              <Input
                type="text"
                value={brandSearch}
                onChange={(e) => setBrandSearch(e.target.value)}
                placeholder="Buscar marca por nome ou código..."
                className="h-9 pl-9 text-xs bg-white border-slate-300"
              />
            </div>
          </div>

          <div className="divide-y divide-slate-100 max-h-[580px] overflow-y-auto">
            {brandsLoading ? (
              <div className="p-4 space-y-2.5">
                <Skeleton className="h-12 w-full rounded-xl" />
                <Skeleton className="h-12 w-full rounded-xl" />
                <Skeleton className="h-12 w-full rounded-xl" />
              </div>
            ) : brands.length === 0 ? (
              <div className="p-10 text-center text-xs text-slate-400 space-y-1">
                <p className="font-medium text-slate-600">Nenhuma marca cadastrada</p>
                <p className="text-[11px] text-slate-400">Clique em &quot;Nova Marca&quot; acima para registrar a primeira.</p>
              </div>
            ) : (
              brands.map((b) => {
                const isSelected = selectedBrand?.id === b.id;
                return (
                  <div
                    key={b.id}
                    onClick={() => setSelectedBrand(b)}
                    className={cn(
                      "flex items-center justify-between p-3 cursor-pointer transition-colors text-xs select-none",
                      isSelected
                        ? "bg-primary/10 border-l-4 border-l-primary font-semibold text-foreground"
                        : "hover:bg-muted/40 text-foreground",
                      !b.isActive && "opacity-60 bg-muted/10"
                    )}
                  >
                    <div className="flex flex-col gap-0.5 truncate pr-2">
                      <div className="flex items-center gap-1.5">
                        <span className="truncate">{b.name}</span>
                        {b.code && (
                          <Badge variant="outline" className="font-mono text-[9px] px-1 py-0 h-4">
                            {b.code}
                          </Badge>
                        )}
                        {!b.isActive && (
                          <Badge variant="outline" className="text-[9px] px-1 py-0 text-amber-700 bg-amber-100 border-amber-200">
                            Inativa
                          </Badge>
                        )}
                      </div>
                      <span className="text-[10px] text-muted-foreground font-normal">
                        {b.usageCount} {b.usageCount === 1 ? "produto vinculado" : "produtos vinculados"}
                      </span>
                    </div>

                    <div className="flex items-center gap-1 shrink-0" onClick={(e) => e.stopPropagation()}>
                      {canManage && (
                        <>
                          <Button
                            type="button"
                            variant="ghost"
                            size="sm"
                            onClick={(e) => handleOpenEditBrand(b, e)}
                            className="h-6 w-6 p-0 text-muted-foreground hover:text-foreground"
                            title="Editar Marca"
                          >
                            <Edit2 className="h-3 w-3" />
                          </Button>
                          {b.isActive ? (
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={(e) => handleOpenInactivate("brand", b, e)}
                              className="h-6 w-6 p-0 text-muted-foreground hover:text-destructive"
                              title="Inativar ou Excluir Marca"
                            >
                              <PowerOff className="h-3 w-3" />
                            </Button>
                          ) : (
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={(e) => handleReactivateBrand(b, e)}
                              className="h-6 w-6 p-0 text-emerald-600 hover:text-emerald-700"
                              title="Reativar Marca"
                            >
                              <CheckCircle2 className="h-3.5 w-3.5" />
                            </Button>
                          )}
                        </>
                      )}
                      <ChevronRight className="h-3.5 w-3.5 text-muted-foreground opacity-50" />
                    </div>
                  </div>
                );
              })
            )}
          </div>
        </div>

        {/* Painel Direito: Modelos da Marca (Detail) */}
        <div className="lg:col-span-7 flex flex-col border border-slate-200/80 rounded-2xl bg-white shadow-xs overflow-hidden">
          <div className="p-4 border-b border-slate-100 bg-slate-50/50 space-y-3">
            <div className="flex items-center justify-between">
              <div>
                <span className="text-xs font-bold text-slate-800 flex items-center gap-2">
                  <Box className="h-4 w-4 text-primary" />
                  Modelos de {selectedBrand ? selectedBrand.name : "..."} ({models.length})
                </span>
                <span className="text-[11px] text-slate-400 block mt-0.5">
                  Modelos pertencem estritamente à marca selecionada
                </span>
              </div>

              {canManage && selectedBrand && (
                <Button
                  type="button"
                  size="sm"
                  onClick={handleOpenCreateModel}
                  className="h-8 px-3 text-xs font-semibold gap-1.5 shadow-xs"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Novo Modelo
                </Button>
              )}
            </div>

            {selectedBrand && (
              <div className="bg-white border border-slate-200/90 rounded-xl p-3 text-xs space-y-2 shadow-2xs">
                <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-2">
                  <div className="flex items-center gap-2">
                    <span className="font-bold text-slate-900 text-sm">{selectedBrand.name}</span>
                    {selectedBrand.code && (
                      <Badge variant="outline" className="font-mono text-[10px] px-1.5 py-0 h-4.5 bg-slate-50">
                        {selectedBrand.code}
                      </Badge>
                    )}
                    {selectedBrand.segment && (
                      <Badge variant="secondary" className="text-[10px] px-1.5 py-0 h-4.5 bg-blue-50 text-blue-700 border-blue-200">
                        {selectedBrand.segment}
                      </Badge>
                    )}
                    {!selectedBrand.isActive && (
                      <Badge variant="outline" className="text-[10px] px-1.5 py-0 h-4.5 text-amber-700 bg-amber-50 border-amber-200">
                        Inativa
                      </Badge>
                    )}
                  </div>
                  {canManage && (
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={(e) => handleOpenEditBrand(selectedBrand, e)}
                      className="h-7 px-2.5 text-[11px] gap-1 text-slate-700 border-slate-300 hover:bg-slate-50"
                    >
                      <Edit2 className="h-3 w-3" />
                      Editar Parâmetros
                    </Button>
                  )}
                </div>

                <div className="grid grid-cols-2 sm:grid-cols-4 gap-2 text-[11px] pt-0.5">
                  <div>
                    <span className="text-slate-400 block text-[10px]">Fabricante</span>
                    <span className="font-medium text-slate-700 truncate block">
                      {selectedBrand.manufacturerName || "Não informado"}
                    </span>
                  </div>
                  <div>
                    <span className="text-slate-400 block text-[10px]">Fornecedor Padrão</span>
                    <span className="font-medium text-slate-700 truncate block">
                      {selectedBrand.defaultSupplierName || (selectedBrand.suppliers && selectedBrand.suppliers[0]?.supplierName) || "Não definido"}
                    </span>
                  </div>
                  <div>
                    <span className="text-slate-400 block text-[10px]">Garantia / Markup</span>
                    <span className="font-medium text-slate-700 block">
                      {selectedBrand.defaultWarrantyMonths ? `${selectedBrand.defaultWarrantyMonths}m` : "—"} / {selectedBrand.suggestedMarkupPercent ? `${selectedBrand.suggestedMarkupPercent}%` : "—"}
                    </span>
                  </div>
                  <div>
                    <span className="text-slate-400 block text-[10px]">Representante</span>
                    <span className="font-medium text-slate-700 truncate block">
                      {selectedBrand.representativeName || selectedBrand.representativePhone || "Não informado"}
                    </span>
                  </div>
                </div>
              </div>
            )}

            <div className="relative">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-slate-400" />
              <Input
                type="text"
                value={modelSearch}
                onChange={(e) => setModelSearch(e.target.value)}
                placeholder="Buscar modelo por código ou nome..."
                className="h-9 pl-9 text-xs bg-white border-slate-300"
                disabled={!selectedBrand}
              />
            </div>
          </div>

          <div className="divide-y divide-slate-100 max-h-[580px] overflow-y-auto">
            {!selectedBrand ? (
              <div className="p-12 text-center text-xs text-slate-400 space-y-1">
                <Box className="h-8 w-8 text-slate-300 mx-auto mb-2" />
                <p className="font-medium text-slate-600">Nenhuma marca selecionada</p>
                <p className="text-[11px] text-slate-400">Selecione uma marca na lista ao lado para gerenciar seus modelos.</p>
              </div>
            ) : modelsLoading ? (
              <div className="p-4 space-y-2.5">
                <Skeleton className="h-12 w-full rounded-xl" />
                <Skeleton className="h-12 w-full rounded-xl" />
                <Skeleton className="h-12 w-full rounded-xl" />
              </div>
            ) : models.length === 0 ? (
              <div className="p-12 text-center text-xs text-slate-400 space-y-2">
                <p className="font-medium text-slate-700">Nenhum modelo cadastrado para &quot;{selectedBrand.name}&quot;</p>
                {canManage && (
                  <div className="pt-1">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      onClick={handleOpenCreateModel}
                      className="h-8 text-xs border-slate-300 hover:bg-slate-50"
                    >
                      Cadastrar primeiro modelo
                    </Button>
                  </div>
                )}
              </div>
            ) : (
              models.map((m) => (
                <div
                  key={m.id}
                  className={cn(
                    "flex items-center justify-between p-3 hover:bg-muted/30 transition-colors text-xs",
                    !m.isActive && "opacity-60 bg-muted/10"
                  )}
                >
                  <div className="flex flex-col gap-0.5 truncate pr-2">
                    <div className="flex items-center gap-1.5">
                      <span className="font-mono font-semibold text-foreground">{m.code}</span>
                      <span className="text-muted-foreground">—</span>
                      <span className="truncate">{m.name}</span>
                      {!m.isActive && (
                        <Badge variant="outline" className="text-[9px] px-1 py-0 text-amber-700 bg-amber-100 border-amber-200">
                          Inativo
                        </Badge>
                      )}
                    </div>
                    {m.description && (
                      <span className="text-[10px] text-muted-foreground truncate">{m.description}</span>
                    )}
                    <span className="text-[9.5px] text-muted-foreground">
                      {m.usageCount} {m.usageCount === 1 ? "produto vinculado" : "produtos vinculados"}
                    </span>
                  </div>

                  <div className="flex items-center gap-1 shrink-0">
                    {canManage && (
                      <>
                        <Button
                          type="button"
                          variant="ghost"
                          size="sm"
                          onClick={(e) => handleOpenEditModel(m, e)}
                          className="h-6 w-6 p-0 text-muted-foreground hover:text-foreground"
                          title="Editar Modelo"
                        >
                          <Edit2 className="h-3 w-3" />
                        </Button>
                        {m.isActive ? (
                          <Button
                            type="button"
                            variant="ghost"
                            size="sm"
                            onClick={(e) => handleOpenInactivate("model", m, e)}
                            className="h-6 w-6 p-0 text-muted-foreground hover:text-destructive"
                            title="Inativar ou Excluir Modelo"
                          >
                            <PowerOff className="h-3 w-3" />
                          </Button>
                        ) : (
                          <Button
                            type="button"
                            variant="ghost"
                            size="sm"
                            onClick={(e) => handleReactivateModel(m, e)}
                            className="h-6 w-6 p-0 text-emerald-600 hover:text-emerald-700"
                            title="Reativar Modelo"
                          >
                            <CheckCircle2 className="h-3.5 w-3.5" />
                          </Button>
                        )}
                      </>
                    )}
                  </div>
                </div>
              ))
            )}
          </div>
        </div>
      </div>

      {/* Modal Retangular: Marca Enterprise */}
      <Dialog open={brandDrawerOpen} onOpenChange={setBrandDrawerOpen}>
        <DialogContent className="sm:max-w-2xl">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              handleSaveBrand();
            }}
            className="space-y-4"
          >
            <DialogHeader className="pb-1 border-b border-slate-100">
              <DialogTitle className="text-base font-bold text-slate-900 tracking-tight flex items-center gap-2">
                <Tag className="h-4 w-4 text-primary" />
                {editingBrand ? "Editar Marca" : "Nova Marca"}
              </DialogTitle>
              <DialogDescription className="text-xs text-slate-500 mt-0.5">
                Cadastro centralizado de marcas, fornecedores homologados e política comercial.
              </DialogDescription>
            </DialogHeader>

            <Tabs value={brandTab} onValueChange={(v) => setBrandTab(v as any)} className="w-full">
              <TabsList className="grid grid-cols-3 h-9 bg-slate-100 p-0.5 rounded-lg text-xs">
                <TabsTrigger value="geral" className="text-xs font-semibold data-[state=active]:bg-white data-[state=active]:shadow-xs">
                  Visão Geral & Mercado
                </TabsTrigger>
                <TabsTrigger value="fornecedores" className="text-xs font-semibold data-[state=active]:bg-white data-[state=active]:shadow-xs">
                  Fornecedores ({brandSuppliers.length})
                </TabsTrigger>
                <TabsTrigger value="contato" className="text-xs font-semibold data-[state=active]:bg-white data-[state=active]:shadow-xs">
                  Representante & Notas
                </TabsTrigger>
              </TabsList>

              {/* ABA 1: Visão Geral */}
              <TabsContent value="geral" className="space-y-3.5 pt-3">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                  <div className="space-y-1.5">
                    <Label htmlFor="brand-name" className="text-xs font-semibold text-slate-700">
                      Nome da Marca <span className="text-rose-500">*</span>
                    </Label>
                    <Input
                      id="brand-name"
                      value={brandName}
                      onChange={(e) => setBrandName(e.target.value)}
                      placeholder="Ex: Ray-Ban, Oakley, Vogue..."
                      className="h-9 text-xs bg-white border-slate-300 focus-visible:ring-primary/20"
                      autoFocus
                      disabled={brandSaving}
                    />
                  </div>

                  <div className="space-y-1.5">
                    <Label htmlFor="brand-code" className="text-xs font-semibold text-slate-700">
                      Código / Sigla Secundária
                    </Label>
                    <Input
                      id="brand-code"
                      value={brandCode}
                      onChange={(e) => setBrandCode(e.target.value)}
                      placeholder="Ex: RB, OKL, VOG..."
                      className="h-9 text-xs font-mono uppercase bg-white border-slate-300 focus-visible:ring-primary/20"
                      disabled={brandSaving}
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                  <div className="space-y-1.5">
                    <Label htmlFor="brand-manufacturer" className="text-xs font-semibold text-slate-700">
                      Fabricante / Detentor Industrial
                    </Label>
                    <Input
                      id="brand-manufacturer"
                      value={brandManufacturer}
                      onChange={(e) => setBrandManufacturer(e.target.value)}
                      placeholder="Ex: EssilorLuxottica, Safilo, Marchon..."
                      className="h-9 text-xs bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                  </div>

                  <div className="space-y-1.5">
                    <Label htmlFor="brand-segment" className="text-xs font-semibold text-slate-700">
                      Segmento / Posicionamento
                    </Label>
                    <Select
                      value={brandSegment || "none"}
                      onValueChange={(v) => setBrandSegment(v === "none" ? "" : v)}
                      disabled={brandSaving}
                    >
                      <SelectTrigger id="brand-segment" className="h-9 text-xs bg-white border-slate-300">
                        <SelectValue placeholder="Selecione o segmento..." />
                      </SelectTrigger>
                      <SelectContent>
                        <SelectItem value="none">Não informado</SelectItem>
                        <SelectItem value="LUXURY">Luxo / Grife</SelectItem>
                        <SelectItem value="PREMIUM">Premium / Intermediário Alto</SelectItem>
                        <SelectItem value="MASS_MARKET">Comercial / Mass Market</SelectItem>
                        <SelectItem value="BUDGET">Econômico / Entrada</SelectItem>
                        <SelectItem value="SPORTS">Esportivo / Performance</SelectItem>
                        <SelectItem value="KIDS">Infantil / Kids</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                </div>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-3 pt-1">
                  <div className="space-y-1.5">
                    <Label htmlFor="brand-warranty" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <ShieldCheck className="h-3.5 w-3.5 text-slate-500" />
                      Garantia Padrão (Meses)
                    </Label>
                    <Input
                      id="brand-warranty"
                      type="number"
                      min="0"
                      value={brandWarrantyMonths}
                      onChange={(e) => setBrandWarrantyMonths(e.target.value)}
                      placeholder="Ex: 12 ou 24"
                      className="h-9 text-xs font-mono bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                    <span className="text-[10px] text-slate-400">Herdado automaticamente em produtos desta marca.</span>
                  </div>

                  <div className="space-y-1.5">
                    <Label htmlFor="brand-markup" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <Percent className="h-3.5 w-3.5 text-slate-500" />
                      Markup Comercial Sugerido (%)
                    </Label>
                    <Input
                      id="brand-markup"
                      type="number"
                      step="0.01"
                      min="0"
                      value={brandSuggestedMarkup}
                      onChange={(e) => setBrandSuggestedMarkup(e.target.value)}
                      placeholder="Ex: 120 (para 120%)"
                      className="h-9 text-xs font-mono bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                    <span className="text-[10px] text-slate-400">Sugestão de precificação padrão na entrada de compras.</span>
                  </div>
                </div>

                {editingBrand && (
                  <div className="flex items-center gap-2 pt-2 border-t border-slate-100">
                    <input
                      type="checkbox"
                      id="brand-active"
                      checked={brandIsActive}
                      onChange={(e) => setBrandIsActive(e.target.checked)}
                      className="rounded border-slate-300 text-primary focus:ring-primary h-4 w-4"
                      disabled={brandSaving}
                    />
                    <Label htmlFor="brand-active" className="text-xs font-medium text-slate-700 cursor-pointer">
                      Marca Ativa no Catálogo
                    </Label>
                  </div>
                )}
              </TabsContent>

              {/* ABA 2: Fornecedores Homologados */}
              <TabsContent value="fornecedores" className="space-y-3 pt-3">
                <div className="flex items-center justify-between bg-slate-50 p-2.5 rounded-lg border border-slate-200/80">
                  <div className="text-xs text-slate-600">
                    <span className="font-semibold text-slate-800">Fornecedor Padrão Principal:</span>{" "}
                    {brandDefaultSupplierId
                      ? availableSuppliers.find((s) => s.id === brandDefaultSupplierId)?.name || "Selecionado"
                      : "Nenhum definido"}
                  </div>
                </div>

                <div className="space-y-2">
                  <div className="flex items-center justify-between">
                    <Label className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <Truck className="h-3.5 w-3.5 text-slate-500" />
                      Fornecedores Homologados
                    </Label>
                    <Select
                      onValueChange={(supplierId) => {
                        if (!supplierId || brandSuppliers.some((s) => s.supplierId === supplierId)) return;
                        const sup = availableSuppliers.find((s) => s.id === supplierId);
                        if (!sup) return;
                        setBrandSuppliers((prev) => [
                          ...prev,
                          {
                            supplierId: sup.id,
                            supplierName: sup.name,
                            isDefault: prev.length === 0,
                            isActive: true
                          }
                        ]);
                        if (!brandDefaultSupplierId || brandSuppliers.length === 0) {
                          setBrandDefaultSupplierId(sup.id);
                        }
                      }}
                      disabled={brandSaving || loadingAvailableSuppliers}
                    >
                      <SelectTrigger className="h-8 text-xs bg-white border-slate-300 w-56">
                        <SelectValue placeholder="+ Homologar Fornecedor..." />
                      </SelectTrigger>
                      <SelectContent>
                        {availableSuppliers
                          .filter((sup) => !brandSuppliers.some((bs) => bs.supplierId === sup.id))
                          .map((sup) => (
                            <SelectItem key={sup.id} value={sup.id} className="text-xs">
                              {sup.name}
                            </SelectItem>
                          ))}
                      </SelectContent>
                    </Select>
                  </div>

                  {brandSuppliers.length === 0 ? (
                    <div className="p-6 text-center text-xs text-slate-400 border border-dashed border-slate-200 rounded-lg">
                      Nenhum fornecedor homologado para esta marca.
                    </div>
                  ) : (
                    <div className="divide-y divide-slate-100 border border-slate-200 rounded-lg max-h-48 overflow-y-auto bg-white">
                      {brandSuppliers.map((bs) => (
                        <div key={bs.supplierId} className="flex items-center justify-between p-2.5 text-xs">
                          <div className="flex items-center gap-2 min-w-0">
                            <span className="font-semibold text-slate-800 truncate">{bs.supplierName}</span>
                            {brandDefaultSupplierId === bs.supplierId && (
                              <Badge variant="outline" className="text-[9px] bg-primary/10 text-primary border-primary/20">
                                Padrão
                              </Badge>
                            )}
                          </div>
                          <div className="flex items-center gap-2 shrink-0">
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={() => {
                                setBrandDefaultSupplierId(bs.supplierId);
                                setBrandSuppliers((prev) =>
                                  prev.map((item) => ({
                                    ...item,
                                    isDefault: item.supplierId === bs.supplierId
                                  }))
                                );
                              }}
                              className="h-7 px-2 text-[11px] text-slate-600 hover:text-primary"
                            >
                              Tornar Padrão
                            </Button>
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={() => {
                                setBrandSuppliers((prev) => prev.filter((item) => item.supplierId !== bs.supplierId));
                                if (brandDefaultSupplierId === bs.supplierId) {
                                  const remaining = brandSuppliers.filter((item) => item.supplierId !== bs.supplierId);
                                  setBrandDefaultSupplierId(remaining[0]?.supplierId || null);
                                }
                              }}
                              className="h-7 px-2 text-[11px] text-rose-600 hover:text-rose-700 hover:bg-rose-50"
                            >
                              Remover
                            </Button>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              </TabsContent>

              {/* ABA 3: Representante & Notas */}
              <TabsContent value="contato" className="space-y-3.5 pt-3">
                <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
                  <div className="space-y-1.5">
                    <Label htmlFor="brand-rep-name" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <User className="h-3.5 w-3.5 text-slate-500" />
                      Nome do Representante
                    </Label>
                    <Input
                      id="brand-rep-name"
                      value={brandRepName}
                      onChange={(e) => setBrandRepName(e.target.value)}
                      placeholder="Ex: Carlos Oliveira"
                      className="h-9 text-xs bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                  </div>

                  <div className="space-y-1.5">
                    <Label htmlFor="brand-rep-phone" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <Phone className="h-3.5 w-3.5 text-slate-500" />
                      Telefone / WhatsApp
                    </Label>
                    <Input
                      id="brand-rep-phone"
                      value={brandRepPhone}
                      onChange={(e) => setBrandRepPhone(e.target.value)}
                      placeholder="(11) 99999-9999"
                      className="h-9 text-xs bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                  </div>

                  <div className="space-y-1.5">
                    <Label htmlFor="brand-rep-email" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                      <Mail className="h-3.5 w-3.5 text-slate-500" />
                      E-mail do Representante
                    </Label>
                    <Input
                      id="brand-rep-email"
                      type="email"
                      value={brandRepEmail}
                      onChange={(e) => setBrandRepEmail(e.target.value)}
                      placeholder="carlos@representante.com"
                      className="h-9 text-xs bg-white border-slate-300"
                      disabled={brandSaving}
                    />
                  </div>
                </div>

                <div className="space-y-1.5">
                  <Label htmlFor="brand-notes" className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
                    <FileText className="h-3.5 w-3.5 text-slate-500" />
                    Notas Internas / Política da Marca
                  </Label>
                  <Textarea
                    id="brand-notes"
                    value={brandNotes}
                    onChange={(e) => setBrandNotes(e.target.value)}
                    placeholder="Condições comerciais mínimas, política de devolução, datas de reposição ou particularidades contratuais..."
                    rows={3}
                    className="text-xs bg-white border-slate-300"
                    disabled={brandSaving}
                  />
                </div>
              </TabsContent>
            </Tabs>

            <DialogFooter className="pt-3 mt-4 border-t border-slate-100 flex items-center justify-end gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setBrandDrawerOpen(false)}
                disabled={brandSaving}
                className="h-9 px-3.5 text-xs text-slate-700 border-slate-300 hover:bg-slate-50"
              >
                Cancelar
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={brandSaving || !canManage}
                className="h-9 px-4 text-xs font-semibold gap-1.5 shadow-sm"
              >
                {brandSaving && <Loader2 className="h-3.5 w-3.5 animate-spin" />}
                {editingBrand ? "Salvar alterações" : "Criar Marca"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* Modal Retangular: Modelo */}
      <Dialog open={modelDrawerOpen} onOpenChange={setModelDrawerOpen}>
        <DialogContent className="sm:max-w-md">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              handleSaveModel();
            }}
            className="space-y-4"
          >
            <DialogHeader className="pb-1 border-b border-slate-100">
              <DialogTitle className="text-base font-bold text-slate-900 tracking-tight">
                {editingModel ? "Editar Modelo" : "Novo Modelo"}
              </DialogTitle>
              <DialogDescription className="text-xs text-slate-500 mt-1">
                {selectedBrand
                  ? `Modelo vinculado à marca: ${selectedBrand.name}`
                  : "Cadastro de modelo comercial."}
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3.5 pt-1">
              <div className="space-y-1.5">
                <Label htmlFor="model-code" className="text-xs font-semibold text-slate-700">
                  Código do Modelo <span className="text-rose-500">*</span>
                </Label>
                <Input
                  id="model-code"
                  value={modelCode}
                  onChange={(e) => setModelCode(e.target.value)}
                  placeholder="Ex: RB3025, OX8156..."
                  className="h-9 text-xs font-mono uppercase bg-white border-slate-300 focus-visible:ring-primary/20"
                  autoFocus
                  disabled={modelSaving}
                />
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="model-name" className="text-xs font-semibold text-slate-700">
                  Nome Comercial <span className="text-rose-500">*</span>
                </Label>
                <Input
                  id="model-name"
                  value={modelName}
                  onChange={(e) => setModelName(e.target.value)}
                  placeholder="Ex: Aviator Classic, Holbrook..."
                  className="h-9 text-xs bg-white border-slate-300 focus-visible:ring-primary/20"
                  disabled={modelSaving}
                />
              </div>

              <div className="space-y-1.5">
                <Label htmlFor="model-desc" className="text-xs font-semibold text-slate-700">
                  Descrição / Observação
                </Label>
                <Input
                  id="model-desc"
                  value={modelDesc}
                  onChange={(e) => setModelDesc(e.target.value)}
                  placeholder="Ex: Ponte dupla, armação leve..."
                  className="h-9 text-xs bg-white border-slate-300 focus-visible:ring-primary/20"
                  disabled={modelSaving}
                />
              </div>

              {editingModel && (
                <div className="flex items-center gap-2 pt-1">
                  <input
                    type="checkbox"
                    id="model-active"
                    checked={modelIsActive}
                    onChange={(e) => setModelIsActive(e.target.checked)}
                    className="rounded border-slate-300 text-primary focus:ring-primary h-4 w-4"
                    disabled={modelSaving}
                  />
                  <Label htmlFor="model-active" className="text-xs font-medium text-slate-700 cursor-pointer">
                    Modelo Ativo
                  </Label>
                </div>
              )}
            </div>

            <DialogFooter className="pt-3 mt-4 border-t border-slate-100 flex items-center justify-end gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setModelDrawerOpen(false)}
                disabled={modelSaving}
                className="h-9 px-3.5 text-xs text-slate-700 border-slate-300 hover:bg-slate-50"
              >
                Cancelar
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={modelSaving || !canManage}
                className="h-9 px-4 text-xs font-semibold gap-1.5 shadow-sm"
              >
                {modelSaving && <Loader2 className="h-3.5 w-3.5 animate-spin" />}
                {editingModel ? "Salvar alterações" : "Criar Modelo"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* Delete / Inactivate Modal */}
      {deleteTarget && (
        <DeleteOrInactivateModal
          open={deleteModalOpen}
          onOpenChange={setDeleteModalOpen}
          entityName={deleteTarget.type === "brand" ? "Marca" : "Modelo"}
          recordName={deleteTarget.name}
          isInUse={deleteTarget.usageCount > 0}
          onInactivate={handleExecuteInactivate}
          onDelete={handleExecuteDelete}
          isProcessing={isProcessingDelete}
          canManage={canManage}
        />
      )}

      {/* OCC Conflict Dialog */}
      <ConcurrencyConflictDialog
        open={conflictOpen}
        onOpenChange={setConflictOpen}
        onReload={async () => {
          setBrandDrawerOpen(false);
          setModelDrawerOpen(false);
          await loadBrands();
        }}
        message={conflictMessage}
      />
    </div>
  );
}
