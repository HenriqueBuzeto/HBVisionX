export type WizardStep =
  | "ORIGIN"
  | "DOCUMENT"
  | "MANUAL_DETAILS"
  | "PRODUCTS"
  | "CONFERENCE"
  | "DIVERGENCES"
  | "DISPOSITION"
  | "REVIEW"
  | "SUCCESS";

export interface ReceiptItem {
  id?: string;
  purchaseOrderItemId?: string;
  productId: string;
  productVariantId?: string;
  description: string;
  supplierProductCode?: string;
  purchaseUnitOfMeasure: string;
  stockUnitOfMeasure: string;
  conversionFactor: number;
  quantityPhysicallyReceived: number;
  quantityInStockUnit: number;
  expectedUnitCost?: number;
  dispositions: ReceiptDisposition[];
}

export interface ReceiptDisposition {
  id?: string;
  dispositionType: "ACCEPTED" | "QUARANTINED" | "REFUSED_AT_DOCK";
  quantity: number;
  warehouseId?: string;
  reasonId?: string;
  notes?: string;
}

export interface PurchaseReceiptData {
  id?: string;
  branchId: string;
  sourceType: "PURCHASE_ORDER" | "MANUAL_AUTHORIZED";
  purchaseOrderId?: string;
  manualAuthorizationId?: string;
  carrierId?: string;
  volumesCount: number;
  notes?: string;
  status?: string;
  version?: number;
  items: ReceiptItem[];
}
