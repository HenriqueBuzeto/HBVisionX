import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(
  request: Request,
  props: { params: Promise<{ branchId: string; path?: string[] }> }
) {
  const params = await props.params;
  try {
    const url = new URL(request.url);
    const subpath = params.path ? params.path.join("/") : "";
    const backendPath = `/api/v1/branches/${params.branchId}/optical-service-orders${subpath ? `/${subpath}` : ""}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "GET",
      requestHeaders: request.headers,
      query: url.searchParams,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno no servidor proxy" }, { status: 500 });
  }
}

export async function POST(
  request: Request,
  props: { params: Promise<{ branchId: string; path?: string[] }> }
) {
  const params = await props.params;
  try {
    const url = new URL(request.url);
    const body = await request.json().catch(() => ({}));
    const subpath = params.path ? params.path.join("/") : "";
    const backendPath = `/api/v1/branches/${params.branchId}/optical-service-orders${subpath ? `/${subpath}` : ""}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "POST",
      requestHeaders: request.headers,
      query: url.searchParams,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno no servidor proxy" }, { status: 500 });
  }
}

export async function PUT(
  request: Request,
  props: { params: Promise<{ branchId: string; path?: string[] }> }
) {
  const params = await props.params;
  try {
    const url = new URL(request.url);
    const body = await request.json().catch(() => ({}));
    const subpath = params.path ? params.path.join("/") : "";
    const backendPath = `/api/v1/branches/${params.branchId}/optical-service-orders${subpath ? `/${subpath}` : ""}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "PUT",
      requestHeaders: request.headers,
      query: url.searchParams,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno no servidor proxy" }, { status: 500 });
  }
}
