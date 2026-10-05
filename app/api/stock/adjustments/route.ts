import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  query.set("movementType", "ADJUSTMENT");

  const { res, payload } = await fetchBackendJson({
    path: "/stock/movements",
    method: "GET",
    query,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}

export async function POST(request: NextRequest) {
  const body = await request.json().catch(() => null);

  const { res, payload } = await fetchBackendJson({
    path: "/stock/adjustments",
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload, { status: 201 });
}
