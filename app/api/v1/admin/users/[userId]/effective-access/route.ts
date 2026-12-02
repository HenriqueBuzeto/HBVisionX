import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, props: { params: Promise<{ userId: string }> }) {
  const params = await props.params;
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
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar relatório de acesso efetivo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
