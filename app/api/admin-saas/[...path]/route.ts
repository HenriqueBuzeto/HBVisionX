import { jsonBackendError } from "@/app/api/_proxy/responseNormalization";
import { fetchBackendJson, fetchBackendRaw } from "@/app/api/_proxy/backendFetch";

function joinPath(segments: string[] | undefined) {
  const safe = (segments ?? []).map((s) => String(s).replace(/^\/+|\/+$/g, "")).filter(Boolean);
  return `/admin-saas/${safe.join("/")}`;
}

async function proxyJson(request: Request, backendPath: string) {
  const url = new URL(request.url);
  const query = new URLSearchParams(url.searchParams);
  const method = request.method;
  const body = method === "GET" || method === "HEAD" ? undefined : await request.json().catch(() => null);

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

  return new Response(JSON.stringify(payload), {
    status: res.status,
    headers: { "content-type": "application/json" }
  });
}

export async function GET(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}

export async function POST(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}

export async function PUT(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}

export async function DELETE(request: Request, ctx: { params: Promise<{ path?: string[] }> }) {
  const params = await ctx.params;
  const backendPath = joinPath(params.path);
  return proxyJson(request, backendPath);
}
