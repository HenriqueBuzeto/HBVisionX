import { jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
      const { res, payload } = await fetchBackendJson({
        path: "/admin/permission-changes",
        method: "GET",
        query,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const normalized = normalizeBackendListResult<any>({ payload, page, pageSize });
        return jsonPaged(normalized);
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar mudanças" });
        } catch (err: any) {
      return jsonBackendError({
        res: new Response(null, { status: 502, statusText: "Bad Gateway" }),
        payload: { message: err?.message ?? "Backend indisponível", code: "backend_unavailable" },
        defaultMessage: "Falha ao comunicar com o servidor"
      });
    }
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
