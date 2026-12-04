import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { getUserProfiles, setUserProfiles, writeAuditEvent } from "@/app/api/_access/storage";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/user-profiles/${encodeURIComponent(params.userId)}`,
        method: "GET",
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        const normalized =
          data && typeof data === "object"
            ? {
                userId: (data as any).userId ?? params.userId,
                profileIds: Array.isArray((data as any).profileIds) ? (data as any).profileIds : [],
                updatedAt: (data as any).updatedAt ?? new Date().toISOString(),
                updatedBy: (data as any).updatedBy ?? "Sistema"
              }
            : {
                userId: params.userId,
                profileIds: [],
                updatedAt: new Date().toISOString(),
                updatedBy: "Sistema"
              };
        return jsonData(normalized);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar perfis do usuÃ¡rio" });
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

    const current = await getUserProfiles(params.userId);
    return jsonData(current);
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}

export async function PUT(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/user-profiles/${encodeURIComponent(params.userId)}`,
        method: "PATCH",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        const normalized =
          data && typeof data === "object"
            ? {
                userId: (data as any).userId ?? params.userId,
                profileIds: Array.isArray((data as any).profileIds) ? (data as any).profileIds : [],
                updatedAt: (data as any).updatedAt ?? new Date().toISOString(),
                updatedBy: (data as any).updatedBy ?? "Sistema"
              }
            : {
                userId: params.userId,
                profileIds: [],
                updatedAt: new Date().toISOString(),
                updatedBy: "Sistema"
              };
        return jsonAction(normalized);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao atualizar perfis do usuÃ¡rio" });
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

    const legacyBody = (body ?? {}) as { profileIds?: unknown };
    const profileIds = Array.isArray(legacyBody.profileIds)
      ? legacyBody.profileIds.filter((v) => typeof v === "string")
      : [];

    const before = await getUserProfiles(params.userId);
    const next = await setUserProfiles({ userId: params.userId, profileIds, updatedBy: auth.name });

    await writeAuditEvent({
      userId: auth.userId,
      userName: auth.name,
      role: auth.role,
      branchId: auth.branchId,
      action: "USER_PROFILES_SET",
      module: "admin",
      entity: "user_profiles",
      recordId: params.userId,
      result: "allowed",
      before,
      after: next,
      message: `Perfis do usuÃ¡rio atualizados: ${params.userId}`
    });

    return jsonAction(next);
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
