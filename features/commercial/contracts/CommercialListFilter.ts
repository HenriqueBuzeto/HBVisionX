export interface CommercialListFilter {
  searchQuery?: string;
  
  startDate?: string; // ISO DateTime
  endDate?: string;   // ISO DateTime
  
  status?: string;
  statuses?: string[];
  
  customerId?: string;
  sellerId?: string;
  
  branchId?: string;
  
  page: number;
  pageSize: number;
  sortBy?: string;
  sortDirection?: "asc" | "desc";
}
