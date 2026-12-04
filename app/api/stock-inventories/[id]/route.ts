import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const { id } = params;

  const { res, payload } = await fetchBackendJson({
    path: `/api/stock-inventories/${id}/execute`,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao consultar inventário" }, { status: res.status });
  }

  return NextResponse.json(payload);
}

