import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request) {
  try {
    const body = await request.json().catch(() => ({}));
    const headers = new Headers(request.headers);
    if (!headers.has("Idempotency-Key")) {
      headers.set("Idempotency-Key", crypto.randomUUID());
    }

    const { res, payload } = await fetchBackendJson({
      path: "/api/commissions/settle",
      method: "POST",
      body,
      requestHeaders: headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao liquidar comissões" }, { status: 500 });
  }
}
