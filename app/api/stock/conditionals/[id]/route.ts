import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const { res, payload } = await fetchBackendJson({
    path: `/stock/conditionals/${params.id}`,
    method: "GET",
    requestHeaders: request.headers,
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao buscar condicional." }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
