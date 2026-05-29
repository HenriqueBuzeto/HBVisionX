import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function GET(
  request: NextRequest,
  { params }: { params: { id: string } }
) {
  const { res, payload } = await fetchBackendJson({
    path: `/api/crm/inbox/${params.id}`,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao carregar conversa");
  }

  return NextResponse.json(payload?.data ?? payload);
}
