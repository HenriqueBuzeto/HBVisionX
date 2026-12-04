import { NextResponse } from 'next/server';
import { fetchBackendJson } from '@/app/api/_proxy/backendFetch';

export const runtime = 'nodejs';

export async function GET(request: Request, context: { params: Promise<{ branchId: string; id: string }> }) {
  const params = await context.params;
  try {
    const url = new URL(request.url);
    const backendPath = `/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: 'GET',
      requestHeaders: request.headers,
      query: url.searchParams,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? 'Erro interno no servidor proxy' }, { status: 500 });
  }
}

export async function PUT(request: Request, context: { params: Promise<{ branchId: string; id: string }> }) {
  const params = await context.params;
  try {
    const url = new URL(request.url);
    const body = await request.json().catch(() => ({}));
    const backendPath = `/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: 'PUT',
      requestHeaders: request.headers,
      query: url.searchParams,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? 'Erro interno no servidor proxy' }, { status: 500 });
  }
}
