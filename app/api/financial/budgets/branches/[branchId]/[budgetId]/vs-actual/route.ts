import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(
  request: Request,
  props: { params: Promise<{ branchId: string; budgetId: string }> }
) {
  const params = await props.params;
  try {
    const { searchParams } = new URL(request.url);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/financial/budgets/${params.budgetId}/vs-actual`,
      method: "GET",
      query: searchParams,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao buscar comparativo Budget vs Actual" }, { status: 500 });
  }
}
