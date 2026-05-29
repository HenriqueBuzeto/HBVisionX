import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: "/api/crm/roi",
    method: "GET",
    query,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao carregar métricas de ROI");
  }

  return NextResponse.json(payload?.data ?? payload);
}
