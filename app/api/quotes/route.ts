import { jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 20, maxPageSize: 100 });
    
    const { res, payload } = await fetchBackendJson({
      path: "/api/quotes",
      method: "GET",
      query,
      requestHeaders: request.headers
    });
    
    if (res.ok) {
      const normalized = normalizeBackendListResult<any>({ payload, page, pageSize });
      return jsonPaged(normalized);
    }
    
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar cotações" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro interno no proxy"
    });
  }
}

export async function POST(request: Request) {
  try {
    const body = await request.json().catch(() => null);
    
    const { res, payload } = await fetchBackendJson({
      path: "/api/quotes",
      method: "POST",
      body,
      requestHeaders: request.headers
    });
    
    if (res.ok) {
      return Response.json(payload, { status: res.status });
    }
    
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao criar cotação" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro interno no proxy"
    });
  }
}
