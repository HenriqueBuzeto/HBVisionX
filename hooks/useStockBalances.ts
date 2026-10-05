import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";

export type StockBalance = {
  productId: string;
  productVariantId?: string | null;
  branchId: string;
  warehouseId: string;
  physicalQuantity: number;
  reservedQuantity: number;
  blockedQuantity: number;
  quarantineQuantity: number;
  availableQuantity: number;
  status: string;
};

export type StockBalanceFilter = {
  branchId: string;
  warehouseId: string;
  productId: string;
  productVariantId?: string;
};

export function useStockBalance(filters: Partial<StockBalanceFilter>, enabled: boolean) {
  return useQuery<StockBalance>({
    queryKey: ["stock-balance", filters],
    queryFn: async () => {
      // The API should ideally return the specific balance or null
      // Assuming GET /api/stock/balances returns a list or an object
      const res = await apiFetch<any>("/api/stock/balances", {
        query: filters as Record<string, string>
      });
      
      if (res && res.items && res.items.length > 0) {
        return res.items[0] as StockBalance;
      }
      
      // Se não houver saldo anterior, o banco de dados tem 0
      return {
        productId: filters.productId ?? "",
        branchId: filters.branchId ?? "",
        warehouseId: filters.warehouseId ?? "",
        physicalQuantity: 0,
        reservedQuantity: 0,
        blockedQuantity: 0,
        quarantineQuantity: 0,
        availableQuantity: 0,
        status: "active"
      };
    },
    enabled: enabled && !!filters.productId && !!filters.branchId && !!filters.warehouseId,
    staleTime: 0, // We want the most up-to-date balance when opening the adjustment form
  });
}
