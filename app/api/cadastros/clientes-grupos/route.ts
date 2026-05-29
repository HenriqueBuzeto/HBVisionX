import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);

  const backendQuery = new URLSearchParams();
  const q = query.get("q");
  if (q) backendQuery.set("query", q);
  const active = query.get("active");
  if (active) backendQuery.set("active", active);
  backendQuery.set("page", query.get("page") ?? "1");
  backendQuery.set("pageSize", query.get("pageSize") ?? "50");

  const { res, payload } = await fetchBackendJson({
    path: "/customer-groups",
    method: "GET",
    query: backendQuery,
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  const data = payload?.data ?? payload;
  const items = Array.isArray(data?.items) ? data.items : Array.isArray(data?.Items) ? data.Items : [];
  return NextResponse.json({ items, total: items.length, page: 1, pageSize: items.length || 50 });
}
