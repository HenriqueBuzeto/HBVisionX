import { jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { listAuditEvents } from "@/app/api/_access/storage";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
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
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar auditoria" });
      }
    } catch {
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.audit.view");
    if (!decision.allowed) {
      return jsonBackendError({
        res: new Response(null, { status: 403, statusText: "Forbidden" }),
        payload: { message: decision.reason, code: "forbidden" },
        defaultMessage: "Acesso negado"
      });
    }

    const url = new URL(request.url);
    const limit = Number(url.searchParams.get("limit") ?? "200");
    const moduleFilter = url.searchParams.get("module") ?? undefined;
    const action = url.searchParams.get("action") ?? undefined;
    const userId = url.searchParams.get("userId") ?? undefined;

    const items = await listAuditEvents({
      limit: Number.isFinite(limit) ? limit : 200,
      module: moduleFilter,
      action,
      userId
    });

    const { page, pageSize } = parseQueryPaging(new URLSearchParams(url.searchParams), { page: 1, pageSize: 200, maxPageSize: 200 });
    return jsonPaged({ items, page, pageSize, total: items.length });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
