import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { apiFetch, apiFetchList } from '@/lib/apiFetch';
import type { PaginatedResult, Quote, QuoteFilters } from './types';

export const fetchQuotes = async (filters: QuoteFilters): Promise<PaginatedResult<Quote>> => {
  const query: Record<string, string> = {};
  if (filters.search) query.search = filters.search;
  if (filters.status) query.status = filters.status;
  if (filters.sellerId && filters.sellerId !== 'all') query.sellerId = filters.sellerId;
  if (filters.customerOrProspect) query.customerOrProspect = filters.customerOrProspect;
  if (filters.createdFrom) query.createdFrom = filters.createdFrom;
  if (filters.createdTo) query.createdTo = filters.createdTo;
  if (filters.validUntilFrom) query.validUntilFrom = filters.validUntilFrom;
  if (filters.validUntilTo) query.validUntilTo = filters.validUntilTo;
  query.page = (filters.page + 1).toString(); // backend is 1-indexed for page
  query.pageSize = filters.pageSize.toString();
  if (filters.sortKey) query.sortKey = filters.sortKey;
  if (filters.sortOrder) query.sortOrder = filters.sortOrder;

  const result = await apiFetchList<Quote>('/api/quotes', { query });
  return {
    items: result.items,
    total: result.total,
    totalCount: result.total,
    page: filters.page,
    pageIndex: filters.page,
    pageSize: result.pageSize,
    pageCount: Math.ceil(result.total / (result.pageSize || 1)),
    totalPages: Math.ceil(result.total / (result.pageSize || 1))
  };
};

export const useQuotes = (filters: QuoteFilters) => {
  return useQuery({
    queryKey: ['quotes', filters],
    queryFn: () => fetchQuotes(filters),
    placeholderData: (previousData) => previousData,
  });
};

export function useConvertQuoteToSalesOrder() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      quoteId,
      branchId,
      version,
      idempotencyKey
    }: {
      quoteId: string;
      branchId?: string;
      version?: number;
      idempotencyKey?: string;
    }) => {
      const key = idempotencyKey || crypto.randomUUID();
      const res = (await apiFetch(`/api/sales-orders/${quoteId}/convert`, {
        method: 'POST',
        headers: {
          'Idempotency-Key': key,
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          quoteId,
          branchId: branchId || '00000000-0000-0000-0000-000000000000',
          version
        })
      })) as any;

      if (!res.ok) {
        if (res.status === 409) {
          throw new Error('Conflito de concorrência ou orçamento já convertido.');
        }
        throw new Error('Erro ao converter orçamento em pedido de venda');
      }

      return res.json();
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['quotes'] });
      queryClient.invalidateQueries({ queryKey: ['sales-orders'] });
    }
  });
}
