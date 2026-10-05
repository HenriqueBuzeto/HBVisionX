"use client";

import { useEffect, useState } from "react";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { apiFetch } from "@/lib/apiFetch";

interface AvailableSeller {
  id: string;
  userId: string;
  name: string;
  status: string;
}

interface SellerSelectProps {
  value: string;
  onValueChange: (value: string) => void;
  disabled?: boolean;
  showAllOption?: boolean;
}

export function SellerSelect({ value, onValueChange, disabled, showAllOption }: SellerSelectProps) {
  const [sellers, setSellers] = useState<AvailableSeller[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const fetchSellers = async () => {
      try {
        setLoading(true);
        const data = await apiFetch<{ items: AvailableSeller[] }>("/api/seller-profiles/available");
        if (!cancelled && data?.items) {
          setSellers(data.items);
        }
      } catch (err) {
        console.error("Failed to load sellers", err);
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };
    fetchSellers();
    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <Select value={value} onValueChange={onValueChange} disabled={disabled || loading}>
      <SelectTrigger>
        <SelectValue placeholder={loading ? "Carregando..." : "Selecione um Vendedor"} />
      </SelectTrigger>
      <SelectContent>
        {showAllOption && <SelectItem value="all">Todos os Vendedores</SelectItem>}
        {sellers.map((seller) => (
          <SelectItem key={seller.id} value={seller.id}>
            {seller.name}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
