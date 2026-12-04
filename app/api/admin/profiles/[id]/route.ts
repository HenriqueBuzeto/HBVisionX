import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { getProfile, patchProfile, writeAuditEvent } from "@/app/api/_access/storage";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/profiles/${encodeURIComponent(params.id)}`,
        method: "GET",
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonData(data);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar perfil" });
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

    const profile = await getProfile(params.id);
    if (!profile) {
      return jsonBackendError({
        res: new Response(null, { status: 404, statusText: "Not Found" }),
        payload: { message: "NÃ£o encontrado", code: "not_found" },
        defaultMessage: "NÃ£o encontrado"
      });
    }

    return jsonData(profile);
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}

export async function PATCH(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/profiles/${encodeURIComponent(params.id)}`,
        method: "PATCH",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao atualizar perfil" });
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

    const current = await getProfile(params.id);
    if (!current) {
      return jsonBackendError({
        res: new Response(null, { status: 404, statusText: "Not Found" }),
        payload: { message: "NÃ£o encontrado", code: "not_found" },
        defaultMessage: "NÃ£o encontrado"
      });
    }

    const legacyBody = (body ?? {}) as {
      name?: string;
      description?: string;
      status?: "active" | "inactive";
      permissionKeys?: any;
    };

    const next = await patchProfile({
      id: params.id,
      name: typeof legacyBody.name === "string" ? legacyBody.name : undefined,
      description: typeof legacyBody.description === "string" ? legacyBody.description : undefined,
      status:
        legacyBody.status === "active" || legacyBody.status === "inactive" ? legacyBody.status : undefined,
      permissionKeys: Array.isArray(legacyBody.permissionKeys) ? legacyBody.permissionKeys : undefined,
      updatedBy: auth.name
    });

    await writeAuditEvent({
      userId: auth.userId,
      userName: auth.name,
      role: auth.role,
      branchId: auth.branchId,
      action: "PROFILE_UPDATE",
      module: "admin",
      entity: "profile",
      recordId: next.id,
      result: "allowed",
      before: current,
      after: next,
      message: `Perfil atualizado: ${next.name}`
    });

    return jsonAction(next);
  } catch (err: any) {
    if (err?.message === "NotFound") {
      return jsonBackendError({
        res: new Response(null, { status: 404, statusText: "Not Found" }),
        payload: { message: "NÃ£o encontrado", code: "not_found" },
        defaultMessage: "NÃ£o encontrado"
      });
    }
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}

export async function DELETE(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/profiles/${encodeURIComponent(params.id)}`,
        method: "DELETE",
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data ?? null);
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao remover perfil" });
      }
    } catch {
      // fallback below
    }

    return jsonBackendError({
      res: new Response(null, { status: 404, statusText: "Not Found" }),
      payload: { message: "NÃ£o encontrado", code: "not_found" },
      defaultMessage: "NÃ£o encontrado"
    });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
