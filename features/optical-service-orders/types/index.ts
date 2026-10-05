export type ServiceOrderStatus =
  | 'DRAFT'
  | 'AWAITING_FRAME'
  | 'READY_FOR_LAB'
  | 'SENT_TO_LAB'
  | 'IN_PRODUCTION'
  | 'RECEIVED_FROM_LAB'
  | 'IN_INSPECTION'
  | 'READY_FOR_DELIVERY'
  | 'DELIVERED'
  | 'ON_HOLD'
  | 'REMAKE'
  | 'CANCELED';

export type FrameSource = 'CATALOG' | 'CUSTOMER_OWNED' | 'EXTERNAL';
export type LensEye = 'RIGHT' | 'LEFT';
export type PrismHorizontalBase = 'IN' | 'OUT';
export type PrismVerticalBase = 'UP' | 'DOWN';
export type InspectionOutcome = 'APPROVED' | 'ISSUE_FOUND' | 'REMAKE_REQUIRED';
export type RemakeResponsibleParty = 'LAB' | 'CLINIC' | 'CUSTOMER' | 'STORE';

export interface EyePrescription {
  sphere: number;
  cylinder: number;
  axis?: number | null;
  addition: number;
  prismHorizontal?: number | null;
  prismHorizontalBase?: PrismHorizontalBase | null;
  prismVertical?: number | null;
  prismVerticalBase?: PrismVerticalBase | null;
}

export interface Prescription {
  prescriptionDate?: string | null;
  expiryDate?: string | null;
  prescriberName?: string | null;
  prescriberRegistration?: string | null;
  notes?: string | null;
  sourcePrescriptionId?: string | null;
  rightEye?: EyePrescription | null;
  leftEye?: EyePrescription | null;
}

export interface Measurements {
  dnpRight?: number | null;
  dnpLeft?: number | null;
  rightHeight?: number | null;
  leftHeight?: number | null;
  binocularPd?: number | null;
  nearPd?: number | null;
}

export interface Frame {
  source: FrameSource;
  productId?: string | null;
  productVariantId?: string | null;
  brand?: string | null;
  model?: string | null;
  reference?: string | null;
  sku?: string | null;
  color?: string | null;
  material?: string | null;
  shape?: string | null;
  measureA?: number | null;
  measureB?: number | null;
  dbl?: number | null;
  ed?: number | null;
  templeLength?: number | null;
}

export interface Lens {
  eye: LensEye;
  productId?: string | null;
  productVariantId?: string | null;
  manufacturer?: string | null;
  line?: string | null;
  design?: string | null;
  visionType?: string | null;
  material?: string | null;
  refractiveIndex?: string | null;
  treatment?: string | null;
  photochromic: boolean;
  photochromicTechnology?: string | null;
  polarized: boolean;
  color?: string | null;
  diameter?: number | null;
  notes?: string | null;
}

export interface CustomerSummary {
  id: string;
  name: string;
  document?: string | null;
}

export interface SellerSummary {
  id: string;
  name: string;
}

export interface LabTracking {
  labSupplierId?: string | null;
  externalOrderNumber?: string | null;
  expectedAt?: string | null;
}

export interface Inspection {
  id: string;
  attemptNumber: number;
  outcome: InspectionOutcome;
  notes?: string | null;
  inspectedAt: string;
}

export interface Remake {
  id: string;
  sequence: number;
  inspectionId?: string | null;
  reasonCode: string;
  responsibleParty: RemakeResponsibleParty;
  costAssignedTo?: string | null;
  additionalCost: number;
  notes?: string | null;
  createdAt: string;
}

export interface EventLog {
  id: string;
  fromStatus: ServiceOrderStatus;
  toStatus: ServiceOrderStatus;
  occurredAt: string;
  userId?: string | null;
  reason: string;
  metadataJson?: string | null;
}

export type ServiceOrderItemType =
  | 'FRAME'
  | 'LENS_RIGHT'
  | 'LENS_LEFT'
  | 'LENS_TREATMENT_RIGHT'
  | 'LENS_TREATMENT_LEFT'
  | 'LAB_SERVICE'
  | 'SERVICE'
  | 'ADDON';

export interface ServiceOrderItem {
  id: string;
  itemType: ServiceOrderItemType;
  descriptionSnapshot: string;
  skuSnapshot?: string | null;
  brandSnapshot?: string | null;
  eyeSide?: LensEye | null;
  quantity: number;
  grossUnitPrice: number;
  itemDiscountAmount: number;
  allocatedOrderDiscountAmount: number;
  netUnitPrice: number;
  netLineTotal: number;
  agreementId?: string | null;
  agreementDiscountAmount: number;
  requiresStockReservation: boolean;
  stockReservationId?: string | null;
}

export interface ReadyForCheckoutResponse {
  serviceOrderId: string;
  orderNumber: string;
  customerId: string;
  customerName: string;
  phone?: string | null;
  sellerId: string;
  sellerName: string;
  createdAt: string;
  expectedDeliveryAt?: string | null;
  netAmount: number;
  status: string;
  hasSale: boolean;
  saleId?: string | null;
  commercialSnapshotVersion: number;
}

export interface CheckoutPreviewResponse {
  serviceOrderId: string;
  orderNumber: string;
  customerId: string;
  customerName: string;
  sellerId: string;
  sellerName: string;
  grossAmount: number;
  discountAmount: number;
  netAmount: number;
  agreementId?: string | null;
  agreementNameSnapshot?: string | null;
  agreementRuleSnapshot?: string | null;
  pricingDecisionSnapshotId?: string | null;
  isPricingStale: boolean;
  commercialSnapshotVersion: number;
  commercialFrozenAt?: string | null;
  items: ServiceOrderItem[];
}

export interface OpticalServiceOrderDetail {
  id: string;
  branchId: string;
  orderNumber: string;
  status: ServiceOrderStatus;
  operationalGroup: string;
  isOverdue: boolean;
  hasOpenIssue: boolean;
  customer: CustomerSummary;
  seller: SellerSummary;
  quoteId?: string | null;
  saleId?: string | null;
  originDraftId?: string | null;
  grossAmount: number;
  discountAmount: number;
  netAmount: number;
  agreementId?: string | null;
  agreementNameSnapshot?: string | null;
  commercialSnapshotVersion: number;
  commercialFrozenAt?: string | null;
  prescription: Prescription;
  measurements: Measurements;
  frame: Frame;
  lenses: Lens[];
  items: ServiceOrderItem[];
  labTracking?: LabTracking | null;
  inspections: Inspection[];
  remakes: Remake[];
  timeline: EventLog[];
  version: number;
  availableActions: string[];
}

export interface OpticalServiceOrderSummary {
  totalOpen: number;
  draft: number;
  awaitingFrame: number;
  readyForLab: number;
  sentToLab: number;
  inProduction: number;
  receivedFromLab: number;
  inInspection: number;
  readyForDelivery: number;
  overdue: number;
  delivered: number;
  canceled: number;
}

export interface ApiError {
  code: string;
  message: string;
  details?: unknown;
}

