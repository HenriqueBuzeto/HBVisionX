import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);

    const { res, payload } = await fetchBackendJson({
      path: "/fiscal/documents",
      method: "GET",
      query,
      requestHeaders: request.headers
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
