import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, context: { params: Promise<Promise<{ id: string }> | { id: string }> }) {
  try {
    const params = await ((await context.params) as any);
    const id = String(params?.id ?? "");

    const { res, payload } = await fetchBackendJson({
      path: `/finance/subscription-invoices/${id}/payment-link`,
      method: "GET",
      requestHeaders: request.headers
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
