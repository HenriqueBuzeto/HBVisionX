import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const { searchParams } = new URL(request.url);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/financial/forecasts/corporate`,
      method: "GET",
      query: searchParams,
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno ao buscar cenários corporativos de forecast" }, { status: 500 });
  }
}
