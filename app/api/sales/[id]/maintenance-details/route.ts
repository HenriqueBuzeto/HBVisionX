import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, { params }: { params: { id: string } }) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/sales/${params.id}/maintenance-details`,
      method: "GET",
      requestHeaders: request.headers as any
    });

    return NextResponse.json(payload ?? null, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro ao carregar detalhes" }, { status: 400 });
  }
}
