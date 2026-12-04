import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);

    const { res, payload } = await fetchBackendJson({
      path: "/api/returns/sales/lookup",
      method: "GET",
      query: url.searchParams,
      requestHeaders: request.headers as any,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao buscar venda para devolução" }, { status: 500 });
  }
}

