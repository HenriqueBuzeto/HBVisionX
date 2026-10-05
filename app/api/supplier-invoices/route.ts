import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const { searchParams } = new URL(request.url);
    const status = searchParams.get("status");
    const search = searchParams.get("search");
    const page = searchParams.get("page") || "1";
    const pageSize = searchParams.get("pageSize") || "10";

    const query = new URLSearchParams();
    if (status) query.set("status", status);
    if (search) query.set("search", search);
    query.set("page", page);
    query.set("pageSize", pageSize);

    const { res, payload } = await fetchBackendJson({
      path: "/api/supplier-invoices",
      method: "GET",
      query,
      requestHeaders: new Headers(request.headers)
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao obter notas fiscais." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}
