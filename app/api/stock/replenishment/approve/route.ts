import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest) {
  const body = await request.json().catch(() => null);

  const { res, payload } = await fetchBackendJson({
    path: "/stock/replenishment/approve",
    method: "POST",
    body,
    requestHeaders: request.headers,
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao aprovar sugestão de reposição" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload, { status: 200 });
}
