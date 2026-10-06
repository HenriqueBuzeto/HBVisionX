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
  Loader2
} from "lucide-react";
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
  const [brandIsActive, setBrandIsActive] = useState(true);
  const [brandSaving, setBrandSaving] = useState(false);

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
    setEditingBrand(null);
    setBrandName("");
    setBrandCode("");
    setBrandIsActive(true);
    setBrandDrawerOpen(true);
  };

  const handleOpenEditBrand = (brand: ProductBrandAdminDto, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditingBrand(brand);
    setBrandName(brand.name);
    setBrandCode(brand.code || "");
    setBrandIsActive(brand.isActive);
    setBrandDrawerOpen(true);
  };

  const handleSaveBrand = async () => {
    if (!brandName.trim()) {
      toast.error("O nome da marca é obrigatório.");
      return;
    }
    setBrandSaving(true);
    try {
      if (editingBrand) {
        await masterDataApi.brands.update(editingBrand.id, {
          name: brandName.trim(),
          code: brandCode.trim() || null,
          isActive: brandIsActive,
          version: editingBrand.version
        });
        toast.success("Marca atualizada com sucesso.");
      } else {
        await masterDataApi.brands.create({
          name: brandName.trim(),
          code: brandCode.trim() || null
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

      {/* Modal Retangular: Marca */}
      <Dialog open={brandDrawerOpen} onOpenChange={setBrandDrawerOpen}>
        <DialogContent className="sm:max-w-md">
          <form
            onSubmit={(e) => {
              e.preventDefault();
              handleSaveBrand();
            }}
            className="space-y-4"
          >
            <DialogHeader className="pb-1 border-b border-slate-100">
              <DialogTitle className="text-base font-bold text-slate-900 tracking-tight">
                {editingBrand ? "Editar Marca" : "Nova Marca"}
              </DialogTitle>
              <DialogDescription className="text-xs text-slate-500 mt-1">
                Cadastro de marca de produto no catálogo.
              </DialogDescription>
            </DialogHeader>

            <div className="space-y-3.5 pt-1">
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

              {editingBrand && (
                <div className="flex items-center gap-2 pt-1">
                  <input
                    type="checkbox"
                    id="brand-active"
                    checked={brandIsActive}
                    onChange={(e) => setBrandIsActive(e.target.checked)}
                    className="rounded border-slate-300 text-primary focus:ring-primary h-4 w-4"
                    disabled={brandSaving}
                  />
                  <Label htmlFor="brand-active" className="text-xs font-medium text-slate-700 cursor-pointer">
                    Marca Ativa
                  </Label>
                </div>
              )}
            </div>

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
