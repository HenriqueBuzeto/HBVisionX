import { NextRequest, NextResponse } from 'next/server';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL || 'http://localhost:5000';

export async function POST(request: NextRequest, context: { params: Promise<{ branchId: string; id: string; action: string }> }) {
  const params = await context.params;
  const authHeader = request.headers.get('authorization');
  const body = await request.json().catch(() => ({}));

  try {
    const res = await fetch(
      `${BACKEND_URL}/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}/transitions/${params.action}`,
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...(authHeader ? { Authorization: authHeader } : {}),
        },
        body: JSON.stringify(body),
      }
    );

    const data = await res.json().catch(() => ({}));
    return NextResponse.json(data, { status: res.status });
  } catch (error) {
    return NextResponse.json(
      { code: 'PROXY_ERROR', message: 'Erro ao executar transiÃ§Ã£o de estado.' },
      { status: 502 }
    );
  }
}
