import { NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";

export async function GET(request: Request, context: { params: Promise<{ customerId: string }> }) {
  try {
    const params = await context.params;
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    const { res, payload } = await fetchBackendJson({
      path: `/api/v1/customers/${encodeURIComponent(params.customerId)}/credit/profile`,
      method: "GET",
      query,
      requestHeaders: request.headers
    });
    if (res.ok) {
      return NextResponse.json(payload ?? {}, { status: res.status });
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar perfil de crédito" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 502, statusText: "Bad Gateway" }),
      payload: { message: err?.message ?? "Backend indisponível", code: "backend_unavailable" },
      defaultMessage: "Falha ao carregar perfil de crédito"
    });
  }
}
