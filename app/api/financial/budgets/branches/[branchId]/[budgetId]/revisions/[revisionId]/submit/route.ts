import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(
  request: Request,
  props: { params: Promise<{ branchId: string; budgetId: string; revisionId: string }> }
) {
  const params = await props.params;
  try {
    const body = await request.json();
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/financial/budgets/${params.budgetId}/revisions/${params.revisionId}/submit`,
      method: "POST",
      body,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao submeter revisão" }, { status: 500 });
  }
}
