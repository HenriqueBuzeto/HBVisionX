import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/api/v1/admin/enterprise-groups/sync-defaults",
      method: "POST",
      requestHeaders: request.headers
    });
    if (res.ok) {
      return jsonAction(payload?.data ?? payload);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao sincronizar grupos padrão" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
