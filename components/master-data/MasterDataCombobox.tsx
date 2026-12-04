"use client";

import React, { useState, useEffect, useRef, useMemo } from "react";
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
  ChevronsUpDown,
  Search,
  X,
  Plus,
  RefreshCw,
  AlertCircle
} from "lucide-react";
import { cn } from "@/lib/utils";

export interface MasterDataItem {
  id: string;
  label: string;
  code?: string | null;
  isActive?: boolean;
  data?: any;
}

interface MasterDataComboboxProps {
  value?: string | null;
  onChange: (value: string | null, item?: MasterDataItem | null) => void;
  loadOptions: (query: string) => Promise<MasterDataItem[]>;
  placeholder?: string;
  emptyText?: string;
  disabled?: boolean;
  readOnly?: boolean;
  required?: boolean;
  className?: string;
  // Regra crítica de inativo histórico:
  selectedItemFallback?: {
    id: string;
    label: string;
    code?: string | null;
    isActive?: boolean;
  } | null;
  // Quick Create:
  quickCreateEntity?: QuickCreateEntity;
  quickCreateContext?: QuickCreateContextProps;
  // Permission key override (default: products.categories.manage or products.create)
  canQuickCreate?: boolean;
  id?: string;
}

export const MasterDataCombobox: React.FC<MasterDataComboboxProps> = ({
  value,
  onChange,
  loadOptions,
  placeholder = "Selecione...",
  emptyText = "Nenhum resultado encontrado.",
  disabled = false,
  readOnly = false,
  required = false,
  className = "",
  selectedItemFallback = null,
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
  const [items, setItems] = useState<MasterDataItem[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Quick Create Modal State
  const [quickCreateOpen, setQuickCreateOpen] = useState(false);

  // Local cache of selected item details to prevent label loss
  const [selectedDetails, setSelectedDetails] = useState<MasterDataItem | null>(
    selectedItemFallback || null
  );

  // Load options immediately on open and debounced on search change
  useEffect(() => {
    if (!open) return;

    let isSubscribed = true;
    setLoading(true);
    setError(null);

    // If there is a search term, debounce 200ms; if empty (immediate click), run immediately
    const delay = searchTerm.trim().length > 0 ? 200 : 0;

    const timer = setTimeout(async () => {
      try {
        const results = await loadOptions(searchTerm);
        if (isSubscribed) {
          setItems(results);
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
    }, delay);

    return () => {
      isSubscribed = false;
      clearTimeout(timer);
    };
  }, [open, searchTerm, loadOptions]);

  // Sync selected details with fallback or found item
  useEffect(() => {
    if (selectedItemFallback && selectedItemFallback.id === value) {
      setSelectedDetails(selectedItemFallback);
    }
  }, [value, selectedItemFallback]);

  // Find currently active item
  const currentItem = useMemo(() => {
    if (!value) return null;
    const foundInList = items.find((i) => i.id === value);
    if (foundInList) return foundInList;
    if (selectedDetails && selectedDetails.id === value) return selectedDetails;
    if (selectedItemFallback && selectedItemFallback.id === value) return selectedItemFallback;
    return null;
  }, [value, items, selectedDetails, selectedItemFallback]);

  const handleSelect = (item: MasterDataItem) => {
    // Regra: Não permitir selecionar item inativo como NOVO vínculo
    if (item.isActive === false && item.id !== value) {
      return;
    }

    setSelectedDetails(item);
    onChange(item.id, item);
    setOpen(false);
  };

  const handleClear = (e: React.MouseEvent) => {
    e.stopPropagation();
    setSelectedDetails(null);
    onChange(null, null);
  };

  const handleQuickCreateSuccess = (created: { id: string; label: string; code?: string | null }) => {
    const newItem: MasterDataItem = {
      id: created.id,
      label: created.label,
      code: created.code,
      isActive: true
    };
    setSelectedDetails(newItem);
    setItems((prev) => [newItem, ...prev]);
    onChange(created.id, newItem);
  };

  if (readOnly) {
    return (
      <div
        id={id}
        className={cn(
          "flex h-8 items-center justify-between rounded-md border border-input bg-muted/30 px-2.5 text-xs text-foreground",
          className
        )}
      >
        <span className="truncate">
          {currentItem ? (
            <>
              {currentItem.label}
              {currentItem.code && (
                <span className="ml-1.5 font-mono text-[10px] text-muted-foreground">
                  ({currentItem.code})
                </span>
              )}
              {currentItem.isActive === false && (
                <Badge variant="secondary" className="ml-1.5 px-1 py-0 text-[10px] text-amber-700 bg-amber-100">
                  Inativa
                </Badge>
              )}
            </>
          ) : (
            <span className="text-muted-foreground">—</span>
          )}
        </span>
      </div>
    );
  }

  return (
    <div className={cn("relative w-full flex items-center gap-1.5", className)}>
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <div
            id={id}
            role="combobox"
            aria-expanded={open}
            aria-required={required}
            tabIndex={disabled ? -1 : 0}
            onClick={() => {
              if (!disabled) setOpen((prev) => !prev);
            }}
            onKeyDown={(e) => {
              if (!disabled && (e.key === "Enter" || e.key === " " || e.key === "ArrowDown")) {
                e.preventDefault();
                setOpen(true);
              }
            }}
            className={cn(
              "flex h-9 w-full cursor-pointer items-center justify-between rounded-lg border border-input bg-white px-3 py-1.5 text-xs font-normal shadow-sm transition-all hover:bg-slate-50 hover:border-slate-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring select-none",
              !value && "text-muted-foreground",
              disabled && "cursor-not-allowed opacity-60 bg-muted/40 hover:bg-muted/40 hover:border-input"
            )}
          >
            <div className="flex items-center gap-1.5 truncate">
              {currentItem ? (
                <>
                  <span className="truncate text-foreground font-medium">{currentItem.label}</span>
                  {currentItem.code && (
                    <Badge variant="outline" className="px-1 py-0 text-[9.5px] font-mono text-muted-foreground h-4">
                      {currentItem.code}
                    </Badge>
                  )}
                  {currentItem.isActive === false && (
                    <Badge variant="secondary" className="px-1 py-0 text-[9.5px] font-semibold text-amber-700 bg-amber-100/90 dark:text-amber-300 dark:bg-amber-950/60 h-4">
                      Inativa
                    </Badge>
                  )}
                </>
              ) : (
                <span className="text-muted-foreground">{placeholder}</span>
              )}
            </div>

            <div className="flex items-center gap-1 shrink-0 ml-1.5 text-slate-400">
              <ChevronsUpDown className="h-3.5 w-3.5 opacity-60" />
            </div>
          </div>
        </PopoverTrigger>

        {/* Botão Limpar (X) externo estilo B15 */}
        {value && !disabled && (
          <button
            type="button"
            onClick={handleClear}
            className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-slate-100 hover:bg-slate-200 text-slate-500 hover:text-slate-800 transition-colors shadow-2xs"
            title="Limpar seleção"
          >
            <X className="h-3.5 w-3.5" />
          </button>
        )}

        {/* Botão Novo Registro (+) externo estilo B15 */}
        {quickCreateEntity && hasManagePermission && !disabled && (
          <button
            type="button"
            onClick={() => setQuickCreateOpen(true)}
            className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-slate-800 hover:bg-slate-900 text-white transition-colors shadow-2xs"
            title={`Cadastrar novo ${quickCreateEntity}`}
          >
            <Plus className="h-3.5 w-3.5" />
          </button>
        )}

        <PopoverContent 
          className="w-[var(--radix-popover-trigger-width)] min-w-[280px] p-0 shadow-xl border border-slate-200/90 rounded-xl bg-white text-slate-900 z-[100] overflow-hidden" 
          align="start"
          sideOffset={6}
        >
          <div className="p-2 border-b border-slate-100 bg-slate-50/70">
            <div className="flex items-center gap-2 px-2.5 py-1.5 rounded-lg bg-white border border-slate-200 shadow-2xs focus-within:border-slate-400 focus-within:ring-1 focus-within:ring-slate-300 transition-all">
              <Search className="h-3.5 w-3.5 text-slate-400 shrink-0" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Pesquisar..."
                className="w-full bg-transparent text-xs text-slate-800 placeholder:text-slate-400 focus:outline-none"
                autoFocus
              />
              {searchTerm && (
                <button
                  type="button"
                  onClick={() => setSearchTerm("")}
                  className="text-slate-400 hover:text-slate-700"
                >
                  <X className="h-3 w-3" />
                </button>
              )}
            </div>
          </div>

          <div className="max-h-[220px] overflow-y-auto p-1.5 text-xs bg-white">
            {loading ? (
              <div className="space-y-1.5 p-2">
                <Skeleton className="h-6 w-full rounded-md bg-slate-100" />
                <Skeleton className="h-6 w-3/4 rounded-md bg-slate-100" />
                <Skeleton className="h-6 w-5/6 rounded-md bg-slate-100" />
              </div>
            ) : items.length === 0 ? (
              <div className="flex flex-col items-center justify-center py-7 px-4 text-center">
                <span className="text-xs font-medium text-slate-500">
                  {emptyText || "Nenhum registro encontrado"}
                </span>
                {quickCreateEntity && hasManagePermission && (
                  <span className="mt-1 text-[11px] text-slate-400">
                    Utilize o botão <strong className="font-semibold text-slate-700">+</strong> abaixo para cadastrar
                  </span>
                )}
              </div>
            ) : (
              <div className="space-y-0.5">
                {/* Se o item atualmente selecionado for inativo histórico e não veio na busca ativa */}
                {currentItem && currentItem.isActive === false && !items.some(i => i.id === currentItem.id) && (
                  <div
                    key={currentItem.id}
                    className="flex items-center justify-between px-2 py-1.5 rounded-sm bg-amber-500/10 text-xs opacity-90 cursor-default"
                  >
                    <div className="flex items-center gap-1.5 truncate">
                      <span className="font-semibold">{currentItem.label}</span>
                      {currentItem.code && (
                        <span className="font-mono text-[10px] text-muted-foreground">({currentItem.code})</span>
                      )}
                      <Badge variant="outline" className="text-[9px] px-1 py-0 text-amber-700 bg-amber-100">
                        Inativa Atual
                      </Badge>
                    </div>
                    <Check className="h-3.5 w-3.5 text-primary shrink-0 ml-1" />
                  </div>
                )}

                {items.map((item) => {
                  const isSelected = item.id === value;
                  const isInactive = item.isActive === false;

                  return (
                    <div
                      key={item.id}
                      onClick={() => handleSelect(item)}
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
            <div className="p-1.5 border-t border-slate-100 bg-slate-50/70">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => {
                  setOpen(false);
                  setQuickCreateOpen(true);
                }}
                className="w-full justify-start h-8 px-2.5 text-xs font-semibold text-primary hover:text-primary hover:bg-white shadow-2xs gap-1.5 rounded-lg border border-transparent hover:border-slate-200 transition-all"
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
