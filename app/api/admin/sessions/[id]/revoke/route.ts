import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  try {
    const { id } = await context.params;
    const body = (await request.json().catch(() => null)) as any;

    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/sessions/${id}/revoke`,
        method: "POST",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data ?? null);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao revogar sessão" });
      }
    } catch {
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.sessions.manage");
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
