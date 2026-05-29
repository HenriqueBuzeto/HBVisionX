import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export const runtime = "nodejs";

export async function GET(request: Request, ctx: { params: Promise<{ id: string }> }) {
  const { id } = await ctx.params;

  const { res, payload } = await fetchBackendJson({
    path: `/fiscal/files/${id}/download`,
    method: "GET",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return new Response(JSON.stringify(payload ?? { message: "Erro" }), {
      status: res.status,
      headers: { "content-type": "application/json" }
    });
  }

  const contentType = res.headers.get("content-type") ?? "application/octet-stream";
  const contentDisposition = res.headers.get("content-disposition") ?? "";
  const arrayBuffer = await res.arrayBuffer();

  return new Response(arrayBuffer, {
    status: 200,
    headers: {
      "content-type": contentType,
      ...(contentDisposition ? { "content-disposition": contentDisposition } : {})
    }
  });
}
