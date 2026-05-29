import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  try {
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);

    const { res, payload } = await fetchBackendJson({
      path: "/crm/birthdays",
      method: "GET",
      query,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    return NextResponse.json(payload?.data ?? payload);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
