import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { useDebounce } from "./useDebounce"; // Will create this

interface Customer {
  id: string;
  name: string;
  document: string;
  phone?: string;
}

export function useCustomerSearch(searchTerm: string) {
  const debouncedSearch = useDebounce(searchTerm, 300);

  return useQuery({
    queryKey: ["customers", "search", debouncedSearch],
    queryFn: async () => {
      if (!debouncedSearch || debouncedSearch.length < 3) return { items: [] };
      return apiFetch<{ items: Customer[] }>(`/api/cadastros/clientes?search=${encodeURIComponent(debouncedSearch)}`);
    },
    enabled: true,
  });
}
