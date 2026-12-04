import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/enterprise-groups/${encodeURIComponent(params.id)}/reset-defaults`,
      method: "POST",
      requestHeaders: request.headers
    });
    if (res.ok) {
      return jsonAction(payload?.data ?? payload);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao restaurar permissÃµes padrÃ£o do grupo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
