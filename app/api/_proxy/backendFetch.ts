import { NextResponse } from "next/server";
import { getAccessTokenFromCookies } from "@/app/api/_proxy/backendAuth";
import { cookies } from "next/headers";
import { getAuthCookieNames, setAuthCookies } from "@/lib/auth/sessionCookies";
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
  return (
    process.env.BACKEND_API_URL ||
    process.env.NEXT_PUBLIC_API_URL ||
    "http://localhost:7000"
  );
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

function getTenantId(requestHeaders?: Headers) {
  // 1. A fonte primária de verdade soberana é o token JWT da identidade autenticada
  const token = getAccessTokenFromCookies(requestHeaders);
  if (token) {
    const payload = parseJwt(token);
    if (payload?.tenant_id) {
      return String(payload.tenant_id);
    }
  }

  // 2. Se não autenticado, aceita identificador explícito do cliente (ex: subdomínio/cabeçalho de roteamento)
  const headerTenant = requestHeaders?.get("x-tenant-id") || requestHeaders?.get("X-Tenant-Id");
  if (headerTenant) {
    return headerTenant;
  }

  // 3. Antes do login, não existe tenant assumido
  return "";
}

function getBranchId(requestHeaders?: Headers) {
  const token = getAccessTokenFromCookies(requestHeaders);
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

let activeRefreshPromise: Promise<string | null> | null = null;

async function tryRefreshTokens(requestHeaders?: Headers): Promise<string | null> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  activeRefreshPromise = (async () => {
    try {
      let refreshToken: string | null = null;
      try {
        const jar = cookies();
        const names = getAuthCookieNames();
        refreshToken = jar.get(names.refreshToken)?.value ?? jar.get("refresh_token")?.value ?? jar.get("__Host-refresh_token")?.value ?? null;
      } catch {}

      if (!refreshToken && requestHeaders) {
        const rawCookie = requestHeaders.get("cookie") ?? "";
        const match = rawCookie.match(/(?:refresh_token|refreshToken|__Host-refresh_token)=([^;]+)/);
        if (match) refreshToken = decodeURIComponent(match[1]);
      }

      // Se não existe refresh token, não há sessão recuperável
      if (!refreshToken) return null;

      const url = buildUrl("/auth/refresh");

      const res = await fetch(url.toString(), {
        method: "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
        },
        body: JSON.stringify({ refreshToken }),
        cache: "no-store",
        signal: AbortSignal.timeout(30000),
      });

      if (!res.ok) return null;

      const contentType = res.headers.get("content-type") ?? "";
      const payload = contentType.includes("application/json")
        ? await res.json().catch(() => null)
        : await res.text().catch(() => null);

      const data = (payload as any)?.data ?? payload;
      const accessToken = String((data as any)?.accessToken ?? "");
      const nextRefreshToken = String((data as any)?.refreshToken ?? "");
      const accessExp = Number((data as any)?.accessTokenExpiresInSeconds ?? 900);
      const refreshExp = Number((data as any)?.refreshTokenExpiresInSeconds ?? 1209600);

      if (!accessToken || !nextRefreshToken) return null;

      try {
        setAuthCookies({
          accessToken,
          refreshToken: nextRefreshToken,
          accessMaxAgeSeconds: accessExp,
          refreshMaxAgeSeconds: refreshExp,
        });
      } catch {}

      return accessToken;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}


export async function fetchBackendJson(input: FetchBackendJsonInput) {
  let token = getAccessTokenFromCookies(input.requestHeaders);
  
  // Se não temos accessToken mas temos refreshToken, tenta renovar antes da primeira requisição
  const isAuthRoute = input.path.includes("/auth/login") || input.path.includes("/auth/refresh") || input.path.includes("/auth/logout");
  if (!token && !isAuthRoute) {
    token = await tryRefreshTokens(input.requestHeaders);
  }

  const tenantId = getTenantId(input.requestHeaders);
  const branchId = getBranchId(input.requestHeaders);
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

  // Use Authorization header from client request if available, otherwise use cookie token
  const clientAuth = input.requestHeaders?.get("authorization");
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

    if (res.status === 401 && !isAuthRoute) {
      attemptedRefresh = true;
      const nextAccessToken = await tryRefreshTokens(input.requestHeaders);
      if (nextAccessToken) {
        const retryHeaders = new Headers(headers);
        retryHeaders.set("Authorization", `Bearer ${nextAccessToken}`);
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
  const token = getAccessTokenFromCookies();
  const tenantId = getTenantId(input.requestHeaders);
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
    message: errorMessage,
    payload,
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