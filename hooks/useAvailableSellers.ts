import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";

interface Seller {
  id: string;
  name: string;
  status: string;
}

export function useAvailableSellers() {
  return useQuery({
    queryKey: ["sellers", "available"],
    queryFn: async () => {
      return apiFetch<{ items: Seller[] }>(`/api/seller-profiles/available`);
    },
    enabled: true,
    staleTime: 5 * 60 * 1000,
  });
}
