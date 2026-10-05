import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, { params }: { params: { id: string } }) {
  const body = await request.json().catch(() => null);

  const { res, payload } = await fetchBackendJson({
    path: `/stock/reservations/${params.id}/release`,
    method: "POST",
    body,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
