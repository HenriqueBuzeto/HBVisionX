import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function PUT(
  request: NextRequest,
  { params }: { params: { id: string; ruleId: string } }
) {
  const body = await request.json().catch(() => ({}));

  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/rules/${params.ruleId}`,
    method: "PUT",
    body,
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function DELETE(
  request: NextRequest,
  { params }: { params: { id: string; ruleId: string } }
) {
  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/rules/${params.ruleId}`,
    method: "DELETE",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
