import { jsonAction, jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/api/admin/system-health",
      method: "GET",
      requestHeaders: request.headers
    });

    if (res.ok) {
      return jsonAction(payload);
    }

    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar saúde do sistema" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
