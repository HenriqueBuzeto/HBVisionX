import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/agreements`,
    method: "GET",
    query,
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
