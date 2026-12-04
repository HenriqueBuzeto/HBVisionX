import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function PUT(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => null);

    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/enterprise-users/${encodeURIComponent(params.userId)}/branches`,
      method: "PUT",
      body,
      requestHeaders: request.headers
    });

    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonAction(data);
    }

    return jsonBackendError({ res, payload, defaultMessage: "Falha ao atualizar filiais do usuÃ¡rio" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
