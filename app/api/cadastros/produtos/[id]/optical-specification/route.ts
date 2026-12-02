import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function PUT(request: NextRequest, props: { params: Promise<{ id: string }> }) {
  const params = await props.params;
  try {
    const body = await request.json().catch(() => ({}));
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}/optical-specification`,
      method: "PUT",
      body,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao atualizar especificação óptica" }, { status: res.status });
    }

    return NextResponse.json(payload);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
