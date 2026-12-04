import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);

    const { res, payload } = await fetchBackendJson({
      path: "/api/returns",
      method: "GET",
      query: url.searchParams,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao listar devoluções" }, { status: 500 });
  }
}

export async function POST(request: Request) {
  try {
    const body = await request.json();
    const idempotencyKey = request.headers.get("idempotency-key") || 
      request.headers.get("Idempotency-Key") || 
      `RET-${Date.now()}-${Math.random().toString(36).substring(2, 9)}`;

    // Clonar headers para garantir Idempotency-Key presente
    const headers = new Headers(request.headers);
    headers.set("Idempotency-Key", idempotencyKey);

    const { res, payload } = await fetchBackendJson({
      path: "/api/returns",
      method: "POST",
      body,
      requestHeaders: headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao criar devolução" }, { status: 500 });
  }
}
