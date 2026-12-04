import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ branchId: string; id: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);

  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/treasury/liquidity/transfers/recommendations/${params.id}/submit-for-approval`,
      method: "POST",
      query: searchParams,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json(
      { message: err?.message ?? "Erro interno ao submeter transferÃªncia para aprovaÃ§Ã£o" },
      { status: 500 }
    );
  }
}
