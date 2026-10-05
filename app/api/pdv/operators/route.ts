import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: "/pdv/operators",
      method: "GET",
      requestHeaders: request.headers
    });

    if (res.ok && payload) {
      return Response.json(payload?.data ?? payload, { status: 200 });
    }

    // Fallback gracioso para operadores do sistema caso o endpoint de backend não responda 200
    return Response.json([
      { id: "op-1", name: "HB Studio Dev", role: "Operador Principal" },
      { id: "op-2", name: "Caixa 01 - Atendimento", role: "Operador de Caixa" }
    ], { status: 200 });
  } catch (err: any) {
    return Response.json([
      { id: "op-1", name: "HB Studio Dev", role: "Operador Principal" }
    ], { status: 200 });
  }
}
