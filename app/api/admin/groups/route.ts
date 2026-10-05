import { jsonAction, jsonBackendError, jsonPaged, normalizeBackendListResult, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { parseAuthFromHeaders, requirePermission } from "@/app/api/_registry/authz";
import { enrichAuthWithAccess } from "@/app/api/_access/enrichAuth";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { createProfile, listProfiles, writeAuditEvent } from "@/app/api/_access/storage";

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

    const items = await listProfiles();
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
    return jsonPaged({ items, page, pageSize, total: items.length });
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
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao criar grupo" });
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

    const legacyBody = (body ?? {}) as { name?: string; description?: string; permissionKeys?: any };
    if (!legacyBody?.name || typeof legacyBody.name !== "string") {
      return jsonBackendError({
        res: new Response(null, { status: 400, statusText: "Bad Request" }),
        payload: { message: "Campo `name` obrigatório.", code: "bad_request" }
      });
    }

    const created = await createProfile({
      name: legacyBody.name,
      description: typeof legacyBody.description === "string" ? legacyBody.description : undefined,
      permissionKeys: Array.isArray(legacyBody.permissionKeys) ? legacyBody.permissionKeys : [],
      createdBy: auth.name
    });

    await writeAuditEvent({
      userId: auth.userId,
      userName: auth.name,
      role: auth.role,
      branchId: auth.branchId,
      action: "PROFILE_CREATE",
      module: "admin",
      entity: "profile",
      recordId: created.id,
      result: "allowed",
      after: created,
      message: `Perfil criado: ${created.name}`
    });

    return jsonAction(created, { status: 201 });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
