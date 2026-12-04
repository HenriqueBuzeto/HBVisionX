import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { parseQueryPaging, normalizeBackendListResult, jsonPaged, jsonBackendError } from "@/app/api/_proxy/responseNormalization";

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const productId = params.id;
    if (!productId) {
      return NextResponse.json({ message: "ID do produto invÃ¡lido" }, { status: 400 });
    }

    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    query.set("entityType", "Product");
    query.set("entityId", productId);

    const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 20, maxPageSize: 100 });

    const { res, payload } = await fetchBackendJson({
      path: "/admin/audit",
      method: "GET",
      query,
      requestHeaders: request.headers
    });

    if (res.ok) {
      const normalized = normalizeBackendListResult<any>({ payload, page, pageSize });
      return jsonPaged(normalized);
    }

    if (res.status === 403) {
      return NextResponse.json(
        { message: "Sem permissÃ£o para visualizar auditoria deste produto." },
        { status: 403 }
      );
    }

    return jsonBackendError({
      res,
      payload,
      defaultMessage: "Falha ao buscar histÃ³rico de auditoria do produto."
    });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro interno" }, { status: 500 });
  }
}
