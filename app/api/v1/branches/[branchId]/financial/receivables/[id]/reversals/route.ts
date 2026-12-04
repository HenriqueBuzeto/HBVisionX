import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ branchId: string; id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json();
    const { res, payload } = await fetchBackendJson({
      path: `/v1/branches/${params.branchId}/financial/receivables/${params.id}/reversals`,
      method: "POST",
      requestHeaders: request.headers,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno no servidor proxy" }, { status: 500 });
  }
}
