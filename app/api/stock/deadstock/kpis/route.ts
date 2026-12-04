import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: "/stock/deadstock/kpis",
    method: "GET",
    query,
    requestHeaders: request.headers,
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao consultar KPIs de produtos parados" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
