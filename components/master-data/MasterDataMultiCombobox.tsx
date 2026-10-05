"use client";

import React, { useState, useEffect, useMemo } from "react";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import {
  QuickCreateDialog,
  QuickCreateEntity,
  QuickCreateContextProps
} from "./QuickCreateDialog";
import { usePermissions } from "@/hooks/usePermissions";
import {
  Check,
  Search,
  X,
  Plus,
  ChevronsUpDown,
  RefreshCw,
  AlertCircle
} from "lucide-react";
import { cn } from "@/lib/utils";

export interface MultiComboboxItem {
  id: string;
  label: string;
  code?: string | null;
  isActive?: boolean;
}

interface MasterDataMultiComboboxProps {
  // Regra crítica N:N:
  // value === undefined => não tocado (omitted)
  // value === [] => explicitamente esvaziado
  // value === [ids] => selecionados
  value?: string[] | undefined;
  onChange: (value: string[]) => void;
  loadOptions: (query: string) => Promise<MultiComboboxItem[]>;
  placeholder?: string;
  emptyText?: string;
  disabled?: boolean;
  readOnly?: boolean;
  className?: string;
  // Itens iniciais com label para renderizar chips sem esperar busca completa
  initialItems?: MultiComboboxItem[];
  // Quick Create
  quickCreateEntity?: QuickCreateEntity;
  quickCreateContext?: QuickCreateContextProps;
  canQuickCreate?: boolean;
  id?: string;
}

export const MasterDataMultiCombobox: React.FC<MasterDataMultiComboboxProps> = ({
  value,
  onChange,
  loadOptions,
  placeholder = "+ Adicionar item...",
  emptyText = "Nenhum resultado encontrado.",
  disabled = false,
  readOnly = false,
  className = "",
  initialItems = [],
  quickCreateEntity,
  quickCreateContext,
  canQuickCreate,
  id
}) => {
  const { can } = usePermissions();
  const hasManagePermission = canQuickCreate !== undefined
    ? canQuickCreate
    : (can("products.categories.manage") || can("products.create"));

  const [open, setOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState("");
  const [items, setItems] = useState<MultiComboboxItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [quickCreateOpen, setQuickCreateOpen] = useState(false);

  // Map of known items by ID to preserve labels
  const [knownItems, setKnownItems] = useState<Map<string, MultiComboboxItem>>(() => {
    const map = new Map<string, MultiComboboxItem>();
    initialItems.forEach((i) => map.set(i.id, i));
    return map;
  });

  // Selected array representation (value || [])
  const selectedIds = useMemo(() => value ?? [], [value]);

  // Debounced search
  useEffect(() => {
    if (!open) return;

    let isSubscribed = true;
    setLoading(true);
    setError(null);

    const timer = setTimeout(async () => {
      try {
        const results = await loadOptions(searchTerm);
        if (isSubscribed) {
          setItems(results);
          // Atualiza mapa de conhecidos
          setKnownItems((prev) => {
            const next = new Map(prev);
            results.forEach((r) => next.set(r.id, r));
            return next;
          });
        }
      } catch (err) {
        if (isSubscribed) {
          setError("Erro ao carregar opções.");
        }
      } finally {
        if (isSubscribed) {
          setLoading(false);
        }
      }
    }, 250);

    return () => {
      isSubscribed = false;
      clearTimeout(timer);
    };
  }, [open, searchTerm, loadOptions]);

  const handleToggle = (item: MultiComboboxItem) => {
    const isSelected = selectedIds.includes(item.id);
    let next: string[];

    if (isSelected) {
      next = selectedIds.filter((id) => id !== item.id);
    } else {
      // Regra: Não permitir vincular item inativo como nova associação
      if (item.isActive === false) return;
      next = [...selectedIds, item.id];
      setKnownItems((prev) => new Map(prev).set(item.id, item));
    }

    onChange(next);
  };

  const handleRemove = (idToRemove: string, e?: React.MouseEvent) => {
    e?.stopPropagation();
    onChange(selectedIds.filter((id) => id !== idToRemove));
  };

  const handleClearAll = (e: React.MouseEvent) => {
    e.stopPropagation();
    onChange([]);
  };

  const handleQuickCreateSuccess = (created: { id: string; label: string; code?: string | null }) => {
    const newItem: MultiComboboxItem = {
      id: created.id,
      label: created.label,
      code: created.code,
      isActive: true
    };
    setKnownItems((prev) => new Map(prev).set(newItem.id, newItem));
    setItems((prev) => [newItem, ...prev]);
    onChange([...selectedIds, newItem.id]);
  };

  if (readOnly) {
    if (selectedIds.length === 0) {
      return <span className="text-xs text-muted-foreground">—</span>;
    }
    return (
      <div id={id} className={cn("flex flex-wrap gap-1.5", className)}>
        {selectedIds.map((selectedId) => {
          const item = knownItems.get(selectedId);
          return (
            <Badge
              key={selectedId}
              variant="secondary"
              className="text-xs px-2 py-0.5 font-normal"
            >
              {item ? item.label : selectedId}
              {item?.isActive === false && (
                <span className="ml-1 text-[9.5px] text-amber-700 bg-amber-100 px-1 rounded">
                  Inativa
                </span>
              )}
            </Badge>
          );
        })}
      </div>
    );
  }

  return (
    <div id={id} className={cn("space-y-2", className)}>
      {/* Chips / Badges Display */}
      {selectedIds.length > 0 && (
        <div className="flex flex-wrap items-center gap-1.5 min-h-6">
          {selectedIds.map((selectedId) => {
            const item = knownItems.get(selectedId);
            return (
              <Badge
                key={selectedId}
                variant="secondary"
                className="text-xs px-2 py-0.5 font-medium flex items-center gap-1 bg-muted/80 text-foreground"
              >
                <span>{item ? item.label : selectedId}</span>
                {item?.code && (
                  <span className="font-mono text-[9px] text-muted-foreground">({item.code})</span>
                )}
                {item?.isActive === false && (
                  <span className="text-[9px] text-amber-700 bg-amber-100 px-1 rounded font-semibold">
                    Inativa
                  </span>
                )}
                {!disabled && (
                  <button
                    type="button"
                    onClick={(e) => handleRemove(selectedId, e)}
                    className="ml-0.5 rounded-full p-0.5 hover:bg-muted text-muted-foreground hover:text-foreground transition-colors"
                  >
                    <X className="h-3 w-3" />
                  </button>
                )}
              </Badge>
            );
          })}

          {!disabled && selectedIds.length > 1 && (
            <button
              type="button"
              onClick={handleClearAll}
              className="text-[11px] text-muted-foreground hover:text-destructive underline pl-1"
            >
              Limpar todos
            </button>
          )}
        </div>
      )}

      {/* Popover trigger button */}
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={disabled}
            className="h-8 px-2.5 text-xs font-normal justify-between w-full"
          >
            <span className="text-muted-foreground flex items-center gap-1.5">
              <Plus className="h-3.5 w-3.5" />
              {placeholder}
            </span>
            <ChevronsUpDown className="h-3.5 w-3.5 opacity-50 ml-1" />
          </Button>
        </PopoverTrigger>

        <PopoverContent 
          className="w-[var(--radix-popover-trigger-width)] min-w-[280px] p-0 shadow-xl border border-slate-200/90 rounded-xl bg-white text-slate-900 z-[100] overflow-hidden" 
          align="start"
          sideOffset={6}
        >
          <div className="p-2 border-b border-slate-100 bg-slate-50/70">
            <div className="flex items-center gap-2 px-2 py-1 rounded-md bg-muted/40 border border-input">
              <Search className="h-3.5 w-3.5 text-muted-foreground shrink-0" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Pesquisar..."
                className="w-full bg-transparent text-xs text-foreground placeholder:text-muted-foreground focus:outline-none"
                autoFocus
              />
              {searchTerm && (
                <button
                  type="button"
                  onClick={() => setSearchTerm("")}
                  className="text-muted-foreground hover:text-foreground"
                >
                  <X className="h-3 w-3" />
                </button>
              )}
            </div>
          </div>

          <div className="max-h-[220px] overflow-y-auto p-1 text-xs">
            {loading ? (
              <div className="space-y-1 p-2">
                <Skeleton className="h-6 w-full rounded" />
                <Skeleton className="h-6 w-3/4 rounded" />
              </div>
            ) : items.length === 0 ? (
              <div className="py-7 px-4 text-center text-xs font-medium text-slate-500">
                {emptyText || "Nenhum registro encontrado"}
              </div>
            ) : (
              <div className="space-y-0.5">
                {items.map((item) => {
                  const isSelected = selectedIds.includes(item.id);
                  const isInactive = item.isActive === false;

                  return (
                    <div
                      key={item.id}
                      onClick={() => handleToggle(item)}
                      className={cn(
                        "flex items-center justify-between px-2.5 py-2 rounded-lg cursor-pointer select-none transition-colors",
                        isSelected
                          ? "bg-slate-100 text-slate-900 font-semibold"
                          : "hover:bg-slate-50 text-slate-700",
                        isInactive && !isSelected && "opacity-50 cursor-not-allowed bg-slate-50/50"
                      )}
                    >
                      <div className="flex items-center gap-2 truncate">
                        <span className="truncate text-xs">{item.label}</span>
                        {item.code && (
                          <span className="font-mono text-[10px] text-slate-400 bg-slate-100 px-1 py-0.5 rounded">
                            {item.code}
                          </span>
                        )}
                        {isInactive && (
                          <Badge variant="outline" className="text-[9px] px-1 py-0 text-amber-700 bg-amber-50 border-amber-200">
                            Inativa
                          </Badge>
                        )}
                      </div>

                      {isSelected && <Check className="h-3.5 w-3.5 text-primary shrink-0 ml-1" />}
                    </div>
                  );
                })}
              </div>
            )}
          </div>

          {/* Quick Create contextual footer */}
          {quickCreateEntity && hasManagePermission && (
            <div className="p-1 border-t border-border bg-muted/20">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => {
                  setOpen(false);
                  setQuickCreateOpen(true);
                }}
                className="w-full justify-start h-7 px-2 text-xs font-medium text-primary hover:text-primary hover:bg-primary/10 gap-1.5"
              >
                <Plus className="h-3.5 w-3.5" />
                {searchTerm.trim()
                  ? `Criar "${searchTerm.trim()}"`
                  : "Criar novo registro"}
              </Button>
            </div>
          )}
        </PopoverContent>
      </Popover>

      {/* Contextual Quick Create Modal */}
      {quickCreateEntity && (
        <QuickCreateDialog
          open={quickCreateOpen}
          onOpenChange={setQuickCreateOpen}
          entity={quickCreateEntity}
          initialName={searchTerm.trim()}
          context={quickCreateContext}
          onSuccess={handleQuickCreateSuccess}
        />
      )}
    </div>
  );
};
