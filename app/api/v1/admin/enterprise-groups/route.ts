import { NextResponse } from "next/server";
import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    const url = new URL(request.url);
    const { res, payload } = await fetchBackendJson({
      path: "/api/v1/admin/enterprise-groups",
      method: "GET",
      query: url.searchParams,
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return NextResponse.json({ data: Array.isArray(data) ? data : (data?.items ?? []) });
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar grupos corporativos" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}

export async function POST(request: Request) {
  try {
    const body = await request.json().catch(() => null);
    const { res, payload } = await fetchBackendJson({
      path: "/api/v1/admin/enterprise-groups",
      method: "POST",
      body,
      requestHeaders: request.headers
    });
    if (res.ok) {
      const data = payload?.data ?? payload;
      return jsonAction(data, { status: 201 });
    }
    return jsonBackendError({ res, payload, defaultMessage: "Falha ao criar grupo corporativo" });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
