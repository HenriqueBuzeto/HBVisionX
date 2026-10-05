import { jsonAction, jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
      const { res, payload } = await fetchBackendJson({
        path: "/admin/users",
        method: "GET",
        query,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const normalized = normalizeBackendListResult<any>({ payload, page, pageSize });
        return jsonPaged(normalized);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar usuários" });
      }
    } catch {
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.users.manage");
    if (!decision.allowed) {
      return jsonBackendError({
        res: new Response(null, { status: 403, statusText: "Forbidden" }),
        payload: { message: decision.reason, code: "forbidden" },
        defaultMessage: "Acesso negado"
      });
    }

    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
    return jsonPaged({ items: [], page, pageSize, total: 0 });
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
        path: "/admin/users",
        method: "POST",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data, { status: 201 });
      }
      if (res.status !== 404) {
        console.error("[api/admin/users POST Error from backend]", { status: res.status, payload, body });
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao criar usuário" });
      }
    } catch (e: any) {
      console.error("[api/admin/users POST Exception]", e);
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.users.manage");
    if (!decision.allowed) {
      return jsonBackendError({
        res: new Response(null, { status: 403, statusText: "Forbidden" }),
        payload: { message: decision.reason, code: "forbidden" },
        defaultMessage: "Acesso negado"
      });
    }

    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: "Não suportado no modo legado.", code: "bad_request" },
      defaultMessage: "Erro"
    });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
