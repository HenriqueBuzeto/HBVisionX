import { jsonAction, jsonBackendError, jsonData } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/user-profiles/${encodeURIComponent(params.userId)}`,
        method: "GET",
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        const normalized =
          data && typeof data === "object"
            ? {
                userId: (data as any).userId ?? params.userId,
                profileIds: Array.isArray((data as any).profileIds) ? (data as any).profileIds : [],
                updatedAt: (data as any).updatedAt ?? new Date().toISOString(),
                updatedBy: (data as any).updatedBy ?? "Sistema"
              }
            : {
                userId: params.userId,
                profileIds: [],
                updatedAt: new Date().toISOString(),
                updatedBy: "Sistema"
              };
        return jsonData(normalized);
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar perfis do usuÃ¡rio" });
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

export async function PUT(request: Request, context: { params: Promise<{ userId: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    try {
      const { res, payload } = await fetchBackendJson({
        path: `/admin/user-profiles/${encodeURIComponent(params.userId)}`,
        method: "PATCH",
        body,
        requestHeaders: request.headers
      });
      if (res.ok) {
        const data = payload?.data ?? payload;
        const normalized =
          data && typeof data === "object"
            ? {
                userId: (data as any).userId ?? params.userId,
                profileIds: Array.isArray((data as any).profileIds) ? (data as any).profileIds : [],
                updatedAt: (data as any).updatedAt ?? new Date().toISOString(),
                updatedBy: (data as any).updatedBy ?? "Sistema"
              }
            : {
                userId: params.userId,
                profileIds: [],
                updatedAt: new Date().toISOString(),
                updatedBy: "Sistema"
              };
        return jsonAction(normalized);
      }
      return jsonBackendError({ res, payload, defaultMessage: "Falha ao atualizar perfis do usuÃ¡rio" });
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
