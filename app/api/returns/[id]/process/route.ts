import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(
  request: Request,
  { params }: { params: Promise<{ id: string }> }
) {
  try {
    const { id } = await params;
    const body = await request.json();
    const idempotencyKey = request.headers.get("idempotency-key") || 
      request.headers.get("Idempotency-Key") || 
      `PROC-${id}-${Date.now()}`;

    const headers = new Headers(request.headers);
    headers.set("Idempotency-Key", idempotencyKey);

    const { res, payload } = await fetchBackendJson({
      path: `/api/returns/${id}/process`,
      method: "POST",
      body,
      requestHeaders: headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao processar devolução" }, { status: 500 });
  }
}
