import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function DELETE(
  request: NextRequest,
  { params }: { params: { id: string; supplierId: string } }
) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}/suppliers/${encodeURIComponent(params.supplierId)}`,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao remover fornecedor" }, { status: res.status });
    }

    return NextResponse.json(payload ?? { success: true });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
