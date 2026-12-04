import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string, action: string }> }) {
  const params = await context.params;
  const { id, action } = params;
  let body = {};

  try {
    body = await request.json();
  } catch (e) {
    // some actions like start, approve, post might not have a body from client
  }

  const { res, payload } = await fetchBackendJson({
    path: `/api/stock-inventories/${id}/${action}`,
    method: "POST",
    requestHeaders: request.headers,
    body
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: `Erro ao executar ${action}` }, { status: res.status });
  }

  return NextResponse.json(payload);
}

export async function GET(request: NextRequest, context: { params: Promise<{ id: string, action: string }> }) {
  const params = await context.params;
  const { id, action } = params;

  const { res, payload } = await fetchBackendJson({
    path: `/api/stock-inventories/${id}/${action}`,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: `Erro ao consultar ${action}` }, { status: res.status });
  }

  return NextResponse.json(payload);
}
