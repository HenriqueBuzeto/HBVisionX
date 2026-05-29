import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest) {
  const body = await request.json();

  const { res, payload } = await fetchBackendJson({
    path: "/api/crm/send-message",
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao enviar mensagem");
  }

  return NextResponse.json(payload?.data ?? payload);
}
