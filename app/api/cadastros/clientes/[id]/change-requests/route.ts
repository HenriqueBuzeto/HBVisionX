import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}/change-requests`,
      method: "GET"
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const data = payload?.data ?? payload;
    if (data && Array.isArray(data.items)) return NextResponse.json({ items: data.items });
    if (Array.isArray(data)) return NextResponse.json({ items: data });
    return NextResponse.json({ items: [] });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;

    const { res, payload } = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}/change-requests`,
      method: "POST",
      body
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const data = payload?.data ?? payload;
    return NextResponse.json(data, { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

