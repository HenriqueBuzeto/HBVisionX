"use client";

import React, { useState } from "react";
import { Check, ChevronsUpDown } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/button";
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
import { useAvailableSellers } from "@/hooks/useAvailableSellers";

interface SellerSelectProps {
  value: string | null;
  onChange: (value: string | null) => void;
  disabled?: boolean;
}

export function SellerSelect({ value, onChange, disabled }: SellerSelectProps) {
  const [open, setOpen] = useState(false);

  const { data, isLoading, isError } = useAvailableSellers();
  const sellers = data?.items || [];

  const selectedSeller = sellers?.find((c) => c.id === value);

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          variant="outline"
          role="combobox"
          aria-expanded={open}
          className="w-full justify-between"
          disabled={disabled}
        >
          {selectedSeller ? selectedSeller.name : "Selecione o vendedor..."}
          <ChevronsUpDown className="ml-2 h-4 w-4 shrink-0 opacity-50" />
        </Button>
      </PopoverTrigger>
      <PopoverContent className="w-[300px] p-0" align="start">
        <Command>
          <CommandInput placeholder="Buscar vendedor..." />
          <CommandList>
            <CommandEmpty>
              {isLoading ? "Buscando..." : isError ? "Erro ao carregar vendedores." : "Nenhum vendedor encontrado."}
            </CommandEmpty>
            <CommandGroup>
              <CommandItem
                value="Nenhum"
                onSelect={() => {
                  onChange(null);
                  setOpen(false);
                }}
              >
                <Check
                  className={cn(
                    "mr-2 h-4 w-4",
                    value === null ? "opacity-100" : "opacity-0"
                  )}
                />
                Nenhum (Sem vendedor)
              </CommandItem>
              {sellers.map((seller) => (
                <CommandItem
                  key={seller.id}
                  value={seller.name}
                  onSelect={() => {
                    onChange(seller.id);
                    setOpen(false);
                  }}
                >
                  <Check
                    className={cn(
                      "mr-2 h-4 w-4",
                      value === seller.id ? "opacity-100" : "opacity-0"
                    )}
                  />
                  {seller.name}
                </CommandItem>
              ))}
            </CommandGroup>
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}
