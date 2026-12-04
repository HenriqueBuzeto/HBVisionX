import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);

  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/pricing/policy/effective`,
      method: "GET",
      query: searchParams,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json(
      { message: err?.message ?? "Erro interno ao consultar polÃ­tica comercial de pricing" },
      { status: 500 }
    );
  }
}
