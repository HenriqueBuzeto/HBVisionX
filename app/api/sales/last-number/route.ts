import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/sales/last-number",
      method: "GET",
      requestHeaders: request.headers as any
    });

    return NextResponse.json(payload ?? { lastSaleNumber: "0", nextSaleNumber: 1 }, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao obter número da última venda" }, { status: 400 });
  }
}
