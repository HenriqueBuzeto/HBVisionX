import { NextResponse } from "next/server";
import { getAccessTokenFromCookies } from "@/app/api/_proxy/backendAuth";
import { cookies } from "next/headers";
import { getAuthCookieNames, setAuthCookies } from "@/lib/auth/sessionCookies";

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

function getTenantId(requestHeaders?: Headers) {
  return requestHeaders?.get("x-tenant-id") || process.env.DEV_TENANT_ID || "";
}

function getBranchId(requestHeaders?: Headers) {
  return (
    requestHeaders?.get("x-branch-id") ||
    requestHeaders?.get("x-auth-branch-id") ||
    process.env.DEV_BRANCH_ID ||
    ""
  );
}

function buildUrl(path: string, query?: URLSearchParams) {
  const baseUrl = getBackendBaseUrl();
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  const url = new URL(`${baseUrl}${normalizedPath}`);

  if (query) {
    query.forEach((value, key) => {
      url.searchParams.set(key, value);
    });
  }

  return url;
}

async function tryRefreshTokens(tenantId: string) {
  const jar = cookies();
  const names = getAuthCookieNames();
  const refreshToken = jar.get(names.refreshToken)?.value;

  if (!refreshToken) return null;

  const url = buildUrl("/auth/refresh");

  const res = await fetch(url.toString(), {
    method: "POST",
    headers: {
      Accept: "application/json",
      "Content-Type": "application/json",
      "X-Tenant-Id": tenantId,
    },
    body: JSON.stringify({ refreshToken }),
    cache: "no-store",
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

  setAuthCookies({
    accessToken,
    refreshToken: nextRefreshToken,
    accessMaxAgeSeconds: accessExp,
    refreshMaxAgeSeconds: refreshExp,
  });

  return accessToken;
}

export async function fetchBackendJson(input: FetchBackendJsonInput) {
  const token = getAccessTokenFromCookies();
  const tenantId = getTenantId(input.requestHeaders);
  const branchId = getBranchId(input.requestHeaders);
  const url = buildUrl(input.path, input.query);

  const headers = new Headers();
  headers.set("Accept", "application/json");
  headers.set("Content-Type", "application/json");

  if (tenantId) {
    headers.set("X-Tenant-Id", tenantId);
  }

  if (branchId) {
    headers.set("X-Branch-Id", branchId);
  }

  if (token) {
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
    });

    if (res.status === 401 && token) {
      attemptedRefresh = true;
      const nextAccessToken = await tryRefreshTokens(tenantId);
      if (nextAccessToken) {
        const retryHeaders = new Headers(headers);
        retryHeaders.set("Authorization", `Bearer ${nextAccessToken}`);
        res = await fetch(url.toString(), {
          method: input.method,
          headers: retryHeaders,
          body: input.body !== undefined ? JSON.stringify(input.body) : undefined,
          cache: "no-store",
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

  const headers: Record<string, string> = {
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
    res = await fetch(url.toString(), {
      method: input.method,
      headers,
      body: input.body ?? undefined,
      cache: "no-store",
    });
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