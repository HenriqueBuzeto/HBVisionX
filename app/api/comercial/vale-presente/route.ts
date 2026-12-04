import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: "/api/gift-cards/summary",
    method: "GET",
    query,
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function POST(request: NextRequest) {
  const body = await request.json().catch(() => ({}));
  const idempotencyKey = request.headers.get("idempotency-key") || crypto.randomUUID();

  const reqHeaders = new Headers(request.headers);
  reqHeaders.set("Idempotency-Key", idempotencyKey);

  const { res, payload } = await fetchBackendJson({
    path: "/api/gift-cards/issue",
    method: "POST",
    body,
    requestHeaders: reqHeaders,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
