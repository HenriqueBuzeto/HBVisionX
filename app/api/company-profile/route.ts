import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/company-profile",
      method: "GET",
      requestHeaders: request.headers
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: Request) {
  try {
    const body = await request.json().catch(() => null);

    const { res, payload } = await fetchBackendJson({
      path: "/company-profile",
      method: "POST",
      requestHeaders: request.headers,
      body
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PUT(request: Request) {
  try {
    const body = await request.json().catch(() => null);

    const { res, payload } = await fetchBackendJson({
      path: "/company-profile",
      method: "PUT",
      requestHeaders: request.headers,
      body
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
