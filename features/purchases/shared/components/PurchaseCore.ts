// Re-exporting core financial UI components as Purchase-specific components
// to maintain module boundary while sharing the same design system and avoiding duplication

export { FinancialPageLayout as PurchasePageLayout } from "@/components/financial/FinancialPageLayout";
export { FinancialFilters as PurchaseFilters } from "@/components/financial/FinancialFilters";
export { FinancialDataTable as PurchaseDataTable } from "@/components/financial/FinancialDataTable";
export type { ColumnDef as PurchaseColumnDef } from "@/components/financial/FinancialDataTable";
