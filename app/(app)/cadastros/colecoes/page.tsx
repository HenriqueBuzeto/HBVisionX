"use client";

import React, { useState, useEffect } from "react";
import {
  masterDataApi,
  ProductCollectionAdminDto,
  CreateProductCollectionRequest,
  UpdateProductCollectionRequest
} from "@/services/masterDataApi";
import { usePermissions } from "@/hooks/usePermissions";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import { Label } from "@/components/ui/label";
import { MasterDataEditDrawer } from "@/components/master-data/MasterDataEditDrawer";
import { DeleteOrInactivateModal } from "@/components/master-data/DeleteOrInactivateModal";
import { getFriendlyErrorMessage } from "@/lib/masterDataErrors";
import { toast } from "sonner";
import {
  Sparkles,
  Plus,
  Edit2,
  Trash2,
  Search,
  RefreshCw
} from "lucide-react";
import { cn } from "@/lib/utils";

export default function ColecoesPage() {
  const { can } = usePermissions();
  const canManage = can("products.categories.manage");

  const [collections, setCollections] = useState<ProductCollectionAdminDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState("");

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [editingCollection, setEditingCollection] = useState<ProductCollectionAdminDto | null>(null);
  const [name, setName] = useState("");
  const [isSaving, setIsSaving] = useState(false);

  const [deleteTarget, setDeleteTarget] = useState<ProductCollectionAdminDto | null>(null);
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);

  const loadCollections = async () => {
    setLoading(true);
    try {
      const res = await masterDataApi.collections.list({
        q: search.trim() || undefined,
        pageSize: 100
      });
      setCollections(res.items);
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err, "Erro ao carregar coleções."));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadCollections();
  }, [search]);

  const handleOpenCreate = () => {
    setEditingCollection(null);
    setName("");
    setDrawerOpen(true);
  };

  const handleOpenEdit = (col: ProductCollectionAdminDto) => {
    setEditingCollection(col);
    setName(col.name);
    setDrawerOpen(true);
  };

  const handleSave = async () => {
    if (!name.trim()) {
      toast.error("O nome da coleção é obrigatório.");
      return;
    }

    setIsSaving(true);
    try {
      if (editingCollection) {
        await masterDataApi.collections.update(editingCollection.id, {
          name: name.trim()
        });
        toast.success("Coleção atualizada com sucesso.");
      } else {
        await masterDataApi.collections.create({
          name: name.trim()
        });
        toast.success("Coleção criada com sucesso.");
      }
      setDrawerOpen(false);
      await loadCollections();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleOpenDelete = (col: ProductCollectionAdminDto) => {
    setDeleteTarget(col);
    setDeleteModalOpen(true);
  };

  const handleDelete = async () => {
    if (!deleteTarget) return;
    setIsDeleting(true);
    try {
      await masterDataApi.collections.delete(deleteTarget.id);
      toast.success("Coleção excluída com sucesso.");
      await loadCollections();
    } catch (err) {
      toast.error(getFriendlyErrorMessage(err));
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <div className="flex-1 space-y-4 p-4 md:p-6 bg-background">
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 border-b border-border pb-4">
        <div>
          <div className="flex items-center gap-2">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/10 text-primary">
              <Sparkles className="h-4 w-4" />
            </div>
            <h1 className="text-lg font-bold text-foreground tracking-tight">
              Coleções
            </h1>
          </div>
          <p className="text-xs text-muted-foreground mt-0.5">
            Agrupamentos sazonais e temáticos de produtos ópticos
          </p>
        </div>

        {canManage && (
          <Button
            type="button"
            size="sm"
            onClick={handleOpenCreate}
            className="h-8 text-xs gap-1.5 shadow-sm"
          >
            <Plus className="h-3.5 w-3.5" />
            Nova Coleção
          </Button>
        )}
      </div>

      {/* Toolbar */}
      <div className="flex items-center justify-between gap-2.5 bg-card border border-border rounded-lg p-2 shadow-xs">
        <div className="relative w-full sm:w-80">
          <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-muted-foreground" />
          <Input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Pesquisar coleção por nome..."
            className="h-8 pl-8 text-xs bg-background"
          />
        </div>

        <Button
          type="button"
          variant="ghost"
          size="sm"
          onClick={loadCollections}
          disabled={loading}
          className="h-8 px-2 text-xs text-muted-foreground hover:text-foreground"
          title="Recarregar"
        >
          <RefreshCw className={cn("h-3.5 w-3.5", loading && "animate-spin")} />
        </Button>
      </div>

      {/* Table */}
      <div className="border border-border rounded-lg bg-card shadow-xs overflow-hidden">
        <div className="grid grid-cols-12 gap-2 bg-muted/40 px-4 py-2.5 text-[11px] font-semibold text-muted-foreground border-b border-border">
          <div className="col-span-8">Nome da Coleção</div>
          <div className="col-span-2 text-center">Produtos Vinculados</div>
          <div className="col-span-2 text-right">Ações</div>
        </div>

        {loading ? (
          <div className="p-4 space-y-2">
            <Skeleton className="h-9 w-full rounded" />
            <Skeleton className="h-9 w-full rounded" />
            <Skeleton className="h-9 w-full rounded" />
          </div>
        ) : collections.length === 0 ? (
          <div className="p-8 text-center text-xs text-muted-foreground">
            Nenhuma coleção cadastrada.
            {canManage && (
              <div className="mt-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={handleOpenCreate}
                  className="h-7 text-xs"
                >
                  Criar primeira coleção
                </Button>
              </div>
            )}
          </div>
        ) : (
          <div className="divide-y divide-border/60">
            {collections.map((col) => (
              <div
                key={col.id}
                className="grid grid-cols-12 gap-2 px-4 py-2.5 items-center hover:bg-muted/30 transition-colors text-xs text-foreground"
              >
                <div className="col-span-8 font-medium">
                  {col.name}
                </div>
                <div className="col-span-2 text-center text-muted-foreground font-mono text-xs">
                  {col.usageCount}
                </div>
                <div className="col-span-2 flex items-center justify-end gap-1">
                  {canManage && (
                    <>
                      <Button
                        type="button"
                        variant="ghost"
                        size="sm"
                        onClick={() => handleOpenEdit(col)}
                        className="h-7 w-7 p-0 text-muted-foreground hover:text-foreground"
                        title="Editar Coleção"
                      >
                        <Edit2 className="h-3 w-3" />
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        size="sm"
                        onClick={() => handleOpenDelete(col)}
                        className="h-7 w-7 p-0 text-muted-foreground hover:text-destructive"
                        title="Excluir Coleção"
                      >
                        <Trash2 className="h-3 w-3" />
                      </Button>
                    </>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Drawer Create / Edit */}
      <MasterDataEditDrawer
        open={drawerOpen}
        onOpenChange={setDrawerOpen}
        title={editingCollection ? "Editar Coleção" : "Nova Coleção"}
        description="Agrupamento comercial de produtos por campanha ou coleção."
        onSave={handleSave}
        isSaving={isSaving}
        canSave={canManage}
      >
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="col-name" className="text-xs font-medium">
              Nome da Coleção <span className="text-destructive">*</span>
            </Label>
            <Input
              id="col-name"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="Ex: Verão 2026, Linha Ouro..."
              className="h-8 text-xs"
              autoFocus
            />
          </div>
        </div>
      </MasterDataEditDrawer>

      {/* Delete Modal */}
      {deleteTarget && (
        <DeleteOrInactivateModal
          open={deleteModalOpen}
          onOpenChange={setDeleteModalOpen}
          entityName="Coleção"
          recordName={deleteTarget.name}
          isInUse={deleteTarget.usageCount > 0}
          onInactivate={() => setDeleteModalOpen(false)}
          onDelete={handleDelete}
          isProcessing={isDeleting}
          canManage={canManage}
        />
      )}
    </div>
  );
}
