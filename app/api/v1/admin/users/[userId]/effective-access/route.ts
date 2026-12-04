import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/users/${encodeURIComponent(params.userId)}/effective-access`,
      method: "GET",
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonData(data);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar relatÃ³rio de acesso efetivo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
