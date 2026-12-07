import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function POST(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/users/${encodeURIComponent(params.userId)}/overrides`,
        method: "POST",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data);
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao salvar exceÃ§Ã£o" });
        } catch (err: any) {
      return jsonBackendError({
        res: new Response(null, { status: 502, statusText: "Bad Gateway" }),
        payload: { message: err?.message ?? "Backend indisponível", code: "backend_unavailable" },
        defaultMessage: "Falha ao comunicar com o servidor"
      });
    }
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
