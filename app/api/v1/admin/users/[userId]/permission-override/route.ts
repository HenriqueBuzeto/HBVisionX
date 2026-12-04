import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => null);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/admin/users/${encodeURIComponent(params.userId)}/permission-override`,
      method: "POST",
      body,
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonAction(data);
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao definir override de permissÃ£o" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
