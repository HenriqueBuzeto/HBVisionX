import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string; groupId: string }> }) {
  const params = await context.params;
  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/groups/${params.groupId}`,
    method: "POST",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function DELETE(request: NextRequest, context: { params: Promise<{ id: string; groupId: string }> }) {
  const params = await context.params;
  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/groups/${params.groupId}`,
    method: "DELETE",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
