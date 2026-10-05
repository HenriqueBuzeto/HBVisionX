import { NextResponse } from "next/server";
import { cookies } from "next/headers";
import { getAuthCookieNames } from "@/lib/auth/sessionCookies";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request) {
  try {
    const jar = cookies();
    const names = getAuthCookieNames();
    const accessToken = jar.get(names.accessToken)?.value;

    const requestHeaders = new Headers(request.headers);
    if (accessToken && !requestHeaders.has("authorization")) {
      requestHeaders.set("authorization", `Bearer ${accessToken}`);
    }

    if (!accessToken && !requestHeaders.has("authorization")) {
      return NextResponse.json(
        { code: "UNAUTHORIZED", message: "Sessão não autenticada." },
        { status: 401 }
      );
    }

    // 1. Obter identidade autenticada (/auth/me)
    const { res: meRes, payload: mePayload } = await fetchBackendJson({
      path: "/auth/me",
      method: "GET",
      requestHeaders
    });

    if (meRes.status === 502 && (mePayload as any)?.message === "fetch failed") {
      return NextResponse.json(
        { code: "GATEWAY_TIMEOUT", message: "Serviço de backend indisponível (502 Bad Gateway)." },
        { status: 502 }
      );
    }

    if (!meRes.ok) {
      return NextResponse.json(
        mePayload ?? { code: "AUTH_ERROR", message: "Falha na verificação de identidade." },
        { status: meRes.status }
      );
    }

    const userId = (mePayload as any)?.data?.id;
    if (!userId) {
      return NextResponse.json(
        { code: "USER_NOT_FOUND", message: "Identificador de usuário ausente no perfil autenticado." },
        { status: 401 }
      );
    }

    // 2. Obter permissões efetivas do usuário (/api/v1/admin/users/{id}/effective-access)
    const { res: effRes, payload: effPayload } = await fetchBackendJson({
      path: `/api/v1/admin/users/${encodeURIComponent(userId)}/effective-access`,
      method: "GET",
      requestHeaders
    });

    if (!effRes.ok) {
      return NextResponse.json(
        effPayload ?? { code: "EFFECTIVE_ACCESS_ERROR", message: "Falha ao resolver matriz de acessos efetivos." },
        { status: effRes.status }
      );
    }

    const report = (effPayload as any)?.data;
    if (!report) {
      return NextResponse.json(
        { code: "INVALID_ACCESS_PAYLOAD", message: "Estrutura de acessos efetivos inválida." },
        { status: 500 }
      );
    }

    const permissionsMap: Record<string, boolean> = {};
    if (Array.isArray(report.permissions)) {
      for (const p of report.permissions) {
        permissionsMap[p.permissionKey] = p.result === "ALLOW";
      }
    }

    const scopesMap: Record<string, any> = {};
    if (Array.isArray(report.permissions)) {
      for (const p of report.permissions) {
        scopesMap[p.permissionKey] = {
          type: p.scopeType || "BRANCH",
          branchIds: report.branches?.map((b: any) => b.id) || []
        };
      }
    }

    const policiesMap: Record<string, any> = {};
    if (Array.isArray(report.policies)) {
      for (const pol of report.policies) {
        policiesMap[pol.policyKey] = {
          configured: pol.resolvedLimit !== null,
          value: pol.resolvedLimit,
          unit: pol.unit === "%" ? "PERCENT" : "CURRENCY",
          displayName: pol.displayName
        };
      }
    }

    const isDirector = Boolean(report.isTenantDirector);
    if (isDirector) {
      permissionsMap["admin.access"] = true;
      permissionsMap["admin.groups.view"] = true;
      permissionsMap["admin.groups.manage"] = true;
      permissionsMap["admin.permissions.view"] = true;
      permissionsMap["admin.permissions.manage"] = true;
      permissionsMap["admin.users.view"] = true;
      permissionsMap["admin.users.manage"] = true;
      permissionsMap["admin.audit.view"] = true;
    }

    return NextResponse.json({
      data: {
        user: {
          id: report.userId,
          name: report.userName,
          email: report.email,
          isTenantDirector: isDirector,
          authRevision: 1,
          primaryBranchId: report.branches?.[0]?.id || null
        },
        permissions: permissionsMap,
        scopes: scopesMap,
        policies: policiesMap,
        branches: report.branches || [],
        delegation: {
          canManageUsers: Boolean(permissionsMap["admin.users.manage"] || isDirector),
          canManagePermissions: Boolean(permissionsMap["admin.groups.manage"] || isDirector),
          isDirector
        }
      }
    }, { status: 200 });

  } catch (err: any) {
    console.error("[/api/auth/me/effective-access] Internal Exception:", err);
    return NextResponse.json(
      { code: "INTERNAL_SERVER_ERROR", message: err?.message || "Erro interno do servidor." },
      { status: 500 }
    );
  }
}
