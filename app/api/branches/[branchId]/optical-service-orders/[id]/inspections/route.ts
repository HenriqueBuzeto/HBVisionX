import { NextRequest, NextResponse } from 'next/server';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL || 'http://localhost:5000';

export async function POST(request: NextRequest, context: { params: Promise<{ branchId: string; id: string }> }) {
  const params = await context.params;
  const authHeader = request.headers.get('authorization');
  const body = await request.json();

  try {
    const res = await fetch(
      `${BACKEND_URL}/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}/inspections`,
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
      { code: 'PROXY_ERROR', message: 'Erro ao registrar inspeÃ§Ã£o.' },
      { status: 502 }
    );
  }
}
