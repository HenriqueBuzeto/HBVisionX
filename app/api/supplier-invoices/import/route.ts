import { NextResponse } from "next/server";
import { fetchBackendRaw } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request) {
  try {
    const { searchParams } = new URL(request.url);
    const branchId = searchParams.get("branchId");

    if (!branchId) {
      return NextResponse.json({ error: "O parâmetro 'branchId' é obrigatório." }, { status: 400 });
    }

    const idempotencyKey = request.headers.get("X-Idempotency-Key");
    if (!idempotencyKey) {
      return NextResponse.json({ error: "O cabeçalho 'X-Idempotency-Key' é obrigatório." }, { status: 400 });
    }

    const formData = await request.formData();

    const query = new URLSearchParams();
    query.set("branchId", branchId);

    const { res, payload } = await fetchBackendRaw({
      path: "/api/supplier-invoices/import",
      method: "POST",
      query,
      body: formData as any,
      headers: {
        "X-Idempotency-Key": idempotencyKey
      },
      requestHeaders: new Headers(request.headers)
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { error: "Erro ao importar XML." }, { status: res.status });
    }

    return NextResponse.json(payload, { status: res.status });
  } catch (error: any) {
    return NextResponse.json({ error: error.message ?? "Erro interno do servidor." }, { status: 500 });
  }
}
