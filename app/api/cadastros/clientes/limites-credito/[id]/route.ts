import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  const { res, payload } = await fetchBackendJson({
    path: `/customer-credit-limits/${params.id}`,
    method: "GET",
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function PUT(request: NextRequest, props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  const body = await request.json().catch(() => ({}));

  const { res, payload } = await fetchBackendJson({
    path: `/customer-credit-limits/${params.id}`,
    method: "PUT",
    body,
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function DELETE(request: NextRequest, props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  const { res, payload } = await fetchBackendJson({
    path: `/customer-credit-limits/${params.id}`,
    method: "DELETE",
    requestHeaders: request.headers,
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
