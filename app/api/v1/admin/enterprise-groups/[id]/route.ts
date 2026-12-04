import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/enterprise-groups/${encodeURIComponent(params.id)}`,
      method: "GET",
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonData(data);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar detalhes do grupo corporativo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}

export async function PUT(request: Request, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => null);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/enterprise-groups/${encodeURIComponent(params.id)}`,
      method: "PUT",
      body,
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonAction(data);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao atualizar grupo corporativo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
