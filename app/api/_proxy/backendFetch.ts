import { NextResponse } from "next/server";
import { getAccessTokenFromCookies } from "@/app/api/_proxy/backendAuth";
import { cookies } from "next/headers";
import { getAuthCookieNames, setAuthCookies } from "@/lib/auth/sessionCookies";
import { SessionRefreshCoordinator } from "@/lib/auth/sessionRefreshCoordinator";
// Increase undici client timeouts for large migrations
try {
  const { Agent, setGlobalDispatcher } = require("undici");
  setGlobalDispatcher(new Agent({
    headersTimeout: 15 * 60 * 1000, // 15 minutes
    bodyTimeout: 15 * 60 * 1000,    // 15 minutes
    connectTimeout: 60 * 1000       // 1 minute
  }));
} catch (e) {
  console.warn("Could not set custom undici Agent dispatcher", e);
}


type FetchBackendJsonInput = {
  path: string;
  method: string;
  query?: URLSearchParams;
  body?: unknown;
  requestHeaders?: Headers;
};

type FetchBackendRawInput = {
  path: string;
  method: string;
  query?: URLSearchParams;
  headers?: Record<string, string>;
  body?: BodyInit | null;
  requestHeaders?: Headers;
};

function getBackendBaseUrl() {
  const configured = process.env.BACKEND_INTERNAL_URL || process.env.BACKEND_API_URL;
  if (!configured && process.env.VERCEL === "1") {
    throw new Error("Backend service binding is missing.");
  }
  const url = new URL(configured || "http://localhost:7000");
  if (!["http:", "https:"].includes(url.protocol) || url.username || url.password || url.search || url.hash) {
    throw new Error("Invalid backend service URL.");
  }
  return url.toString().replace(/\/+$/, "");
}

function parseJwt(token: string) {
  try {
    const base64Url = token.split('.')[1];
    if (!base64Url) return null;
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(atob(base64).split('').map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2)).join(''));
    return JSON.parse(jsonPayload);
  } catch {
    return null;
  }
}

async function getTenantId(requestHeaders?: Headers, resolvedToken?: string | null) {
  // 1. A fonte primária de verdade soberana é o token JWT da identidade autenticada
  const token = resolvedToken === undefined ? await getAccessTokenFromCookies(requestHeaders) : resolvedToken;
  if (token) return String(parseJwt(token)?.tenant_id ?? "");

  // 2. Se não autenticado, aceita identificador explícito do cliente (ex: subdomínio/cabeçalho de roteamento)
  const headerTenant = requestHeaders?.get("x-tenant-id") || requestHeaders?.get("X-Tenant-Id");
  if (headerTenant) {
    return headerTenant;
  }

  // 3. Antes do login, não existe tenant assumido
  return "";
}

async function getBranchId(requestHeaders?: Headers, resolvedToken?: string | null) {
  const token = resolvedToken === undefined ? await getAccessTokenFromCookies(requestHeaders) : resolvedToken;
  if (token) {
    const payload = parseJwt(token);
    if (payload?.branch_id) {
      return String(payload.branch_id);
    }
  }

  const headerBranch = (
    requestHeaders?.get("x-branch-id") ||
    requestHeaders?.get("X-Branch-Id") ||
    requestHeaders?.get("x-auth-branch-id")
  );
  if (headerBranch) {
    return headerBranch;
  }

  return "";
}

function buildUrl(path: string, query?: URLSearchParams) {
  const baseUrl = getBackendBaseUrl();
  let normalizedPath = path.startsWith("/") ? path : `/${path}`;

  const apiPrefixedPaths = [
    "/admin",
    "/customers",
    "/catalog",
    "/financial",
    "/reports",
    "/work-orders",
    "/purchase-orders",
    "/professions",
    "/origins",
    "/lgpd",
    "/public",
    "/internal",
    "/ecosystem",
    "/customer-tags",
    "/customer-groups",
    "/customer",
    "/customer-auth",
    "/communications",
    "/quotes",
    "/sales-orders",
    "/seller-profiles"
  ];

  const needsApiPrefix = apiPrefixedPaths.some(p => 
    normalizedPath === p || normalizedPath.startsWith(p + "/")
  );

  if (needsApiPrefix && !normalizedPath.startsWith("/api/")) {
    normalizedPath = `/api${normalizedPath}`;
  }

  const url = new URL(`${baseUrl}${normalizedPath}`);

  if (query) {
    query.forEach((value, key) => {
      url.searchParams.set(key, value);
    });
  }

  return url;
}

type RefreshedSession = Parameters<typeof setAuthCookies>[0];
const refreshCoordinator = new SessionRefreshCoordinator<RefreshedSession | null>();

async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
  let refreshToken: string | null = null;
  try {
    const jar = await cookies();
    const names = getAuthCookieNames();
    refreshToken = jar.get(names.refreshToken)?.value ?? null;
  } catch {}

  if (!refreshToken && requestHeaders) {
    const name = getAuthCookieNames().refreshToken;
    const entry = (requestHeaders.get("cookie") ?? "").split(";").map(value => value.trim()).find(value => value.startsWith(name + "="));
    if (entry) {
      try { refreshToken = decodeURIComponent(entry.slice(name.length + 1)); } catch { return null; }
    }
  }
  if (!refreshToken) return null;

  const credential = refreshToken;
  const session = await refreshCoordinator.run(credential, async () => {
    const res = await fetch(buildUrl("/auth/refresh").toString(), {
      method: "POST",
      headers: { Accept: "application/json", "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken: credential }),
      cache: "no-store",
      signal: AbortSignal.timeout(30000),
    });
    if (!res.ok) return null;
    const payload = await res.json().catch(() => null);
    const data = payload?.data ?? payload;
    const accessToken = String(data?.accessToken ?? "");
    const nextRefreshToken = String(data?.refreshToken ?? "");
    if (!accessToken || !nextRefreshToken) return null;
    return {
      accessToken,
      refreshToken: nextRefreshToken,
      accessMaxAgeSeconds: Number(data?.accessTokenExpiresInSeconds ?? 900),
      refreshMaxAgeSeconds: Number(data?.refreshTokenExpiresInSeconds ?? 1209600),
    };
  }).catch(() => null);

  if (!session) return null;
  // Each caller must update its own response cookies, not the initiating
  // request's cookie context.
  try { await setAuthCookies(session); } catch { return null; }
  return session.accessToken;
}

export function validateBffCsrf(method: string, requestHeaders?: Headers): { ok: true } | { ok: false; code: string; message: string } {
  const m = (method || "GET").toUpperCase();
  if (m === "GET" || m === "HEAD" || m === "OPTIONS" || !requestHeaders) {
    return { ok: true };
  }

  const origin = requestHeaders.get("origin");
  const host = requestHeaders.get("x-forwarded-host") || requestHeaders.get("host");
  if (origin && host) {
    try {
      const originHost = new URL(origin).host.toLowerCase();
      if (originHost !== host.toLowerCase()) {
        return { ok: false, code: "csrf_origin_mismatch", message: "Origem inválida para requisição de escrita." };
      }
    } catch {
      return { ok: false, code: "csrf_origin_invalid", message: "Cabeçalho Origin inválido." };
    }
  }

  const headerToken = requestHeaders.get("x-xsrf-token") || requestHeaders.get("x-csrf-token");
  if (headerToken !== null) {
    const cookieHeader = requestHeaders.get("cookie") ?? "";
    const xsrfEntry = cookieHeader
      .split(";")
      .map((v) => v.trim())
      .find((v) => v.startsWith("XSRF-TOKEN="));
    const cookieToken = xsrfEntry ? decodeURIComponent(xsrfEntry.slice("XSRF-TOKEN=".length)) : "";
    if (!cookieToken || cookieToken !== headerToken) {
      return { ok: false, code: "csrf_token_mismatch", message: "Token CSRF inválido ou ausente." };
    }
  }

  return { ok: true };
}

export async function fetchBackendJson(input: FetchBackendJsonInput) {
  const csrf = validateBffCsrf(input.method ?? "GET", input.requestHeaders);
  if (!csrf.ok) {
    return {
      res: new Response(null, { status: 403, statusText: "Forbidden" }),
      payload: { code: csrf.code, message: csrf.message }
    };
  }
  const anonymousAuth = ["/auth/login", "/auth/refresh", "/auth/signup", "/auth/signup-v2", "/auth/mfa-verify", "/auth/mfa/verify"].includes(input.path);
  const clientAuth = anonymousAuth ? null : input.requestHeaders?.get("authorization");
  const cookieToken = await getAccessTokenFromCookies();
  let token = anonymousAuth ? null : (clientAuth ? clientAuth.replace(/^Bearer\s+/i, "") : await getAccessTokenFromCookies(input.requestHeaders));
  const mayRefresh = !clientAuth || token === cookieToken;
  
  // Se não temos accessToken mas temos refreshToken, tenta renovar antes da primeira requisição
  const isAuthRoute = ["/auth/login", "/auth/refresh", "/auth/logout", "/auth/signup", "/auth/signup-v2", "/auth/mfa-verify", "/auth/mfa/verify"].includes(input.path);
  if (!token && !isAuthRoute && mayRefresh) {
    token = await tryRefreshTokens(input.requestHeaders);
  }

  const tenantId = anonymousAuth ? "" : await getTenantId(input.requestHeaders, token);
  const branchId = anonymousAuth ? "" : await getBranchId(input.requestHeaders, token);
  const url = buildUrl(input.path, input.query);

  const correlationId = input.requestHeaders?.get("x-correlation-id") || 
    input.requestHeaders?.get("X-Correlation-Id") || 
    (typeof crypto !== "undefined" && crypto.randomUUID ? crypto.randomUUID() : Math.random().toString());

  const headers = new Headers();
  headers.set("Accept", "application/json");
  headers.set("Content-Type", "application/json");
  headers.set("X-Correlation-Id", correlationId);

  if (tenantId) {
    headers.set("X-Tenant-Id", tenantId);
  }

  if (branchId) {
    headers.set("X-Branch-Id", branchId);
  }

  const idempotencyKey = input.requestHeaders?.get("idempotency-key") || 
    input.requestHeaders?.get("Idempotency-Key");
  if (idempotencyKey) {
    headers.set("Idempotency-Key", idempotencyKey);
  }

  // Use Authorization header from client request if available, otherwise use cookie token
  if (clientAuth) {
    headers.set("Authorization", clientAuth);
  } else if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  let res: Response;
  let attemptedRefresh = false;

  try {
    res = await fetch(url.toString(), {
      method: input.method,
      headers: headers,
      body: input.body !== undefined ? JSON.stringify(input.body) : undefined,
      cache: "no-store",
      signal: AbortSignal.timeout(15 * 60 * 1000),
    });

    // SEGURANÇA CONTRA REPETIÇÃO DUPLICADA EM OPERAÇÕES DE ESCRITA:
    // Apenas requisições idempotentes (GET, HEAD, OPTIONS) ou que possuam chave explícita de idempotência
    // são elegíveis para retry automático transparente após 401.
    const methodUpper = input.method.toUpperCase();
    const isIdempotentMethod = methodUpper === "GET" || methodUpper === "HEAD" || methodUpper === "OPTIONS";
    const hasIdempotencyKey = Boolean(idempotencyKey);
    const isSafeToRetry = isIdempotentMethod || hasIdempotencyKey;

    if (res.status === 401 && !isAuthRoute && mayRefresh && isSafeToRetry) {
      attemptedRefresh = true;
      const nextAccessToken = await tryRefreshTokens(input.requestHeaders);
      if (nextAccessToken) {
        const retryHeaders = new Headers(headers);
        retryHeaders.set("Authorization", `Bearer ${nextAccessToken}`);
        retryHeaders.delete("X-Tenant-Id");
        retryHeaders.delete("X-Branch-Id");
        const refreshedTenant = await getTenantId(undefined, nextAccessToken);
        const refreshedBranch = await getBranchId(undefined, nextAccessToken);
        if (refreshedTenant) retryHeaders.set("X-Tenant-Id", refreshedTenant);
        if (refreshedBranch) retryHeaders.set("X-Branch-Id", refreshedBranch);
        res = await fetch(url.toString(), {
          method: input.method,
          headers: retryHeaders,
          body: input.body !== undefined ? JSON.stringify(input.body) : undefined,
          cache: "no-store",
          signal: AbortSignal.timeout(15 * 60 * 1000),
        });
      }
    }

  } catch (error) {
    console.error("[fetchBackendJson] network error", {
      url: url.toString(),
      tenantId,
      error,
    });

    return {
      res: new Response(null, { status: 502, statusText: "Bad Gateway" }),
      payload: { message: "fetch failed" },
    };
  }

  const contentType = res.headers.get("content-type") ?? "";
  const payload = contentType.includes("application/json")
    ? await res.json().catch(() => null)
    : await res.text().catch(() => null);

  if (attemptedRefresh && res.status === 401) {
    console.warn("[fetchBackendJson] 401 after refresh attempt", {
      url: url.toString(),
      tenantId,
    });
  }

  return { res, payload };
}

export async function fetchBackendRaw(input: FetchBackendRawInput) {
  const token = await getAccessTokenFromCookies(input.requestHeaders);
  const tenantId = await getTenantId(input.requestHeaders);
  const url = buildUrl(input.path, input.query);

  const correlationId = input.requestHeaders?.get("x-correlation-id") || 
    input.requestHeaders?.get("X-Correlation-Id") || 
    (typeof crypto !== "undefined" && crypto.randomUUID ? crypto.randomUUID() : Math.random().toString());

  const headers: Record<string, string> = {
    "X-Correlation-Id": correlationId,
    ...(input.headers ?? {}),
  };

  const explicitTenant = (input.headers?.["X-Tenant-Id"] || input.headers?.["x-tenant-id"] || tenantId) as string;
  if (explicitTenant) {
    headers["X-Tenant-Id"] = explicitTenant;
  }

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  let res: Response;

  try {
    const isStream = input.body && (typeof (input.body as any).getReader === "function" || (typeof ReadableStream !== "undefined" && input.body instanceof ReadableStream));
    res = await fetch(url.toString(), {
      method: input.method,
      headers,
      body: input.body ?? undefined,
      cache: "no-store",
      signal: AbortSignal.timeout(15 * 60 * 1000),
      ...(isStream ? { duplex: "half" } : {})
    } as any);
  } catch (error) {
    console.error("[fetchBackendRaw] network error", {
      url: url.toString(),
      tenantId,
      error,
    });

    return {
      res: new Response(null, { status: 502, statusText: "Bad Gateway" }),
      payload: { message: "fetch failed" },
    };
  }

  const contentType = res.headers.get("content-type") ?? "";

  if (contentType.includes("application/json")) {
    const payload = await res.json().catch(() => null);
    return { res, payload };
  }

  const text = await res.text().catch(() => "");
  return { res, payload: text };
}

/**
 * Standard error handler for CRM proxy routes
 * Extracts error message from payload and returns consistent error response
 */
export function handleProxyError(res: Response, payload: unknown, defaultMessage: string = "Erro ao processar solicitação") {
  const errorMessage = 
    (payload as any)?.message || 
    (payload as any)?.error || 
    (typeof payload === 'string' ? payload : defaultMessage);

  console.error("[Proxy Error]", {
    status: res.status,
    statusText: res.statusText,
    // Do not log raw response bodies: they can contain sensitive data.
  });

  return NextResponse.json(
    { 
      message: errorMessage,
      status: res.status,
      timestamp: new Date().toISOString()
    },
    { status: res.status }
  );
}