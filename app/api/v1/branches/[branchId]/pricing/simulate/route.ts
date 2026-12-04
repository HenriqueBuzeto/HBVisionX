import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  const { searchParams } = new URL(request.url);

  try {
    const body = await request.json();
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/pricing/simulate`,
      method: "POST",
      body,
      query: searchParams,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json(
      { message: err?.message ?? "Erro interno ao simular preço e margem" },
      { status: 500 }
    );
  }
}
