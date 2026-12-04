import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => ({}));
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}/barcodes`,
      method: "POST",
      body,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao adicionar cÃ³digo de barras" }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
