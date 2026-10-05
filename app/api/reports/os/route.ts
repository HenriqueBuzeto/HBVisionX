import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const { searchParams } = new URL(request.url);
  const query = searchParams.toString();
  const path = `/api/reports/os${query ? `?${query}` : ""}`;

  const { res, payload } = await fetchBackendJson({
    path,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao gerar relatório analítico de OS e Laboratório" }, { status: res.status });
  }

  return NextResponse.json(payload);
}
