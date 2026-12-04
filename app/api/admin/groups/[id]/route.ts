import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { getProfile, patchProfile } from "@/app/api/_access/storage";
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
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar grupo" });
      }
    } catch {
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.profiles.manage");
    if (!decision.allowed) {
      return jsonBackendError({
        res: new Response(null, { status: 403, statusText: "Forbidden" }),
        payload: { message: decision.reason, code: "forbidden" },
        defaultMessage: "Acesso negado"
      });
    }

    const group = await getProfile(params.id);
    if (!group) {
      return jsonBackendError({
        res: new Response(null, { status: 404, statusText: "Not Found" }),
        payload: { message: "NÃ£o encontrado", code: "not_found" },
        defaultMessage: "NÃ£o encontrado"
      });
    }

    return jsonData({ group, permissionCodes: group.permissionKeys ?? [] });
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
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao salvar permissÃµes" });
      }
    } catch {
      // fallback to legacy implementation
    }

    const rawAuth = parseAuthFromHeaders(request.headers);
    const auth = await enrichAuthWithAccess(rawAuth);

    const decision = requirePermission(auth, "admin.profiles.manage");
    if (!decision.allowed) {
      return jsonBackendError({
        res: new Response(null, { status: 403, statusText: "Forbidden" }),
        payload: { message: decision.reason, code: "forbidden" },
        defaultMessage: "Acesso negado"
      });
    }

    const legacyBody = (body ?? {}) as { permissionCodes?: unknown };
    const permissionKeys = Array.isArray(legacyBody.permissionCodes)
      ? (legacyBody.permissionCodes.filter((v) => typeof v === "string") as PermissionKey[])
      : [];

    const next = await patchProfile({ id: params.id, permissionKeys, updatedBy: auth.name });
    return jsonAction({ groupId: params.id, permissionCodes: next.permissionKeys ?? [] });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
