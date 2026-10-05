export type LeadStatus = "new" | "contacted" | "nurturing" | "converted" | "lost";

export type OpportunityStatus = "open" | "won" | "lost";

export type InteractionType =
  | "call"
  | "whatsapp"
  | "email"
  | "store_visit"
  | "system_automation"
  | "budget_created";

export type TaskStatus = "pending" | "in_progress" | "completed" | "overdue" | "canceled" | "rescheduled";

export type RfmSegment = "vip" | "active" | "at_risk" | "inactive";

export type Lead = {
  id: string;
  name: string;
  email: string;
  phone: string;
  source: string;
  status: LeadStatus;
  createdAt: string;
};

export type Opportunity = {
  id: string;
  code: string;
  leadId?: string;
  customerId?: string;
  customerName: string;
  stageId: string; // e.g. "lead", "contact", "budget", "negotiation", "won", "lost"
  value: number;
  probability: number;
  expectedCloseDate: string;
  lostReason?: string;
  nextActionDate?: string;
  nextActionName?: string;
  assignedTo: string;
  version: number;
  updatedAt: string;
};

export type CustomerInteraction = {
  id: string;
  customerId: string;
  type: InteractionType;
  occurredAt: string;
  performedBy: string;
  summary: string;
  notes?: string;
};

export type CustomerTask = {
  id: string;
  customerId: string;
  title: string;
  type: "call" | "follow_up" | "budget_return" | "delivery";
  status: TaskStatus;
  dueDate: string;
  assignedTo: string;
  outcome?: string;
};

export type CustomerConsent = {
  id: string;
  purpose: "marketing_whatsapp" | "marketing_email" | "marketing_sms" | "transactional_messages" | "profiling";
  status: "granted" | "revoked";
  version: string;
  updatedAt: string;
};

export type Customer360 = {
  id: string;
  name: string;
  email: string;
  phone: string;
  rfmSegment: RfmSegment;
  ltv: number;
  npsScore?: number;
  sphereOd?: number; // Clinical data - requires RBAC to view
  cylinderOd?: number;
  sphereOe?: number;
  cylinderOe?: number;
  consentList: CustomerConsent[];
};
