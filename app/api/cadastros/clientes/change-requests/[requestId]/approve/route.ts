import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ requestId: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;

    const { res, payload } = await fetchBackendJson({
      path: `/customers/change-requests/${encodeURIComponent(params.requestId)}/approve`,
      method: "POST",
      body
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const data = payload?.data ?? payload;
    return NextResponse.json(data);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

