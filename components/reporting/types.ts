export interface ReportMetadata {
  tenantName: string;
  branchName: string;
  dateFrom?: string;
  dateTo?: string;
  generatedAt: string;
  generatedBy?: string;
  title: string;
}

export interface ReportFilterSummary {
  periodLabel: string;
  branchLabel: string;
  statusLabel: string;
  paymentMethodLabel: string;
  groupByLabel: string;
}

export interface ReportKpisPayload {
  totalSold: number;
  averageTicket: number;
  salesCount: number;
  totalQuantity: number;
  totalDiscounts: number;
  totalCanceled: number;
  canceledCount: number;
  cogs?: number | null;
  grossProfit?: number | null;
  grossMargin?: number | null;
}

export interface ReportGroupedRow {
  dimensionKey: string;
  dimensionLabel: string;
  quantity: number;
  salesCount?: number;
  revenue: number;
  cost?: number | null;
  margin?: number | null;
  sharePercent: number;
}

export interface SalesSummaryReportData {
  metadata: ReportMetadata;
  filters: ReportFilterSummary;
  kpis: ReportKpisPayload;
  groupedData: ReportGroupedRow[];
  canViewCost: boolean;
}

export interface StockPositionRow {
  balanceId: string;
  branchName: string;
  warehouseName: string;
  sku: string;
  productName: string;
  brandName: string;
  categoryName: string;
  physical: number;
  reserved: number;
  available: number;
  minStock: number;
  maxStock: number;
  averageCost?: number | null;
  inventoryValue?: number | null;
  isBelowMinimum: boolean;
  isZero: boolean;
  isAboveMaximum: boolean;
}

export interface StockPositionKpis {
  totalPhysical: number;
  totalReserved: number;
  totalAvailable: number;
  totalItems: number;
  totalZeroCount: number;
  totalBelowMinCount: number;
  totalInventoryValue?: number | null;
  canViewCost: boolean;
}

export interface StockPositionReportData {
  type: "stock-position";
  metadata: ReportMetadata;
  filters: ReportFilterSummary;
  kpis: StockPositionKpis;
  rows: StockPositionRow[];
  canViewCost: boolean;
}

export interface DreStatementLineItem {
  code: string;
  label: string;
  level: number;
  value?: number | null;
  percentage?: number | null;
  status: "AVAILABLE" | "PARTIAL" | "UNAVAILABLE";
  isSubtotal: boolean;
  isTotal: boolean;
  drillDownAvailable: boolean;
}

export interface DreStatementCoverage {
  salesItemsWithFinalCost: number;
  salesItemsUnavailableCost: number;
  revenueWithFinalCost: number;
  revenueWithoutFinalCost: number;
  costCoveragePercent: number;
  payableClassifiedValue: number;
  payableUnclassifiedValue: number;
  expenseClassificationPercent: number;
  unclassifiedPayablesCount: number;
}

export interface DreStatementReportData {
  type: "dre-statement";
  metadata: {
    tenantName: string;
    branchScope: string;
    basis: string;
    startDate: string;
    endDate: string;
    generatedAt: string;
    title: string;
  };
  overallStatus: "COMPLETE" | "PARTIAL" | "UNAVAILABLE";
  reasons: string[];
  coverage: DreStatementCoverage;
  lines: DreStatementLineItem[];
  canViewCost: boolean;
}

export type AnyReportData =
  | (SalesSummaryReportData & { type?: "sales-summary" })
  | StockPositionReportData
  | DreStatementReportData;

export interface EnterpriseReportViewerProps {
  reportUri?: string;
  reportDefinition?: object;
  data: AnyReportData;
  onExportPdf?: () => void;
  onExportXlsx?: () => void;
  onClose?: () => void;
}
