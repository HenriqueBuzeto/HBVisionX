import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: NextRequest, context: { params: Promise<{ path?: string[] }> }) {
  const params = await context.params;
  try {
    const searchParams = request.nextUrl.search;
    const pathString = params.path ? params.path.join("/") : "";
    const endpoint = `/optical-service-orders${pathString ? `/${pathString}` : ""}${searchParams}`;

    const { res, payload } = await fetchBackendJson({
      path: endpoint,
      method: "GET",
      requestHeaders: request.headers,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno" }, { status: 400 });
  }
}

export async function POST(request: NextRequest, context: { params: Promise<{ path?: string[] }> }) {
  const params = await context.params;
  try {
    const body = await request.json();
    const pathString = params.path ? params.path.join("/") : "";
    const endpoint = `/optical-service-orders${pathString ? `/${pathString}` : ""}`;

    const { res, payload } = await fetchBackendJson({
      path: endpoint,
      method: "POST",
      requestHeaders: request.headers,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno" }, { status: 400 });
  }
}

export async function PUT(request: NextRequest, context: { params: Promise<{ path?: string[] }> }) {
  const params = await context.params;
  try {
    const body = await request.json();
    const pathString = params.path ? params.path.join("/") : "";
    const endpoint = `/optical-service-orders${pathString ? `/${pathString}` : ""}`;

    const { res, payload } = await fetchBackendJson({
      path: endpoint,
      method: "PUT",
      requestHeaders: request.headers,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno" }, { status: 400 });
  }
}
