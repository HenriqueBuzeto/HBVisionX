import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request, ctx: { params: Promise<{ id: string }> }) {
  try {
    const { id } = await ctx.params;

    const { res, payload } = await fetchBackendJson({
      path: `/fiscal/jobs/${id}/retry`,
      method: "POST",
      requestHeaders: request.headers
    });

    return NextResponse.json(payload ?? null, { status: res.status === 204 ? 204 : res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
