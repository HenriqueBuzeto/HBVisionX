"use client";

import React, { useState } from "react";
import { Check, ChevronsUpDown, Search } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { useFrameCatalogSearch } from "@/hooks/useFrameCatalogSearch";

interface FrameCatalogSelectProps {
  value: { productId: string; variantId: string } | null;
  onChange: (value: { productId: string; variantId: string } | null) => void;
}

export function FrameCatalogSelect({ value, onChange }: FrameCatalogSelectProps) {
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState("");

  const { data, isLoading, isError } = useFrameCatalogSearch(search);
  const products = data?.items || [];
  
  // Flatten products into variants for easier selection
  const frames = products.flatMap(p => 
    p.variants.map(v => ({
      productId: p.id,
      variantId: v.id,
      brand: p.brand,
      model: p.model,
      reference: p.reference,
      sku: v.sku,
      color: v.color || v.attributes?.color,
      shape: p.category // or similar
    }))
  );

  const selectedFrame = frames?.find((c) => c.productId === value?.productId && c.variantId === value?.variantId);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          variant="outline"
          role="combobox"
          aria-expanded={open}
          className="w-full justify-between h-auto py-3"
        >
          {selectedFrame ? (
            <div className="flex flex-col items-start leading-none text-left">
              <span className="font-medium">{selectedFrame.brand} - {selectedFrame.model}</span>
              <span className="text-xs text-muted-foreground mt-1">Ref: {selectedFrame.reference} | SKU: {selectedFrame.sku} | Cor: {selectedFrame.color}</span>
            </div>
          ) : (
            <div className="flex items-center text-muted-foreground">
              <Search className="mr-2 h-4 w-4" />
              <span>Buscar no Catálogo...</span>
            </div>
          )}
          <ChevronsUpDown className="ml-2 h-4 w-4 shrink-0 opacity-50" />
        </Button>
      </PopoverTrigger>
      <PopoverContent className="w-[450px] p-0" align="start">
        <Command>
          <CommandInput 
            placeholder="Buscar por marca, modelo ou SKU..." 
            value={search}
            onValueChange={setSearch}
          />
          <CommandList>
            <CommandEmpty>
              {isLoading ? "Buscando..." : isError ? "Erro ao carregar catálogo." : search.length < 3 ? "Digite 3 ou mais caracteres..." : "Nenhuma armação encontrada."}
            </CommandEmpty>
            <CommandGroup>
              {frames.map((frame) => (
                <CommandItem
                  key={`${frame.productId}-${frame.variantId}`}
                  value={`${frame.brand} ${frame.model} ${frame.sku}`}
                  onSelect={() => {
                    onChange({ productId: frame.productId, variantId: frame.variantId });
                    setOpen(false);
                  }}
                  className="py-3"
                >
                  <Check
                    className={cn(
                      "mr-2 h-4 w-4 flex-shrink-0",
                      value?.productId === frame.productId && value?.variantId === frame.variantId ? "opacity-100" : "opacity-0"
                    )}
                  />
                  <div className="flex flex-col gap-1">
                    <span className="font-medium">{frame.brand} - {frame.model}</span>
                    <div className="flex gap-3 text-xs text-muted-foreground">
                      <span>Ref: {frame.reference}</span>
                      <span>SKU: {frame.sku}</span>
                      <span>Cor: {frame.color}</span>
                    </div>
                  </div>
                </CommandItem>
              ))}
            </CommandGroup>
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}
