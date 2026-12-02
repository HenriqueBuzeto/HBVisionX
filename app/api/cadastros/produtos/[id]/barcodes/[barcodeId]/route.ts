import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function DELETE(
  request: NextRequest,
  props: { params: Promise<{ id: string; barcodeId: string }> }
) {
  const params = await props.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}/barcodes/${encodeURIComponent(params.barcodeId)}`,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao excluir código de barras" }, { status: res.status });
    }

    return NextResponse.json(payload);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
