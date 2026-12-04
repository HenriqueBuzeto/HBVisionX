import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { searchParams } = new URL(request.url);
    const purchaseOrderId = searchParams.get("purchaseOrderId");

    if (!purchaseOrderId) {
      return NextResponse.json({ error: "O parÃ¢metro 'purchaseOrderId' Ã© obrigatÃ³rio." }, { status: 400 });
    }

    const query = new URLSearchParams();
    query.set("purchaseOrderId", purchaseOrderId);

    const { res, payload } = await fetchBackendJson({
      path: `/api/supplier-invoices/${encodeURIComponent(params.id)}/run-divergences`,
      method: "POST",
      query,
      requestHeaders: new Headers(request.headers)
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao executar checagem de divergÃªncias." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: 200 });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}
