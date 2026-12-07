import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import type { PermissionKey } from "@/features/registry/security/permissions";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/api/v1/admin/enterprise-groups/${encodeURIComponent(params.id)}`,
        method: "GET",
        requestHeaders: request.headers
      });
      if (res.ok) {
        const raw = (payload as any)?.data ?? payload;
        const permissionCodes = Array.isArray(raw?.permissions)
          ? raw.permissions.filter((p: any) => p.accessMode === "allow").map((p: any) => p.code || p.permissionKey)
          : (raw?.permissionCodes ?? raw?.permissionKeys ?? []);
        return jsonData({
          ...raw,
          permissionCodes
        });
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar grupo" });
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

export async function PUT(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const permissionCodes: string[] = Array.isArray(body?.permissionCodes) ? body.permissionCodes : [];
      const backendBody = {
        permissions: permissionCodes.map((code) => ({
          permissionCode: code,
          accessMode: "allow"
        }))
      };

      const { res, payload } = await fetchBackendJson({
        path: `/api/v1/admin/enterprise-groups/${encodeURIComponent(params.id)}`,
        method: "PUT",
        body: backendBody,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data);
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao salvar permissÃµes" });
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
