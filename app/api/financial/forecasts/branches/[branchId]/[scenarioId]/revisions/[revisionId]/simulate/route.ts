import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ branchId: string; scenarioId: string; revisionId: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json();
    const { searchParams } = new URL(request.url);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/financial/forecasts/scenarios/${params.scenarioId}/revisions/${params.revisionId}/simulate`,
      method: "POST",
      body,
      query: searchParams,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao executar simulaÃ§Ã£o efÃªmera What-If" }, { status: 500 });
  }
}
