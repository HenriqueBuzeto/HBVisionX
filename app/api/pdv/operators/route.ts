import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/pdv/operators",
      method: "GET",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar operadores" });
    }

    return Response.json(payload?.data ?? payload, { status: 200 });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro" },
      defaultMessage: "Erro"
    });
  }
}
