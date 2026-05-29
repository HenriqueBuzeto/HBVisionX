import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, { params }: { params: { id: string } }) {
  const { res, payload } = await fetchBackendJson({
    path: `/customer-groups/${params.id}`,
    method: "GET",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function PATCH(request: NextRequest, { params }: { params: { id: string } }) {
  const body = await request.json().catch(() => null);

  const { res, payload } = await fetchBackendJson({
    path: `/customer-groups/${params.id}`,
    method: "PATCH",
    body,
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}

export async function DELETE(request: NextRequest, { params }: { params: { id: string } }) {
  const { res, payload } = await fetchBackendJson({
    path: `/customer-groups/${params.id}`,
    method: "DELETE",
    requestHeaders: request.headers
  });

  return NextResponse.json(payload ?? null, { status: res.status });
}
