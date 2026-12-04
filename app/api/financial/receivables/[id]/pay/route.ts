import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => ({}));
    const { res, payload } = await fetchBackendJson({
      path: `/financial/receivables/${params.id}/pay`,
      method: "POST",
      requestHeaders: request.headers,
      body,
    });
    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
