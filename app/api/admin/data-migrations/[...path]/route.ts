import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson, fetchBackendRaw } from "@/app/api/_proxy/backendFetch";

function joinPath(segments: string[] | undefined) {
  const safe = (segments ?? [])
    .map((s) => String(s).replace(/^\/+|\/+$/g, ""))
    .filter(Boolean);
  return `/api/admin/data-migrations${safe.length > 0 ? "/" + safe.join("/") : ""}`;
}

function pickBranchId(headers: Headers) {
  return headers.get("x-branch-id") || headers.get("x-auth-branch-id") || "";
}

async function proxyJson(request: Request, backendPath: string) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);
  const method = request.method;
  const body = method === "GET" || method === "HEAD" || method === "DELETE" ? undefined : await request.json().catch(() => undefined);

  const { res, payload } = await fetchBackendJson({
    path: backendPath,
    method,
    query,
    body,
    requestHeaders: request.headers
  });

  if (res.ok) {
    return new Response(JSON.stringify(payload), {
      status: res.status,
      headers: { "content-type": "application/json" }
    });
  }

  return jsonBackendError({ res, payload, defaultMessage: "Falha ao processar request" });
}

async function proxyMultipart(request: Request, backendPath: string) {
  const branchId = pickBranchId(request.headers);
  const contentType = request.headers.get("content-type") ?? "";

  const { res, payload } = await fetchBackendRaw({
    path: backendPath,
    method: request.method,
    requestHeaders: request.headers,
    headers: {
      ...(branchId ? { "X-Branch-Id": branchId } : {}),
      ...(contentType ? { "Content-Type": contentType } : {})
    },
    body: request.body as any
  });

  if (res.ok) {
    return new Response(JSON.stringify(payload), {
      status: res.status,
      headers: { "content-type": "application/json" }
    });
  }

  return jsonBackendError({ res, payload, defaultMessage: "Falha ao processar upload" });
}

export async function GET(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}

export async function POST(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);

  const contentType = request.headers.get("content-type") ?? "";
  if (contentType.includes("multipart/form-data")) {
    return proxyMultipart(request, backendPath);
  }

  return proxyJson(request, backendPath);
}

export async function DELETE(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}
