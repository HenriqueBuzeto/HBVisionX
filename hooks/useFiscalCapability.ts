import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";

export interface FiscalCapability {
  fiscalEnabled: boolean;
  nfceEmissionAvailable: boolean;
}

export function useFiscalCapability() {
  return useQuery<FiscalCapability>({
    queryKey: ["fiscal-capability"],
    queryFn: async () => {
      try {
        const response = await apiFetch<{ data: FiscalCapability }>("/api/auth/capabilities");
        return response.data;
      } catch (error) {
        console.error("Erro ao buscar capabilities fiscais:", error);
        return {
          fiscalEnabled: false,
          nfceEmissionAvailable: false
        };
      }
    },
    staleTime: 5 * 60 * 1000, // 5 minutes
    retry: 1
  });
}
