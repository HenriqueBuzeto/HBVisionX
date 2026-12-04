import { useQuery } from "@tanstack/react-query";

export interface TurnoverItem extends Record<string, unknown> {
  productId: string;
  productName: string;
  sku?: string;
  productType?: string;
  brandId?: string;
  brandName?: string;
  categoryId?: string;
  categoryName?: string;
  branchId: string;
  branchName: string;
  physicalQuantity: number;
  availableQuantity: number;
  reservedQuantity: number;
  quantitySold: number;
  grossRevenue: number;
  totalCogs?: number;
  unitCost?: number;
  currentStockValue?: number;
  averageValuedInventory: number;
  turnoverRatio?: number;
  averageDailyDemand?: number;
  coverageDays?: number;
  coverageStatus: string;
  abcClass: string;
  cumulativeSharePercentage: number;
  abcCriterion: string;
  notes?: string;
}

export interface TurnoverKpis {
  averageTurnoverRatio: number;
  averageCoverageDays: number;
  totalValuedStock?: number;
  totalCogsPeriod?: number;
  classACount: number;
  classBCount: number;
  classCCount: number;
  noSalesCount: number;
  totalProductsAnalyzed: number;
  lowCoverageAlertCount: number;
  excessCoverageCount: number;
}

export interface BranchStockBreakdown {
  branchId: string;
  branchName: string;
  physicalQuantity: number;
  availableQuantity: number;
  quantitySold30Days: number;
  unitCost?: number;
  totalCost?: number;
}

export interface TurnoverEvolution {
  periodLabel: string;
  quantitySold: number;
  cogs?: number;
  averageValuedStock: number;
  turnoverRatio?: number;
}

export interface TurnoverDetail {
  item: TurnoverItem;
  branchesBreakdown: BranchStockBreakdown[];
  recentPeriodsEvolution: TurnoverEvolution[];
  calculationMethodology: string;
}

export interface UseTurnoverParams {
  branchId?: string;
  brandId?: string;
  categoryId?: string;
  abcClass?: string;
  abcCriterion?: string;
  periodDays?: number;
  thresholdA?: number;
  thresholdB?: number;
  search?: string;
  onlyWithStock?: boolean;
}

export function useStockTurnover(params: UseTurnoverParams = {}) {
  const queryParams = new URLSearchParams();
  if (params.branchId) queryParams.set("branchId", params.branchId);
  if (params.brandId) queryParams.set("brandId", params.brandId);
  if (params.categoryId) queryParams.set("categoryId", params.categoryId);
  if (params.abcClass) queryParams.set("abcClass", params.abcClass);
  if (params.abcCriterion) queryParams.set("abcCriterion", params.abcCriterion);
  if (params.periodDays) queryParams.set("periodDays", params.periodDays.toString());
  if (params.thresholdA) queryParams.set("thresholdA", params.thresholdA.toString());
  if (params.thresholdB) queryParams.set("thresholdB", params.thresholdB.toString());
  if (params.search) queryParams.set("search", params.search);
  if (params.onlyWithStock) queryParams.set("onlyWithStock", "true");

  const itemsQuery = useQuery<TurnoverItem[]>({
    queryKey: ["stock", "turnover", params],
    queryFn: async () => {
      const res = await fetch(`/api/stock/turnover?${queryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar relatório de giro e curva ABC");
      return res.json();
    },
  });

  const kpisQueryParams = new URLSearchParams();
  if (params.branchId) kpisQueryParams.set("branchId", params.branchId);
  if (params.periodDays) kpisQueryParams.set("periodDays", (params.periodDays || 30).toString());
  if (params.abcCriterion) kpisQueryParams.set("abcCriterion", params.abcCriterion || "REVENUE");
  if (params.thresholdA) kpisQueryParams.set("thresholdA", (params.thresholdA || 80).toString());
  if (params.thresholdB) kpisQueryParams.set("thresholdB", (params.thresholdB || 95).toString());

  const kpisQuery = useQuery<TurnoverKpis>({
    queryKey: ["stock", "turnover", "kpis", params.branchId, params.periodDays, params.abcCriterion],
    queryFn: async () => {
      const res = await fetch(`/api/stock/turnover/kpis?${kpisQueryParams.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar KPIs de giro de estoque");
      return res.json();
    },
  });

  return {
    items: itemsQuery.data || [],
    isLoading: itemsQuery.isLoading,
    isError: itemsQuery.isError,
    refetch: itemsQuery.refetch,
    kpis: kpisQuery.data,
    isKpisLoading: kpisQuery.isLoading,
    refetchKpis: kpisQuery.refetch,
  };
}

export function useTurnoverDetail(productId?: string, branchId?: string, periodDays = 30, abcCriterion = "REVENUE") {
  return useQuery<TurnoverDetail>({
    queryKey: ["stock", "turnover", "detail", productId, branchId, periodDays, abcCriterion],
    queryFn: async () => {
      if (!productId) throw new Error("ID do produto é obrigatório");
      const q = new URLSearchParams();
      if (branchId) q.set("branchId", branchId);
      q.set("periodDays", periodDays.toString());
      q.set("abcCriterion", abcCriterion);

      const res = await fetch(`/api/stock/turnover/detail/${productId}?${q.toString()}`);
      if (!res.ok) throw new Error("Erro ao carregar diagnóstico do produto");
      return res.json();
    },
    enabled: !!productId,
  });
}
