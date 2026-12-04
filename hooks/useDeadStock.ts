import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

export interface RedistributionOpportunity {
  targetBranchId: string;
  targetBranchName: string;
  targetCnpj: string;
  isSameCompany: boolean;
  targetAvailableQuantity: number;
  targetMinimumStock: number;
  targetSalesLast30Days: number;
  suggestedTransferQuantity: number;
  justification: string;
  legalClassification: string;
}

export interface DeadStockItem extends Record<string, unknown> {
  productId: string;
  productName: string;
  productSku?: string;
  productType: string;
  brandId?: string;
  brandName?: string;
  categoryId?: string;
  categoryName?: string;
  branchId: string;
  branchName: string;
  warehouseId?: string;
  warehouseName?: string;
  currentPhysical: number;
  reservedQuantity: number;
  blockedQuantity: number;
  quarantineQuantity: number;
  availableQuantity: number;
  firstReceivedAt?: string;
  lastReceivedAt?: string;
  lastMovementAt?: string;
  lastSaleAt?: string;
  daysSinceLastSale?: number;
  daysSinceLastMovement?: number;
  daysInInventory: number;
  neverSold: boolean;
  unitCost?: number;
  totalCost?: number;
  price?: number;
  totalPrice?: number;
  situation: string;
  situationLabel: string;
  ageRange: string;
  minimumStock: number;
  maximumStock: number;
  excessQuantity: number;
  redistributionOpportunities: RedistributionOpportunity[];
}

export interface DeadStockKpis {
  totalWithoutSales90Days: number;
  totalNeverSold: number;
  totalOver180Days: number;
  totalCapitalTiedUp?: number;
  totalExcessProducts: number;
  totalRedistributionOpportunities: number;
}

export interface RequestRedistributionInput {
  productId: string;
  sourceBranchId: string;
  targetBranchId: string;
  quantity: number;
  justification?: string;
}

export function useDeadStock(params: {
  branchId?: string;
  brandId?: string;
  categoryId?: string;
  ageRange?: string;
  situation?: string;
  search?: string;
  onlyWithStock?: boolean;
}) {
  const queryClient = useQueryClient();

  const queryKey = ["stock", "deadstock", params];
  const kpisQueryKey = ["stock", "deadstock", "kpis", params.branchId];

  const itemsQuery = useQuery<DeadStockItem[]>({
    queryKey,
    queryFn: async () => {
      const sp = new URLSearchParams();
      if (params.branchId) sp.set("branchId", params.branchId);
      if (params.brandId) sp.set("brandId", params.brandId);
      if (params.categoryId) sp.set("categoryId", params.categoryId);
      if (params.ageRange && params.ageRange !== "ALL") sp.set("ageRange", params.ageRange);
      if (params.situation && params.situation !== "ALL") sp.set("situation", params.situation);
      if (params.search) sp.set("search", params.search);
      if (params.onlyWithStock !== undefined) sp.set("onlyWithStock", String(params.onlyWithStock));

      const res = await fetch(`/api/stock/deadstock?${sp.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar produtos parados");
      return res.json();
    },
  });

  const kpisQuery = useQuery<DeadStockKpis>({
    queryKey: kpisQueryKey,
    queryFn: async () => {
      const sp = new URLSearchParams();
      if (params.branchId) sp.set("branchId", params.branchId);
      const res = await fetch(`/api/stock/deadstock/kpis?${sp.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar KPIs de produtos parados");
      return res.json();
    },
  });

  const redistributeMutation = useMutation({
    mutationFn: async (input: RequestRedistributionInput) => {
      const res = await fetch("/api/stock/deadstock/redistribute", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(input),
      });
      if (!res.ok) {
        const error = await res.json().catch(() => ({}));
        throw new Error(error.message || "Erro ao solicitar redistribuição");
      }
      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ["stock", "deadstock"] });
      queryClient.invalidateQueries({ queryKey: ["stock", "transfers"] });
    },
  });

  return {
    items: itemsQuery.data ?? [],
    kpis: kpisQuery.data,
    isLoading: itemsQuery.isLoading || kpisQuery.isLoading,
    isError: itemsQuery.isError || kpisQuery.isError,
    refetch: () => {
      itemsQuery.refetch();
      kpisQuery.refetch();
    },
    redistribute: redistributeMutation.mutateAsync,
    isRedistributing: redistributeMutation.isPending,
  };
}
