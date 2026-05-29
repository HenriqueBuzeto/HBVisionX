import { jsonAction, jsonBackendError, jsonPaged, parseQueryPaging } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: Request) {
  try {
    try {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);
      const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
      const { res, payload } = await fetchBackendJson({
        path: "/admin/user-profiles",
        method: "GET",
        query,
        requestHeaders: request.headers
      });

      if (res.ok) {
        const data = payload?.data ?? payload;
        const rawItems =
          data && Array.isArray((data as any).items)
            ? (data as any).items
            : Array.isArray(data)
              ? data
              : [];

        const now = new Date().toISOString();
        const items = rawItems.map((row: any) => {
          const obj = row && typeof row === "object" ? row : {};
          const profileIds = Array.isArray(obj.profileIds) ? obj.profileIds.filter((v: any) => typeof v === "string") : [];
          const userId = typeof obj.userId === "string" ? obj.userId : "";
          const updatedAt = typeof obj.updatedAt === "string" ? obj.updatedAt : now;
          const updatedBy = typeof obj.updatedBy === "string" ? obj.updatedBy : "Sistema";

          return {
            ...obj,
            userId,
            profileIds,
            updatedAt,
            updatedBy
          };
        });

        return jsonPaged({ items, page, pageSize, total: items.length });
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao carregar vínculos" });
      }
    } catch {
      // fallback below
    }

    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);
    const { page, pageSize } = parseQueryPaging(query, { page: 1, pageSize: 200, maxPageSize: 200 });
    return jsonPaged({ items: [], page, pageSize, total: 0 });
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
    const body = (await request.json().catch(() => null)) as any;

    try {
      const { res, payload } = await fetchBackendJson({
        path: "/admin/user-profiles",
        method: "POST",
        body,
        requestHeaders: request.headers
      });

      if (res.ok) {
        const data = payload?.data ?? payload;
        return jsonAction(data, { status: 201 });
      }
      if (res.status !== 404) {
        return jsonBackendError({ res, payload, defaultMessage: "Falha ao vincular" });
      }
    } catch {
      // fallback below
    }

    return jsonBackendError({
      res: new Response(null, { status: 404, statusText: "Not Found" }),
      payload: { message: "Não encontrado", code: "not_found" },
      defaultMessage: "Não encontrado"
    });
  } catch (err: any) {
    return jsonBackendError({
      res: new Response(null, { status: 400, statusText: "Bad Request" }),
      payload: { message: err?.message ?? "Erro", code: "bad_request" },
      defaultMessage: "Erro"
    });
  }
}
