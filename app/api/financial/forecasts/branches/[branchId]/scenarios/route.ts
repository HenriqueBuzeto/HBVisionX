import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  try {
    const { searchParams } = new URL(request.url);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/financial/forecasts/scenarios`,
      method: "GET",
      query: searchParams,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao buscar cenÃ¡rios de forecast" }, { status: 500 });
  }
}

export async function POST(request: Request, context: { params: Promise<{ branchId: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json();
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/branches/${params.branchId}/financial/forecasts/scenarios`,
      method: "POST",
      body,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao criar cenÃ¡rio de forecast" }, { status: 500 });
  }
}
