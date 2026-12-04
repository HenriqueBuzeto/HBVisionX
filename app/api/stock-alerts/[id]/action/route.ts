import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(
  request: NextRequest,
  { params }: { params: Promise<{ id: string }> }
) {
  const { id } = await params;
  const body = await request.json();

  const { res, payload } = await fetchBackendJson({
    path: `/api/stock-alerts/${id}/action`,
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao executar ação no alerta" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
