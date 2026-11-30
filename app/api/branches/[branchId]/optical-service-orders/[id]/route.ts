import { NextRequest, NextResponse } from 'next/server';

const BACKEND_URL = process.env.NEXT_PUBLIC_BACKEND_URL || 'http://localhost:5000';

export async function GET(
  request: NextRequest,
  props: { params: Promise<{ branchId: string; id: string }> }
) {
  const params = await props.params;
  const authHeader = request.headers.get('authorization');

  try {
    const res = await fetch(
      `${BACKEND_URL}/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}`,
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
      { code: 'PROXY_ERROR', message: 'Erro ao carregar os detalhes da ordem de serviço.' },
      { status: 502 }
    );
  }
}

export async function PUT(
  request: NextRequest,
  props: { params: Promise<{ branchId: string; id: string }> }
) {
  const params = await props.params;
  const authHeader = request.headers.get('authorization');
  const body = await request.json();

  try {
    const res = await fetch(
      `${BACKEND_URL}/api/v1/branches/${params.branchId}/optical-service-orders/${params.id}`,
      {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
          ...(authHeader ? { Authorization: authHeader } : {}),
        },
        body: JSON.stringify(body),
      }
    );

    const data = await res.json();
    return NextResponse.json(data, { status: res.status });
  } catch (error) {
    return NextResponse.json(
      { code: 'PROXY_ERROR', message: 'Erro ao atualizar a ordem de serviço.' },
      { status: 502 }
    );
  }
}
