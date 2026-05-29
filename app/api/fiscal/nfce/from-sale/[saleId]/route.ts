import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, ctx: { params: Promise<{ saleId: string }> }) {
  try {
    const { saleId } = await ctx.params;

    const { res, payload } = await fetchBackendJson({
      path: `/fiscal/nfce/from-sale/${saleId}`,
      method: "POST",
      requestHeaders: request.headers
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
