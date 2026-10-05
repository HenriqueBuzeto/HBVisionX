import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function POST(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/admin/demo/seed-sales",
      method: "POST",
      requestHeaders: request.headers
    });
    return NextResponse.json(payload ?? { success: true }, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao popular vendas" }, { status: 500 });
  }
}

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/admin/demo/seed-sales",
      method: "POST",
      requestHeaders: request.headers
    });
    return NextResponse.json(payload ?? { success: true }, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao popular vendas" }, { status: 500 });
  }
}
