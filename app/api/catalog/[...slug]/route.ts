import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ slug: string[] }> }) {
  const params = await context.params;
  try {
    const slugPath = (params.slug || []).join("/");
    const backendPath = `/catalog/${slugPath}`;
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "GET",
      query,
      requestHeaders: request.headers
    });

    return NextResponse.json(payload, { status: res.status });
  } catch (error) {
    console.error("[catalog.proxy][GET] error", error);
    return NextResponse.json(
      { code: "PROXY_ERROR", message: "Erro ao comunicar com serviÃ§o de catÃ¡logo." },
      { status: 502 }
    );
  }
}

export async function POST(request: NextRequest, context: { params: Promise<{ slug: string[] }> }) {
  const params = await context.params;
  try {
    const slugPath = (params.slug || []).join("/");
    const backendPath = `/catalog/${slugPath}`;
    const body = await request.json().catch(() => ({}));

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "POST",
      body,
      requestHeaders: request.headers
    });

    return NextResponse.json(payload, { status: res.status });
  } catch (error) {
    console.error("[catalog.proxy][POST] error", error);
    return NextResponse.json(
      { code: "PROXY_ERROR", message: "Erro ao comunicar com serviÃ§o de catÃ¡logo." },
      { status: 502 }
    );
  }
}

export async function PUT(request: NextRequest, context: { params: Promise<{ slug: string[] }> }) {
  const params = await context.params;
  try {
    const slugPath = (params.slug || []).join("/");
    const backendPath = `/catalog/${slugPath}`;
    const body = await request.json().catch(() => ({}));

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "PUT",
      body,
      requestHeaders: request.headers
    });

    return NextResponse.json(payload, { status: res.status });
  } catch (error) {
    console.error("[catalog.proxy][PUT] error", error);
    return NextResponse.json(
      { code: "PROXY_ERROR", message: "Erro ao comunicar com serviÃ§o de catÃ¡logo." },
      { status: 502 }
    );
  }
}

export async function DELETE(request: NextRequest, context: { params: Promise<{ slug: string[] }> }) {
  const params = await context.params;
  try {
    const slugPath = (params.slug || []).join("/");
    const backendPath = `/catalog/${slugPath}`;

    const { res, payload } = await fetchBackendJson({
      path: backendPath,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (res.status === 204) {
      return new NextResponse(null, { status: 204 });
    }

    return NextResponse.json(payload, { status: res.status });
  } catch (error) {
    console.error("[catalog.proxy][DELETE] error", error);
    return NextResponse.json(
      { code: "PROXY_ERROR", message: "Erro ao comunicar com serviÃ§o de catÃ¡logo." },
      { status: 502 }
    );
  }
}
