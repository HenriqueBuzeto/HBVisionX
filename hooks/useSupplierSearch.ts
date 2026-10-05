import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { useDebounce } from "./useDebounce";

interface Supplier {
  id: string;
  name: string;
  document?: string;
}

export function useSupplierSearch(searchTerm: string) {
  const debouncedSearch = useDebounce(searchTerm, 300);

  return useQuery({
    queryKey: ["suppliers", "search", debouncedSearch],
    queryFn: async () => {
      if (!debouncedSearch || debouncedSearch.length < 2) return { items: [] };
      return apiFetch<{ items: Supplier[] }>(`/api/financial/suppliers?search=${encodeURIComponent(debouncedSearch)}`);
    },
    enabled: true,
  });
}
