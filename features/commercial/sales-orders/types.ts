export interface SalesOrder {
  id: string;
  orderNumber: string;
  createdAt: string;
  status: string;
  validUntil?: string;
  subtotalAmount: number;
  globalDiscountAmount: number;
  totalAmount: number;
  customerName?: string;
  sellerName?: string;
}

export interface SalesOrderItem {
  id: string;
  itemType: string;
  description: string;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  lineTotal: number;
}

export interface SalesOrderDetails extends SalesOrder {
  items: SalesOrderItem[];
  notes?: string;
  version: number;
  customerId?: string;
}

export interface SalesOrderFilters {
  page: number;
  pageSize: number;
  sortKey?: string;
  sortOrder?: "asc" | "desc";
  search?: string;
  status?: string;
  sellerId?: string;
}
