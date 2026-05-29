import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: "/customer-credit-limits",
    method: "GET",
    query,
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function POST(request: NextRequest) {
  const body = await request.json().catch(() => ({}));

  const { res, payload } = await fetchBackendJson({
    path: "/customer-credit-limits",
    method: "POST",
    body,
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
