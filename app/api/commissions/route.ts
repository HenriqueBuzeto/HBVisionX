import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);

    const { res, payload } = await fetchBackendJson({
      path: "/api/commissions",
      method: "GET",
      query: url.searchParams,
      requestHeaders: request.headers,
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao consultar comissões" }, { status: 500 });
  }
}
