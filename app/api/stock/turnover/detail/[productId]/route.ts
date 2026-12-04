import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(
  request: NextRequest,
  { params }: { params: Promise<{ productId: string }> }
) {
  const { productId } = await params;
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: `/stock/turnover/detail/${productId}`,
    method: "GET",
    query,
    requestHeaders: request.headers,
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao consultar detalhe de giro do produto" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
