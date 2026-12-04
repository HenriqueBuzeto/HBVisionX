import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => null);

    const { res, payload } = await fetchBackendJson({
      path: `/work-orders/${params.id}/transition`,
      method: "POST",
      requestHeaders: request.headers,
      body,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao transicionar ordem de serviÃ§o" }, { status: 400 });
  }
}
