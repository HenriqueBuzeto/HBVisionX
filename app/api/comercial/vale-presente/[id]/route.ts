import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;

  const { res, payload } = await fetchBackendJson({
    path: `/api/gift-cards/${params.id}`,
    method: "GET",
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

