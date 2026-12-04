import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const params = await context.params;
  try {
    const { searchParams } = new URL(request.url);
    const path = params.path.join("/");

    const { res, payload } = await fetchBackendJson({
      path: `/api/purchase-reconciliations/${path}`,
      method: "GET",
      query: searchParams,
      requestHeaders: new Headers(request.headers)
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao consultar dados." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}

export async function POST(request: Request, context: { params: Promise<{ path: string[] }> }) {
  const params = await context.params;
  try {
    const path = params.path.join("/");
    let bodyText = "";
    try {
      bodyText = await request.text();
    } catch {}

    const requestHeaders = new Headers(request.headers);
    
    // forward idempotency key and branch id
    const idempotencyKey = request.headers.get("x-idempotency-key");
    if (idempotencyKey) requestHeaders.set("x-idempotency-key", idempotencyKey);
    
    const branchId = request.headers.get("x-branch-id");
    if (branchId) requestHeaders.set("x-branch-id", branchId);

    const { res, payload } = await fetchBackendJson({
      path: `/api/purchase-reconciliations/${path}`,
      method: "POST",
      body: bodyText,
      requestHeaders
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao processar requisiÃ§Ã£o." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: res.status === 204 ? 200 : res.status });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}
