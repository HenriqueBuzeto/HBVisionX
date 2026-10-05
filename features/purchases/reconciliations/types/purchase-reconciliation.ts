export interface PurchaseReconciliation {
  id: string;
  branchId: string;
  supplierId: string;
  supplierInvoiceId: string;
  number: string;
  status: string;
  version: number;
  totalRecognizedAmount: number;
  
  invoiceFreightAmount: number;
  recognizedFreightAmount: number;
  
  invoiceInsuranceAmount: number;
  recognizedInsuranceAmount: number;
  
  invoiceOtherExpensesAmount: number;
  recognizedOtherExpensesAmount: number;
  
  invoiceDiscountAmount: number;
  recognizedDiscountAmount: number;

  recognizedBonusAmount: number;

  totalFreight: number;
  totalInsurance: number;
  totalOtherExpenses: number;
  totalDiscounts: number;
  finalAcquisitionCost: number;
  costCompositionVersion: number;
  costCompositionStatus: string;
  createdAt: string;
  updatedAt: string;
  financialPlan?: any;
  approvalStatus?: string;
  supplierName?: string;
}

export interface PurchaseReconciliationItem {
  id: string;
  productId: string;
  sku: string;
  name: string;
  orderUnit: string;
  invoiceUnit: string;
  stockUnit: string;
  conversionFactor: number;
  orderPrice: number;
  invoicePrice: number;
  receivedQuantity: number;
  acceptedQuantity: number;
  quarantineQuantity: number;
  rejectedQuantity: number;
  weightSnapshot?: number;
  itemDiscount: number;
  itemAdditionalCosts: number;
  finalUnitCost: number;
}

export interface PurchaseReconciliationDivergence {
  id: string;
  purchaseReconciliationId: string;
  code: string;
  category: string;
  severity: string;
  status: string;
  isActive: boolean;
  blocksApproval: boolean;
  expectedValue: number;
  actualValue: number;
  absoluteDifference: number;
  percentageDifference: number;
  resolutionType?: string;
  resolvedAt?: string;
  sourceVersion: number;
}

export interface ResolveDivergenceRequest {
  version: number;
  resolutionType: string;
  reason: string;
}

export interface OverrideDivergenceRequest {
  version: number;
  reasonCode: string;
  justification: string;
  confirmRiskAcceptance: boolean;
}

export interface PurchaseCostAllocation {
  id: string;
  purchaseReconciliationId: string;
  purchaseReconciliationItemId?: string;
  costType: string;
  allocationMethod: string;
  sourceAmount: number;
  allocationBasisValue: number;
  calculatedRawAmount: number;
  allocatedAmount: number;
  fractionalRemainder: number;
  isResidualAdjustment: boolean;
  manualAmount?: number;
  version: number;
}

export interface ApplyCostApportionmentRequest {
  version: number;
  costType: string;
  allocationMethod: string;
  sourceAmount: number;
  manualAllocations?: { reconciliationItemId: string; amount: number }[];
}
