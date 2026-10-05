export type DatePreset =
  | "today"
  | "yesterday"
  | "last7days"
  | "last30days"
  | "thisMonth"
  | "lastMonth"
  | "thisYear"
  | "custom";

export type PeriodComparison = "none" | "previous_period" | "previous_year";

export interface BranchOption {
  id: string;
  name: string;
}

export interface SellerOption {
  id: string;
  name: string;
}

export interface CustomerOption {
  id: string;
  name: string;
}

export interface GlobalFilterState {
  startDate: string;
  endDate: string;
  preset: DatePreset;
  comparison: PeriodComparison;
  branchId: string;
  sellerUserId?: string;
  customerId?: string;
  paymentMethod?: string;
  status?: string;
  groupBy?: string;
}

export interface ReportKpis {
  totalSold: number;
  averageTicket: number;
  salesCount: number;
  canceledCount: number;
  totalDiscounts: number;
  totalCanceled: number;
  netRevenue?: number;
  cogs?: number | null;
  grossProfit?: number | null;
  grossMargin?: number | null;
}

export interface GroupedDimension {
  dimensionKey: string;
  dimensionLabel: string;
  quantity: number;
  revenue: number;
  cost?: number | null;
  margin?: number | null;
  sharePercent?: number;
}

export interface SaleRecord {
  saleId: string;
  saleNumber: string;
  date: string;
  customerName: string;
  sellerName: string;
  branchName: string;
  status: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  paymentMethods: string[];
}

export interface TopProduct {
  productId: string;
  productName: string;
  quantitySold: number;
  totalGenerated: number;
}

export interface KpiCardProps {
  label: string;
  value: string | number;
  prefix?: string;
  suffix?: string;
  deltaPercent?: number | null;
  deltaLabel?: string;
  deltaDirection?: "positive" | "negative" | "neutral" | "invert";
  contextText?: string;
  isSensitive?: boolean;
  canViewSensitive?: boolean;
  tooltip?: string;
  badge?: string;
  status?: "normal" | "warning" | "critical" | "positive";
  onClick?: () => void;
}
