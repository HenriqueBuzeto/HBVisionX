import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { useDebounce } from "./useDebounce";

interface ProductVariant {
  id: string;
  sku: string;
  color?: string;
  attributes?: Record<string, string>;
}

interface Product {
  id: string;
  brand: string;
  model: string;
  reference: string;
  category: string;
  variants: ProductVariant[];
}

export function useFrameCatalogSearch(searchTerm: string) {
  const debouncedSearch = useDebounce(searchTerm, 400);

  return useQuery({
    queryKey: ["products", "frames", "search", debouncedSearch],
    queryFn: async () => {
      if (!debouncedSearch || debouncedSearch.length < 3) return { items: [] };
      return apiFetch<{ items: Product[] }>(`/api/cadastros/produtos?search=${encodeURIComponent(debouncedSearch)}&category=FRAME`);
    },
    enabled: true,
  });
}
