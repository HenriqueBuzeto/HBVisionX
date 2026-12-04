import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const body = await request.json().catch(() => ({}));
  const idempotencyKey = request.headers.get("idempotency-key") || crypto.randomUUID();

  const reqHeaders = new Headers(request.headers);
  reqHeaders.set("Idempotency-Key", idempotencyKey);

  const { res, payload } = await fetchBackendJson({
    path: `/api/gift-cards/${params.id}/cancel`,
    method: "POST",
    body,
    requestHeaders: reqHeaders,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
