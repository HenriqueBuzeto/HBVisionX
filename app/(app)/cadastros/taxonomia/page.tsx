"use client";

import React, { useState, useEffect, useMemo } from "react";
import { masterDataApi, ProductCategoryNodeDto, CreateProductCategoryRequest, UpdateProductCategoryRequest } from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Label } from "@/components/ui/label";
import { MasterDataEditDrawer } from "@/components/master-data/MasterDataEditDrawer";
import { DeleteOrInactivateModal } from "@/components/master-data/DeleteOrInactivateModal";
import { ConcurrencyConflictDialog } from "@/components/registry/ConcurrencyConflictDialog";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";
import { toast } from "sonner";
import {
  FolderTree,
  ChevronRight,
  ChevronDown,
  Plus,
  Edit2,
  PowerOff,
  CheckCircle2,
  Trash2,
  Search,
  RefreshCw,
  Folder,
  Layers,
  Tag
} from "lucide-react";
import { cn } from "@/lib/utils";

export default function TaxonomiaComercialPage() {
  const { can } = usePermissions();
  const canManage = can("products.categories.manage");

  const [treeData, setTreeData] = useState<ProductCategoryNodeDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState("");
  const [activeOnly, setActiveOnly] = useState(false);
  const [expandedNodes, setExpandedNodes] = useState<Set<string>>(new Set());

  // Drawer Create / Edit State
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [editingNode, setEditingNode] = useState<ProductCategoryNodeDto | null>(null);
  const [parentNode, setParentNode] = useState<{ id: string; name: string; nodeType: "GROUP" | "CATEGORY" } | null>(null);
  const [nodeTypeToCreate, setNodeTypeToCreate] = useState<"GROUP" | "CATEGORY" | "SUBGROUP">("GROUP");

  // Form Fields
  const [name, setName] = useState("");
  const [code, setCode] = useState("");
  const [sortOrder, setSortOrder] = useState<number>(0);
  const [isActive, setIsActive] = useState(true);
  const [isSaving, setIsSaving] = useState(false);

  // Inactivate / Delete Dialog State
  const [modalTarget, setModalTarget] = useState<ProductCategoryNodeDto | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [modalProcessing, setModalProcessing] = useState(false);

  // OCC 409 State
  const [conflictOpen, setConflictOpen] = useState(false);
  const [conflictMessage, setConflictMessage] = useState<string>("");

  const loadTree = async () => {
    setLoading(true);
    try {
      const data = await masterDataApi.categories.tree({ activeOnly });
      setTreeData(data);
      // Auto-expand all top-level groups on initial load
      if (expandedNodes.size === 0) {
        const initialExpanded = new Set<string>();
        data.forEach((group) => {
          initialExpanded.add(group.id);
          group.children?.forEach((cat) => initialExpanded.add(cat.id));
        });
        setExpandedNodes(initialExpanded);
      }
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar árvore de taxonomia."));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadTree();
  }, [activeOnly]);

  const toggleExpand = (id: string, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setExpandedNodes((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const handleOpenCreate = (
    type: "GROUP" | "CATEGORY" | "SUBGROUP",
    parent?: { id: string; name: string; nodeType: "GROUP" | "CATEGORY" }
  ) => {
    setEditingNode(null);
    setNodeTypeToCreate(type);
    setParentNode(parent || null);
    setName("");
    setCode("");
    setSortOrder(0);
    setIsActive(true);
    setDrawerOpen(true);
  };

  const handleOpenEdit = (node: ProductCategoryNodeDto, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setEditingNode(node);
    setName(node.name);
    setCode(node.code || "");
    setSortOrder(node.sortOrder);
    setIsActive(node.isActive);
    setDrawerOpen(true);
  };

  const handleSave = async () => {
    if (!name.trim()) {
      toast.error("O nome é obrigatório.");
      return;
    }

    setIsSaving(true);
    try {
      if (editingNode) {
        // Update existing node
        const payload: UpdateProductCategoryRequest = {
          name: name.trim(),
          code: code.trim() || null,
          sortOrder: Number(sortOrder) || 0,
          isActive,
          version: editingNode.version
        };
        await masterDataApi.categories.update(editingNode.id, payload);
        toast.success(`${editingNode.nodeType} atualizado(a) com sucesso.`);
      } else {
        // Create new node
        const payload: CreateProductCategoryRequest = {
          name: name.trim(),
          code: code.trim() || null,
          nodeType: nodeTypeToCreate,
          parentId: parentNode?.id || null,
          sortOrder: Number(sortOrder) || 0
        };
        await masterDataApi.categories.create(payload);
        toast.success(`${nodeTypeToCreate} criado(a) com sucesso.`);
      }

      setDrawerOpen(false);
      await loadTree();
    } catch (err: any) {
      if (err?.status === 409 && err?.code === "CONCURRENCY_CONFLICT") {
        setConflictMessage(err.message || "A categoria foi alterada por outro usuário.");
        setConflictOpen(true);
      } else {
        toast.error(getFriendlyErrorMessage(err));
      }
    } finally {
      setIsSaving(false);
    }
  };

  const handleOpenInactivateOrDelete = (node: ProductCategoryNodeDto, e?: React.MouseEvent) => {
    e?.stopPropagation();
    setModalTarget(node);
    setModalOpen(true);
  };

  const handleExecuteInactivate = async () => {
    if (!modalTarget) return;
    setModalProcessing(true);
    try {
      await masterDataApi.categories.update(modalTarget.id, {
        name: modalTarget.name,
        code: modalTarget.code,
        sortOrder: modalTarget.sortOrder,
        isActive: false,
        version: modalTarget.version
      });
      toast.success(`${modalTarget.nodeType} inativado(a) com sucesso.`);
      await loadTree();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setModalProcessing(false);
    }
  };

  const handleExecuteDelete = async () => {
    if (!modalTarget) return;
    setModalProcessing(true);
    try {
      await masterDataApi.categories.delete(modalTarget.id);
      toast.success(`${modalTarget.nodeType} excluído(a) com sucesso.`);
      await loadTree();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setModalProcessing(false);
    }
  };

  const handleReactivate = async (node: ProductCategoryNodeDto, e: React.MouseEvent) => {
    e.stopPropagation();
    try {
      await masterDataApi.categories.update(node.id, {
        name: node.name,
        code: node.code,
        sortOrder: node.sortOrder,
        isActive: true,
        version: node.version
      });
      toast.success(`${node.name} reativado(a) com sucesso.`);
      await loadTree();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    }
  };

  // Filter tree recursively
  const filteredTree = useMemo(() => {
    if (!searchTerm.trim()) return treeData;

    const term = searchTerm.trim().toLowerCase();

    function filterNode(node: ProductCategoryNodeDto): ProductCategoryNodeDto | null {
      const matchSelf = node.name.toLowerCase().includes(term) || (node.code && node.code.toLowerCase().includes(term));
      const filteredChildren = (node.children || [])
        .map(filterNode)
        .filter((c): c is ProductCategoryNodeDto => c !== null);

      if (matchSelf || filteredChildren.length > 0) {
        return {
          ...node,
          children: filteredChildren
        };
      }
      return null;
    }

    return treeData.map(filterNode).filter((n): n is ProductCategoryNodeDto => n !== null);
  }, [treeData, searchTerm]);

  return (
    <div className="flex-1 space-y-4 p-4 md:p-6 bg-background">
      {/* Header com densidade operacional */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border pb-4">
        <div>
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
              <FolderTree className="h-4 w-4" />
            </div>
            <h1 className="text-lg font-bold text-foreground tracking-tight">
              Taxonomia Comercial
            </h1>
          </div>
          <p className="text-xs text-muted-foreground mt-0.5">
            Estrutura hierárquica unificada de Grupos &gt; Categorias &gt; Subgrupos de produtos
          </p>
        </div>

        {canManage && (
          <Button
            type="button"
            size="sm"
            onClick={() => handleOpenCreate("GROUP")}
            className="h-8 text-xs gap-1.5 shadow-sm"
          >
            <Plus className="h-3.5 w-3.5" />
            Novo Grupo
          </Button>
        )}
      </div>

      {/* Toolbar compacta */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-2.5 bg-card border border-border rounded-lg p-2 shadow-xs">
        <div className="relative w-full sm:w-80">
          <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-muted-foreground" />
          <Input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Pesquisar grupos, categorias ou subgrupos..."
            className="h-8 pl-8 text-xs bg-background"
          />
        </div>

        <div className="flex items-center gap-3 w-full sm:w-auto justify-end">
          <label className="flex items-center gap-1.5 text-xs text-muted-foreground cursor-pointer select-none">
            <input
              type="checkbox"
              checked={activeOnly}
              onChange={(e) => setActiveOnly(e.target.checked)}
              className="rounded border-input text-primary focus:ring-primary h-3.5 w-3.5"
            />
            Apenas ativos
          </label>

          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={loadTree}
            disabled={loading}
            className="h-8 px-2 text-xs text-muted-foreground hover:text-foreground"
            title="Recarregar dados"
          >
            <RefreshCw className={cn("h-3.5 w-3.5", loading && "animate-spin")} />
          </Button>
        </div>
      </div>

      {/* Árvore / Lista Hierárquica */}
      <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
        {/* Table Header */}
        <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2.5 text-[11px] font-semibold text-muted-foreground border-b border-border">
          <div className="col-span-6 sm:col-span-6">Estrutura Hierárquica</div>
          <div className="col-span-2 sm:col-span-2 text-center">Nível</div>
          <div className="col-span-2 sm:col-span-2 text-center">Produtos Vinculados</div>
          <div className="col-span-2 sm:col-span-2 text-right">Ações</div>
        </div>

        {loading ? (
          <div className="p-4 space-y-2">
            <Skeleton className="h-9 w-full rounded" />
            <Skeleton className="h-9 w-full rounded" />
            <Skeleton className="h-9 w-full rounded" />
            <Skeleton className="h-9 w-full rounded" />
          </div>
        ) : filteredTree.length === 0 ? (
          <div className="p-8 text-center text-xs text-muted-foreground">
            Nenhum registro de taxonomia comercial encontrado.
            {canManage && (
              <div className="mt-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => handleOpenCreate("GROUP")}
                  className="h-7 text-xs"
                >
                  Criar primeiro Grupo
                </Button>
              </div>
            )}
          </div>
        ) : (
          <div className="divide-y divide-border/60">
            {filteredTree.map((group) => {
              const isGroupExpanded = expandedNodes.has(group.id);
              const hasCategories = group.children && group.children.length > 0;

              return (
                <React.Fragment key={group.id}>
                  {/* Grupo (Nível 1) */}
                  <div
                    onClick={() => toggleExpand(group.id)}
                    className={cn(
                      "grid grid-cols-12 gap-2 px-4 py-2.5 items-center hover:bg-muted/30 cursor-pointer transition-colors text-xs font-semibold text-foreground",
                      !group.isActive && "opacity-60 bg-muted/10"
                    )}
                  >
                    <div className="col-span-6 flex items-center gap-2">
                      <button
                        type="button"
                        onClick={(e) => toggleExpand(group.id, e)}
                        className="p-0.5 rounded hover:bg-muted text-muted-foreground"
                      >
                        {isGroupExpanded ? (
                          <ChevronDown className="h-4 w-4" />
                        ) : (
                          <ChevronRight className="h-4 w-4" />
                        )}
                      </button>
                      <Folder className="h-4 w-4 text-primary shrink-0" />
                      <span className="truncate">{group.name}</span>
                      {group.code && (
                        <span className="font-mono text-[10px] text-muted-foreground font-normal">
                          ({group.code})
                        </span>
                      )}
                      {!group.isActive && (
                        <Badge variant="outline" className="text-[9.5px] px-1 py-0 text-amber-700 bg-amber-100 border-amber-200">
                          Inativo
                        </Badge>
                      )}
                    </div>

                    <div className="col-span-2 text-center">
                      <Badge variant="secondary" className="text-[10px] px-1.5 py-0 font-medium">
                        Grupo
                      </Badge>
                    </div>

                    <div className="col-span-2 text-center text-muted-foreground font-mono text-xs">
                      {group.usageCount}
                    </div>

                    <div className="col-span-2 flex items-center justify-end gap-1" onClick={(e) => e.stopPropagation()}>
                      {canManage && (
                        <>
                          <Button
                            type="button"
                            variant="ghost"
                            size="sm"
                            onClick={() => handleOpenCreate("CATEGORY", { id: group.id, name: group.name, nodeType: "GROUP" })}
                            className="h-7 px-2 text-[11px] gap-1 text-primary hover:text-primary hover:bg-primary/10"
                            title="Adicionar Categoria neste Grupo"
                          >
                            <Plus className="h-3 w-3" /> Categoria
                          </Button>
                          <Button
                            type="button"
                            variant="ghost"
                            size="sm"
                            onClick={(e) => handleOpenEdit(group, e)}
                            className="h-7 w-7 p-0 text-muted-foreground hover:text-foreground"
                            title="Editar Grupo"
                          >
                            <Edit2 className="h-3 w-3" />
                          </Button>
                          {group.isActive ? (
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={(e) => handleOpenInactivateOrDelete(group, e)}
                              className="h-7 w-7 p-0 text-muted-foreground hover:text-destructive"
                              title="Inativar ou Excluir Grupo"
                            >
                              <PowerOff className="h-3 w-3" />
                            </Button>
                          ) : (
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              onClick={(e) => handleReactivate(group, e)}
                              className="h-7 w-7 p-0 text-emerald-600 hover:text-emerald-700 hover:bg-emerald-50"
                              title="Reativar Grupo"
                            >
                              <CheckCircle2 className="h-3.5 w-3.5" />
                            </Button>
                          )}
                        </>
                      )}
                    </div>
                  </div>

                  {/* Categorias (Nível 2) */}
                  {isGroupExpanded &&
                    hasCategories &&
                    group.children.map((category) => {
                      const isCatExpanded = expandedNodes.has(category.id);
                      const hasSubgroups = category.children && category.children.length > 0;

                      return (
                        <React.Fragment key={category.id}>
                          <div
                            onClick={() => toggleExpand(category.id)}
                            className={cn(
                              "grid grid-cols-12 gap-2 px-4 py-2 items-center bg-muted/10 hover:bg-muted/40 cursor-pointer transition-colors text-xs text-foreground pl-8",
                              !category.isActive && "opacity-60 bg-muted/20"
                            )}
                          >
                            <div className="col-span-6 flex items-center gap-2">
                              <button
                                type="button"
                                onClick={(e) => toggleExpand(category.id, e)}
                                className="p-0.5 rounded hover:bg-muted text-muted-foreground"
                              >
                                {isCatExpanded ? (
                                  <ChevronDown className="h-3.5 w-3.5" />
                                ) : (
                                  <ChevronRight className="h-3.5 w-3.5" />
                                )}
                              </button>
                              <Layers className="h-3.5 w-3.5 text-blue-600 dark:text-blue-400 shrink-0" />
                              <span className="truncate font-medium">{category.name}</span>
                              {category.code && (
                                <span className="font-mono text-[10px] text-muted-foreground">
                                  ({category.code})
                                </span>
                              )}
                              {!category.isActive && (
                                <Badge variant="outline" className="text-[9px] px-1 py-0 text-amber-700 bg-amber-100 border-amber-200">
                                  Inativo
                                </Badge>
                              )}
                            </div>

                            <div className="col-span-2 text-center">
                              <Badge variant="outline" className="text-[10px] px-1.5 py-0 font-normal border-blue-200 text-blue-700 dark:text-blue-300">
                                Categoria
                              </Badge>
                            </div>

                            <div className="col-span-2 text-center text-muted-foreground font-mono text-xs">
                              {category.usageCount}
                            </div>

                            <div className="col-span-2 flex items-center justify-end gap-1" onClick={(e) => e.stopPropagation()}>
                              {canManage && (
                                <>
                                  <Button
                                    type="button"
                                    variant="ghost"
                                    size="sm"
                                    onClick={() => handleOpenCreate("SUBGROUP", { id: category.id, name: category.name, nodeType: "CATEGORY" })}
                                    className="h-6 px-1.5 text-[10.5px] gap-1 text-primary hover:text-primary hover:bg-primary/10"
                                    title="Adicionar Subgrupo nesta Categoria"
                                  >
                                    <Plus className="h-2.5 w-2.5" /> Subgrupo
                                  </Button>
                                  <Button
                                    type="button"
                                    variant="ghost"
                                    size="sm"
                                    onClick={(e) => handleOpenEdit(category, e)}
                                    className="h-6 w-6 p-0 text-muted-foreground hover:text-foreground"
                                    title="Editar Categoria"
                                  >
                                    <Edit2 className="h-2.5 w-2.5" />
                                  </Button>
                                  {category.isActive ? (
                                    <Button
                                      type="button"
                                      variant="ghost"
                                      size="sm"
                                      onClick={(e) => handleOpenInactivateOrDelete(category, e)}
                                      className="h-6 w-6 p-0 text-muted-foreground hover:text-destructive"
                                      title="Inativar ou Excluir Categoria"
                                    >
                                      <PowerOff className="h-2.5 w-2.5" />
                                    </Button>
                                  ) : (
                                    <Button
                                      type="button"
                                      variant="ghost"
                                      size="sm"
                                      onClick={(e) => handleReactivate(category, e)}
                                      className="h-6 w-6 p-0 text-emerald-600 hover:text-emerald-700 hover:bg-emerald-50"
                                      title="Reativar Categoria"
                                    >
                                      <CheckCircle2 className="h-3 w-3" />
                                    </Button>
                                  )}
                                </>
                              )}
                            </div>
                          </div>

                          {/* Subgrupos (Nível 3) */}
                          {isCatExpanded &&
                            hasSubgroups &&
                            category.children.map((subgroup) => (
                              <div
                                key={subgroup.id}
                                className={cn(
                                  "grid grid-cols-12 gap-2 px-4 py-1.5 items-center bg-background hover:bg-muted/50 transition-colors text-xs text-foreground pl-14",
                                  !subgroup.isActive && "opacity-60 bg-muted/20"
                                )}
                              >
                                <div className="col-span-6 flex items-center gap-2">
                                  <Tag className="h-3 w-3 text-emerald-600 dark:text-emerald-400 shrink-0 ml-4" />
                                  <span className="truncate">{subgroup.name}</span>
                                  {subgroup.code && (
                                    <span className="font-mono text-[10px] text-muted-foreground">
                                      ({subgroup.code})
                                    </span>
                                  )}
                                  {!subgroup.isActive && (
                                    <Badge variant="outline" className="text-[8.5px] px-1 py-0 text-amber-700 bg-amber-100 border-amber-200">
                                      Inativo
                                    </Badge>
                                  )}
                                </div>

                                <div className="col-span-2 text-center">
                                  <span className="text-[10px] text-muted-foreground">
                                    Subgrupo
                                  </span>
                                </div>

                                <div className="col-span-2 text-center text-muted-foreground font-mono text-xs">
                                  {subgroup.usageCount}
                                </div>

                                <div className="col-span-2 flex items-center justify-end gap-1">
                                  {canManage && (
                                    <>
                                      <Button
                                        type="button"
                                        variant="ghost"
                                        size="sm"
                                        onClick={(e) => handleOpenEdit(subgroup, e)}
                                        className="h-6 w-6 p-0 text-muted-foreground hover:text-foreground"
                                        title="Editar Subgrupo"
                                      >
                                        <Edit2 className="h-2.5 w-2.5" />
                                      </Button>
                                      {subgroup.isActive ? (
                                        <Button
                                          type="button"
                                          variant="ghost"
                                          size="sm"
                                          onClick={(e) => handleOpenInactivateOrDelete(subgroup, e)}
                                          className="h-6 w-6 p-0 text-muted-foreground hover:text-destructive"
                                          title="Inativar ou Excluir Subgrupo"
                                        >
                                          <PowerOff className="h-2.5 w-2.5" />
                                        </Button>
                                      ) : (
                                        <Button
                                          type="button"
                                          variant="ghost"
                                          size="sm"
                                          onClick={(e) => handleReactivate(subgroup, e)}
                                          className="h-6 w-6 p-0 text-emerald-600 hover:text-emerald-700 hover:bg-emerald-50"
                                          title="Reativar Subgrupo"
                                        >
                                          <CheckCircle2 className="h-3 w-3" />
                                        </Button>
                                      )}
                                    </>
                                  )}
                                </div>
                              </div>
                            ))}
                        </React.Fragment>
                      );
                    })}
                </React.Fragment>
              );
            })}
          </div>
        )}
      </div>

      {/* Drawer Create / Edit */}
      <MasterDataEditDrawer
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        title={
          editingNode
            ? `Editar ${editingNode.nodeType === "GROUP" ? "Grupo" : editingNode.nodeType === "CATEGORY" ? "Categoria" : "Subgrupo"}`
            : `Novo(a) ${nodeTypeToCreate === "GROUP" ? "Grupo" : nodeTypeToCreate === "CATEGORY" ? "Categoria" : "Subgrupo"}`
        }
        description={
          parentNode
            ? `Vinculado(a) ao nó pai: ${parentNode.name}`
            : "Cadastro de nó raiz na árvore de taxonomia comercial."
        }
        onSave={handleSave}
        isSaving={isSaving}
        canSave={canManage}
      >
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="cat-name" className="text-xs font-medium">
              Nome <span className="text-destructive">*</span>
            </Label>
            <Input
              id="cat-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Ex: Óculos, Armações, Solar..."
              className="h-8 text-xs"
              autoFocus
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="cat-code" className="text-xs font-medium">
              Código / Sigla Secundária
            </Label>
            <Input
              id="cat-code"
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="Ex: OCU, ARM, SOL..."
              className="h-8 text-xs font-mono uppercase"
            />
          </div>

          <div className="space-y-1.5">
            <Label htmlFor="cat-sort" className="text-xs font-medium">
              Ordem de Exibição
            </Label>
            <Input
              id="cat-sort"
              type="number"
              value={sortOrder}
              onChange={(e) => setSortOrder(Number(e.target.value))}
              placeholder="0"
              className="h-8 text-xs"
            />
          </div>

          {editingNode && (
            <div className="flex items-center gap-2 pt-2">
              <input
                type="checkbox"
                id="cat-active"
                checked={isActive}
                onChange={(e) => setIsActive(e.target.checked)}
                className="rounded border-input text-primary focus:ring-primary h-4 w-4"
              />
              <Label htmlFor="cat-active" className="text-xs font-medium cursor-pointer">
                Cadastro Ativo
              </Label>
            </div>
          )}
        </div>
      </MasterDataEditDrawer>

      {/* Delete or Inactivate Modal */}
      {modalTarget && (
        <DeleteOrInactivateModal
          open={modalOpen}
          onOpenChange={setModalOpen}
          entityName={modalTarget.nodeType === "GROUP" ? "Grupo" : modalTarget.nodeType === "CATEGORY" ? "Categoria" : "Subgrupo"}
          recordName={modalTarget.name}
          isInUse={modalTarget.usageCount > 0 || (modalTarget.children && modalTarget.children.length > 0)}
          onInactivate={handleExecuteInactivate}
          onDelete={handleExecuteDelete}
          isProcessing={modalProcessing}
          canManage={canManage}
        />
      )}

      {/* OCC 409 Conflict Dialog */}
      <ConcurrencyConflictDialog
        open={conflictOpen}
        onOpenChange={setConflictOpen}
        onReload={async () => {
          setDrawerOpen(false);
          await loadTree();
        }}
        message={conflictMessage}
      />
    </div>
  );
}
