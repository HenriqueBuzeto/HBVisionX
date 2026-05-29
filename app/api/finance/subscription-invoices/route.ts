import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);
    const params = url.searchParams;

    const { res, payload } = await fetchBackendJson({
      path: "/finance/subscription-invoices",
      method: "GET",
      requestHeaders: request.headers,
      query: params
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
