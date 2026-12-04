import { NextRequest, NextResponse } from 'next/server';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL || 'http://localhost:5000';

export async function GET(request: NextRequest, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  const authHeader = request.headers.get('authorization');

  try {
    const res = await fetch(
      `${BACKEND_URL}/api/v1/branches/${params.branchId}/optical-service-orders/summary`,
      {
        headers: {
          'Content-Type': 'application/json',
          ...(authHeader ? { Authorization: authHeader } : {}),
        },
      }
    );

    const data = await res.json();
    return NextResponse.json(data, { status: res.status });
  } catch (error) {
    return NextResponse.json(
      { code: 'PROXY_ERROR', message: 'Erro ao carregar resumo de ordens de serviÃ§o.' },
      { status: 502 }
    );
  }
}
