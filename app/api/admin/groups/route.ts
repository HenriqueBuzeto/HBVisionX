import { jsonAction, jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
      const { res, payload } = await fetchBackendJson({
        path: "/api/v1/admin/enterprise-groups",
        method: "GET",
        query,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const rawData = (payload as any)?.data ?? payload;
        const items = Array.isArray(rawData) ? rawData : (rawData?.items ?? []);
        const total = typeof rawData?.total === "number" ? rawData.total : items.length;
        return jsonPaged({ items, page, pageSize, total });
      }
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

export async function POST(request: Request) {
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: "/admin/groups",
        method: "POST",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data, { status: 201 });
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao criar grupo" });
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
