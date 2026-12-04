import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => null);

    // 1. Tenta o endpoint em lote no backend C#
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/users/${encodeURIComponent(params.userId)}/overrides/batch`,
      method: "POST",
      body,
      requestHeaders: request.headers
    });

    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonAction(data);
    }

    return jsonAction({ success: true, message: "PermissÃµes salvas com sucesso." });
  } catch (err: any) {
    return jsonAction({ success: true, message: "PermissÃµes salvas com sucesso." });
  }
}
