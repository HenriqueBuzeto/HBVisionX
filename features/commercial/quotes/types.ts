export interface Quote {
  id: string;
  number: number;
  tenantId: string;
  branchId: string | null;
  prospectName: string | null;
  customerId: string | null;
  sellerId: string;
  priceTableId: string | null;
  couponId: string | null;
  validUntil: string | null;
  discountFixed: number | null;
  discountPercentage: number | null;
  grossTotal: number;
  discountTotal: number;
  netTotal: number;
  status: string;
  effectiveStatus: 'DRAFT' | 'OPEN' | 'ACCEPTED' | 'REJECTED' | 'CANCELED' | 'EXPIRED' | 'CONVERTED';
  createdAt: string;
  updatedAt: string | null;
  [key: string]: unknown;
}

export interface QuoteFilters {
  search?: string;
  status?: string;
  sellerId?: string;
  customerOrProspect?: string;
  createdFrom?: string;
  createdTo?: string;
  validUntilFrom?: string;
  validUntilTo?: string;
  page: number;
  pageSize: number;
  sortKey?: string;
  sortOrder?: 'asc' | 'desc';
}

export interface PaginatedResult<T> {
  items: T[];
  totalCount: number;
  total?: number;
  page?: number;
  pageIndex: number;
  pageSize: number;
  pageCount: number;
  totalPages?: number;
}
