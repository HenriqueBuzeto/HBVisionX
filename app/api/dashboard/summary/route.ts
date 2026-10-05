import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: "/dashboard/summary",
    method: "GET",
    query,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    console.error("BACKEND ERROR PAYLOAD:", JSON.stringify(payload, null, 2));
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  return NextResponse.json(payload?.data ?? payload);
}
