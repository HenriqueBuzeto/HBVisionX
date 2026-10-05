import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/api/seller-profiles/available",
      method: "GET",
      requestHeaders: request.headers
    });
    
    if (res.ok) {
      return Response.json(payload, { status: res.status });
    }
    
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar vendedores" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro interno no proxy"
    });
  }
}
