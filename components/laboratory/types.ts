export type ServiceOrderStatus =
  | "draft"
  | "technical_review"
  | "waiting_frame"
  | "waiting_lens"
  | "waiting_supplier"
  | "ready_for_production"
  | "in_production"
  | "mounting"
  | "adjustment"
  | "quality_control"
  | "ready"
  | "delivered"
  | "canceled"
  | "rework";

export type ServiceOrderPriority = "normal" | "urgent" | "warranty";

export type EyeDetail = {
  sphere: number; // Esférico
  cylinder: number; // Cilíndrico
  axis: number; // Eixo
  addition?: number; // Adição
  prism?: number; // Prisma
  base?: number; // Base
  pupillaryDistanceMonocular: number; // DP monocular
  height?: number; // Altura
  lensType: "monofocal" | "multifocal" | "ocupacional" | "bifocal" | "contato" | "solar_grau" | "armacao_apenas" | "troca_lente" | "montagem_cliente";
  material: string;
  treatments: string[];
};

export type PrescriptionSnapshot = {
  prescriptionId: string;
  prescriptionVersion: number;
  prescriptionSnapshotAt: string;
  rightEye: EyeDetail;
  leftEye: EyeDetail;
  pupillaryDistanceBinocular: number;
  clinicalNotes?: string;
  updatedBy: string;
  justification?: string;
};

export type OSItem = {
  id: string;
  sku: string;
  name: string;
  quantity: number;
  type: "frame" | "lens" | "consumable";
};

export type OSStageHistory = {
  id: string;
  fromStage: ServiceOrderStatus | "none";
  toStage: ServiceOrderStatus;
  performedBy: string;
  performedAt: string;
  reason?: string;
  timeSpentInPreviousStageSeconds?: number;
};

export type OSQualityCheck = {
  id: string;
  checker: string;
  checkedAt: string;
  prescriptionChecked: boolean;
  axisChecked: boolean;
  heightChecked: boolean;
  scratchFree: boolean;
  status: "approved" | "rejected";
  rejectionReason?: string;
};

export type OSRework = {
  id: string;
  reason: string;
  extraCost: number;
  createdAt: string;
};

export type ServiceOrder = {
  id: string;
  code: string;
  customerId: string;
  customerName: string;
  saleId: string;
  priority: ServiceOrderPriority;
  status: ServiceOrderStatus;
  expectedDeliveryDate: string;
  createdAt: string;
  technicianName?: string;
  branchName: string;
  correlationId: string;
  prescription: PrescriptionSnapshot;
  items: OSItem[];
  stageHistory: OSStageHistory[];
  qualityChecks: OSQualityCheck[];
  reworks: OSRework[];
  pausedReason?: "waiting_client" | "waiting_supplier" | "waiting_external_lab" | "waiting_prescription" | "material_shortage" | "commercial_approval" | "technical_discrepancy" | "warranty";
};
