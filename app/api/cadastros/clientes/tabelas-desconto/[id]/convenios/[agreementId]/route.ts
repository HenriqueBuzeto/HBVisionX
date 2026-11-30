import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(
  request: NextRequest,
  props: { params: Promise<{ id: string; agreementId: string }> }
) {
  const params = await props.params;
  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/agreements/${params.agreementId}`,
    method: "POST",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function DELETE(
  request: NextRequest,
  props: { params: Promise<{ id: string; agreementId: string }> }
) {
  const params = await props.params;
  const { res, payload } = await fetchBackendJson({
    path: `/discount-tables/${params.id}/agreements/${params.agreementId}`,
    method: "DELETE",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
