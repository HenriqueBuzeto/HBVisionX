import { fetchBackendRaw } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, ctx: { params: Promise<{ id: string }> }) {
  const { id } = await ctx.params;

  const { res, payload } = await fetchBackendRaw({
    path: `/fiscal/documents/${id}/download/xml`,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return new Response(typeof payload === "string" ? payload : JSON.stringify(payload ?? { message: "Erro" }), {
      status: res.status,
      headers: { "content-type": "application/json" }
    });
  }

  const contentType = res.headers.get("content-type") ?? "application/xml";
  const contentDisposition = res.headers.get("content-disposition") ?? "";
  const bodyContent = typeof payload === "string" ? payload : JSON.stringify(payload);

  return new Response(bodyContent, {
    status: 200,
    headers: {
      "content-type": contentType,
      ...(contentDisposition ? { "content-disposition": contentDisposition } : {})
    }
  });
}
