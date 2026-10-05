import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest) {
  const body = await request.json();
  const { res, payload } = await fetchBackendJson({
    path: `/api/stock-inventories`,
    method: "POST",
    requestHeaders: request.headers,
    body
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro ao criar inventário" }, { status: res.status });
  }

  return NextResponse.json(payload);
}

export async function GET(request: NextRequest) {
  // We can add a GET list inventories later, for now just a stub if needed
  return NextResponse.json({ items: [] });
}
