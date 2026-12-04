import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;

  try {
    const body = await request.json();
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/treasury/liquidity/stress-test`,
      method: "POST",
      body,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json(
      { message: err?.message ?? "Erro interno ao executar simulação de estresse de liquidez" },
      { status: 500 }
    );
  }
}
