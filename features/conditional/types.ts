/**
 * Módulo de Condicional entre Filiais - Tipos e Interfaces
 * Sistema ERP Ótica - Controle de custódia temporária entre filiais
 */

// ==================== ENTIDADES BASE ====================

export type Branch = {
  id: string;
  name: string;
  code: string;
  city?: string;
};

export type Product = {
  id: string;
  code: string;
  name: string;
  brand?: string;
  model?: string;
  color?: string;
  category?: string;
  costValue: number;
  saleValue: number;
  imageUrl?: string;
};

export type Customer = {
  id: string;
  name: string;
  document?: string;
  phone?: string;
  email?: string;
};

export type User = {
  id: string;
  name: string;
  branchId?: string;
};

// ==================== STATUS DO CONDICIONAL (ORDEM) ====================

export type ConditionalOrderStatus =
  | "draft"
  | "awaiting_shipment"
  | "in_transit"
  | "received_at_destination"
  | "delivered_to_customer"
  | "partially_returned"
  | "partially_sold"
  | "awaiting_return"
  | "awaiting_interbranch_settlement"
  | "finalized"
  | "cancelled";

// ==================== STATUS DO ITEM DO CONDICIONAL ====================

export type ConditionalItemStatus =
  | "separated_at_origin"
  | "shipped"
  | "in_transit"
  | "received_at_destination"
  | "delivered_to_customer"
  | "returned_by_customer"
  | "awaiting_return_to_origin"
  | "returning_to_origin"
  | "received_back_at_origin"
  | "converted_to_sale"
  | "liquidated_interbranch"
  | "finalized";

// ==================== STATUS DO ACERTO INTERFILIAL ====================

export type SettlementStatus =
  | "pending"
  | "partially_settled"
  | "settled"
  | "cancelled"
  | "under_review";

// ==================== TIPOS DE EVENTO NA TIMELINE ====================

export type ConditionalTimelineEventType =
  | "created"
  | "item_separated"
  | "shipped_from_origin"
  | "received_at_destination"
  | "delivered_to_customer"
  | "item_returned"
  | "item_sold"
  | "item_returned_to_origin"
  | "item_received_back_at_origin"
  | "sale_linked"
  | "interbranch_debt_generated"
  | "settlement_liquidated"
  | "conditional_closed";

// ==================== RESERVA DE ESTOQUE ====================

export type StockReservation = {
  id: string;
  productId: string;
  branchId: string;
  conditionalOrderId: string;
  conditionalItemId: string;
  quantity: number;
  status: "reserved" | "released" | "converted" | "returned";
  createdAt: string;
};

// ==================== VENDA VINCULADA ====================

export type LinkedSale = {
  id: string;
  conditionalOrderId: string;
  conditionalItemId: string;
  saleId: string;
  saleNumber?: string;
  branchId: string;
  soldAt: string;
  value: number;
};

// ==================== ACERTO INTERFILIAL ====================

export type InterbranchSettlementItem = {
  id: string;
  settlementId: string;
  conditionalItemId: string;
  productId: string;
  quantity: number;
  unitValue: number;
  totalValue: number;
  originBranchId: string;
  destinationBranchId: string;
};

export type InterbranchSettlement = {
  id: string;
  conditionalOrderId: string;
  originBranchId: string;
  destinationBranchId: string;
  totalValue: number;
  status: SettlementStatus;
  createdAt: string;
  settledAt?: string;
  items: InterbranchSettlementItem[];
  paymentHistory?: Array<{
    id: string;
    value: number;
    date: string;
    method?: string;
    note?: string;
  }>;
};

// ==================== EVENTO DA TIMELINE ====================

export type ConditionalTimelineEvent = {
  id: string;
  conditionalOrderId: string;
  type: ConditionalTimelineEventType;
  itemId?: string;
  itemCode?: string;
  date: string;
  userId: string;
  userName: string;
  branchId: string;
  branchName: string;
  action: string;
  note?: string;
};

// ==================== ITEM DO CONDICIONAL ====================

export type ConditionalOrderItem = {
  id: string;
  conditionalOrderId: string;
  productId: string;
  product: Product;
  quantity: number;
  quantityReturned: number;
  quantitySold: number;
  quantityPending: number;
  unitCostValue: number;
  unitSaleValue: number;
  totalCostValue: number;
  totalSaleValue: number;
  originBranchId: string;
  currentBranchId: string;
  status: ConditionalItemStatus;
  deliveredToCustomerAt?: string;
  returnedAt?: string;
  soldAt?: string;
  receivedBackAtOriginAt?: string;
  linkedSaleId?: string;
  settlementItemId?: string;
};

// ==================== ORDEM DE CONDICIONAL ====================

export type ConditionalOrder = {
  id: string;
  number: string;
  originBranchId: string;
  destinationBranchId: string;
  customerId?: string;
  customer?: Customer;
  responsibleUserId: string;
  responsibleUserName: string;
  createdAt: string;
  sentAt?: string;
  receivedAt?: string;
  deliveredToCustomerAt?: string;
  dueDate?: string;
  returnDeadline?: string;
  notes?: string;
  status: ConditionalOrderStatus;
  sentByUserId?: string;
  sentByUserName?: string;
  receivedByUserId?: string;
  receivedByUserName?: string;
  customerResponsibleUserId?: string;
  items: ConditionalOrderItem[];
  totalValue: number;
  totalSoldValue: number;
  totalReturnedValue: number;
  totalPendingValue: number;
  interbranchDebt?: number;
  settlement?: InterbranchSettlement;
};

// ==================== FILTROS ====================

export type ConditionalFilters = {
  search?: string;
  customerId?: string;
  originBranchId?: string;
  destinationBranchId?: string;
  status?: ConditionalOrderStatus;
  dateFrom?: string;
  dateTo?: string;
  productId?: string;
  responsibleUserId?: string;
  hasFinancialPending?: boolean;
  hasReturnPending?: boolean;
};

// ==================== FORM CRIAR CONDICIONAL ====================

export type CreateConditionalInput = {
  originBranchId: string;
  destinationBranchId: string;
  customerId?: string;
  dueDate?: string;
  returnDeadline?: string;
  notes?: string;
  responsibleUserId: string;
  items: Array<{
    productId: string;
    quantity: number;
  }>;
};
