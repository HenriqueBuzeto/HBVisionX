import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: `/api/crm/playbooks/${params.id}/executions`,
    method: "GET",
    query,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao carregar execuÃ§Ãµes");
  }

  return NextResponse.json(payload?.data ?? payload);
}
