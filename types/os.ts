export type ServiceOrderStatus = 
  | 'DRAFT' 
  | 'AWAITING_FRAME' 
  | 'READY_FOR_LAB' 
  | 'SENT_TO_LAB' 
  | 'RECEIVED_FROM_LAB' 
  | 'IN_INSPECTION' 
  | 'READY_FOR_DELIVERY' 
  | 'DELIVERED' 
  | 'ON_HOLD' 
  | 'REMAKE' 
  | 'CANCELED';

export type InspectionOutcome = 'APPROVED' | 'ISSUE_FOUND' | 'REMAKE_REQUIRED';

export type LensEye = 'RIGHT' | 'LEFT';

export interface EyePrescriptionDto {
  sphere: number;
  cylinder: number;
  axis: number | null; // Nullable if cylinder is 0
  addition: number;
  prismHorizontal: number;
  prismHorizontalBase: string;
  prismVertical: number;
  prismVerticalBase: string;
}

export interface PrescriptionDto {
  prescriptionDate: string;
  expiryDate: string;
  prescriberName: string;
  prescriberRegistration: string;
  notes: string;
  sourcePrescriptionId: string | null;
  rightEye: EyePrescriptionDto | null;
  leftEye: EyePrescriptionDto | null;
}

export interface MeasurementsDto {
  dnpRight: number;
  dnpLeft: number;
  rightHeight: number;
  leftHeight: number;
  binocularPd: number;
  nearPd: number;
}

export interface FrameDto {
  source: string; // 'CUSTOMER_OWNED', 'EXTERNAL', 'CATALOG'
  productId: string | null;
  productVariantId: string | null;
  brand: string;
  model: string;
  reference: string;
  sku: string;
  color: string;
  material: string;
  shape: string;
  measureA: number;
  measureB: number;
  dbl: number;
  ed: number;
  templeLength: number;
}

export interface LensDto {
  eye: LensEye;
  productId: string | null;
  productVariantId: string | null;
  manufacturer: string;
  line: string;
  design: string;
  visionType: string;
  material: string;
  refractiveIndex: string;
  treatment: string;
  photochromic: boolean;
  photochromicTechnology: string;
  polarized: boolean;
  color: string;
  diameter: number;
  notes: string;
}

export interface LabTrackingDto {
  labSupplierId: string | null;
  externalOrderNumber: string | null;
  expectedAt: string | null;
}

export interface InspectionDto {
  attemptNumber: number;
  outcome: InspectionOutcome;
}

export interface RemakeDto {
  reasonCode: string;
  responsibleParty: string;
}

export interface EventLogDto {
  eventType: string;
  occurredAt: string;
  details: string;
}

export interface CustomerDto {
  id: string;
  name: string;
  document: string | null;
}

export interface SellerDto {
  id: string;
  name: string;
}

export interface OpticalServiceOrderDetailResponse {
  id: string;
  orderNumber: string;
  status: ServiceOrderStatus;
  operationalGroup: string;
  isOverdue: boolean;
  hasOpenIssue: boolean;
  customer: CustomerDto;
  seller: SellerDto;
  quoteId: string | null;
  saleId: string | null;
  prescription: PrescriptionDto;
  measurements: MeasurementsDto;
  frame: FrameDto;
  lenses: LensDto[];
  labTracking: LabTrackingDto | null;
  inspections: InspectionDto[];
  remakes: RemakeDto[];
  timeline: EventLogDto[];
  version: number;
  availableActions: string[];
}

export interface CreateOpticalServiceOrderRequest {
  customerId: string;
  sellerProfileId: string | null;
  expectedDeliveryAt: string | null;
  prescription: PrescriptionDto;
  measurements: MeasurementsDto;
  frame: FrameDto;
  lenses: LensDto[];
  quoteId: string | null;
  saleId: string | null;
}

export interface UpdateOpticalServiceOrderRequest {
  version: number;
  customerId: string;
  sellerProfileId: string | null;
  expectedDeliveryAt: string | null;
  prescription: PrescriptionDto | null;
  measurements: MeasurementsDto | null;
  frame: FrameDto | null;
  lenses: LensDto[] | null;
}
