import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const body = await request.json();

  const { res, payload } = await fetchBackendJson({
    path: `/api/crm/playbooks/${params.id}/enroll-customer`,
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao inscrever cliente");
  }

  return NextResponse.json(payload?.data ?? payload);
}
