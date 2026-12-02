import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, handleProxyError } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  const body = await request.json();

  const { res, payload } = await fetchBackendJson({
    path: `/crm/campaigns/${params.id}/preview-targets`,
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return handleProxyError(res, payload, "Erro ao preview targets");
  }

  return NextResponse.json(payload?.data ?? payload);
}
