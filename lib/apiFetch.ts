export type ApiErrorShape = {
  code: string;
  message: string;
  details?: unknown;
  traceId?: string;
};

export class ApiError extends Error {
  readonly name = "ApiError";
  readonly status: number;
  readonly code: string;
  readonly details?: unknown;
  readonly traceId?: string;

  constructor(input: { status: number; code: string; message: string; details?: unknown; traceId?: string }) {
    super(input.message);
    this.status = input.status;
    this.code = input.code;
    this.details = input.details;
    this.traceId = input.traceId;
  }
}

function notifySubscriptionSuspended(err: { status: number; code: string; message: string }) {
  if (typeof window === "undefined") return;
  if (err.status !== 402) return;
  if (err.code !== "subscription_suspended") return;

  try {
    window.sessionStorage.setItem("subscription_suspended", "1");
  } catch {
    // ignore
  }

  try {
    window.dispatchEvent(
      new CustomEvent("subscription_suspended", {
        detail: {
          code: err.code,
          message: err.message
        }
      })
    );
  } catch {
    // ignore
  }
}

function notifyPermissionDenied(err: { status: number; code: string; message: string }) {
  if (typeof window === "undefined") return;
  if (err.status !== 403) return;

  try {
    window.dispatchEvent(
      new CustomEvent("permission_denied", {
        detail: {
          code: err.code,
          message: err.message
        }
      })
    );
  } catch {
    // ignore
  }
}

export type ApiListResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
};

type ApiDataEnvelope<T> = { data: T };

type ApiActionEnvelope<T> = { data: T; message?: string; metadata?: unknown };

type ApiPagedEnvelope<T> = { items: T[]; page: number; pageSize: number; total: number };

function isObject(value: unknown): value is Record<string, any> {
  return Boolean(value) && typeof value === "object" && !Array.isArray(value);
}

function extractErrorFromBody(body: any): ApiErrorShape | null {
  if (isObject(body) && isObject(body.error) && typeof body.error.message === "string") {
    return {
      code: String(body.error.code ?? "error"),
      message: String(body.error.message ?? "Erro"),
      details: body.error.details,
      traceId: typeof body.error.traceId === "string" ? body.error.traceId : undefined
    };
  }

  if (isObject(body) && typeof body.message === "string") {
    return {
      code: String((body as any).code ?? "error"),
      message: body.message,
      details: (body as any).details,
      traceId: typeof (body as any).traceId === "string" ? (body as any).traceId : undefined
    };
  }

  return null;
}

function defaultCodeFromStatus(status: number) {
  if (status === 400) return "bad_request";
  if (status === 401) return "unauthorized";
  if (status === 403) return "forbidden";
  if (status === 404) return "not_found";
  if (status === 409) return "conflict";
  if (status === 422) return "validation_failed";
  if (status >= 500) return "server_error";
  return "error";
}

async function readResponseBody(res: Response) {
  const contentType = res.headers.get("content-type") ?? "";
  if (contentType.includes("application/json")) {
    return await res.json().catch(() => null);
  }
  return await res.text().catch(() => null);
}

function buildUrl(path: string, query?: Record<string, string | number | boolean | null | undefined> | URLSearchParams) {
  const url = new URL(path, typeof window !== "undefined" ? window.location.origin : "http://localhost");

  if (query) {
    const params = query instanceof URLSearchParams ? query : new URLSearchParams();
    if (!(query instanceof URLSearchParams)) {
      for (const [k, v] of Object.entries(query)) {
        if (v === undefined || v === null) continue;
        params.set(k, String(v));
      }
    }

    params.forEach((value, key) => url.searchParams.set(key, value));
  }

  return url.toString();
}

type ApiFetchOptions = {
  method?: string;
  query?: Record<string, string | number | boolean | null | undefined> | URLSearchParams;
  body?: unknown;
  headers?: HeadersInit;
  tenantId?: string;
  signal?: AbortSignal;
  cache?: RequestCache;
};

export async function apiFetch<T>(path: string, options?: ApiFetchOptions): Promise<T> {
  const url = buildUrl(path, options?.query);

  const headers = new Headers(options?.headers ?? {});
  headers.set("Accept", "application/json");

  if (options?.tenantId) headers.set("X-Tenant-Id", options.tenantId);

  const hasBody = options && "body" in options;
  if (hasBody) headers.set("Content-Type", "application/json");

  const res = await fetch(url, {
    method: options?.method ?? (hasBody ? "POST" : "GET"),
    headers,
    body: hasBody ? JSON.stringify(options?.body ?? null) : undefined,
    cache: options?.cache ?? "no-store",
    signal: options?.signal
  });

  const body = await readResponseBody(res);

  if (!res.ok) {
    const err = extractErrorFromBody(body);
    const apiErr = new ApiError({
      status: res.status,
      code: err?.code ?? defaultCodeFromStatus(res.status),
      message: err?.message ?? res.statusText ?? "Erro",
      details: err?.details ?? body,
      traceId: err?.traceId
    });

    notifySubscriptionSuspended({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    notifyPermissionDenied({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    throw apiErr;
  }

  if (isObject(body) && "data" in body) return (body as ApiDataEnvelope<T>).data;

  return body as T;
}

export async function apiFetchAction<T>(path: string, options?: ApiFetchOptions): Promise<ApiActionEnvelope<T>> {
  const url = buildUrl(path, options?.query);

  const headers = new Headers(options?.headers ?? {});
  headers.set("Accept", "application/json");

  if (options?.tenantId) headers.set("X-Tenant-Id", options.tenantId);

  const hasBody = options && "body" in options;
  if (hasBody) headers.set("Content-Type", "application/json");

  const res = await fetch(url, {
    method: options?.method ?? (hasBody ? "POST" : "GET"),
    headers,
    body: hasBody ? JSON.stringify(options?.body ?? null) : undefined,
    cache: options?.cache ?? "no-store",
    signal: options?.signal
  });

  const body = await readResponseBody(res);

  if (!res.ok) {
    const err = extractErrorFromBody(body);
    const apiErr = new ApiError({
      status: res.status,
      code: err?.code ?? defaultCodeFromStatus(res.status),
      message: err?.message ?? res.statusText ?? "Erro",
      details: err?.details ?? body,
      traceId: err?.traceId
    });

    notifySubscriptionSuspended({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    notifyPermissionDenied({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    throw apiErr;
  }

  if (isObject(body) && "data" in body) return body as ApiActionEnvelope<T>;
  return { data: body as T };
}

export async function apiFetchList<T>(path: string, options?: ApiFetchOptions): Promise<ApiListResult<T>> {
  const url = buildUrl(path, options?.query);

  const headers = new Headers(options?.headers ?? {});
  headers.set("Accept", "application/json");
  if (options?.tenantId) headers.set("X-Tenant-Id", options.tenantId);

  const res = await fetch(url, {
    method: options?.method ?? "GET",
    headers,
    cache: options?.cache ?? "no-store",
    signal: options?.signal
  });

  const body = await readResponseBody(res);

  if (!res.ok) {
    const err = extractErrorFromBody(body);
    const apiErr = new ApiError({
      status: res.status,
      code: err?.code ?? defaultCodeFromStatus(res.status),
      message: err?.message ?? res.statusText ?? "Erro",
      details: err?.details ?? body,
      traceId: err?.traceId
    });

    notifySubscriptionSuspended({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    notifyPermissionDenied({ status: apiErr.status, code: apiErr.code, message: apiErr.message });
    throw apiErr;
  }

  if (isObject(body) && Array.isArray((body as any).items)) {
    const b = body as ApiPagedEnvelope<T>;
    return {
      items: Array.isArray(b.items) ? b.items : [],
      page: Number.isFinite(Number(b.page)) ? Number(b.page) : 1,
      pageSize: Number.isFinite(Number(b.pageSize)) ? Number(b.pageSize) : (Array.isArray(b.items) ? b.items.length : 0),
      total: Number.isFinite(Number(b.total)) ? Number(b.total) : (Array.isArray(b.items) ? b.items.length : 0)
    };
  }

  if (Array.isArray(body)) {
    return { items: body as T[], page: 1, pageSize: body.length, total: body.length };
  }

  return { items: [], page: 1, pageSize: 0, total: 0 };
}

export function isApiError(err: unknown): err is ApiError {
  return err instanceof ApiError;
}

export function isApprovalRequiredError(err: unknown) {
  return isApiError(err) && err.code === "approval_required";
}

export function isLimitExceededError(err: unknown) {
  return isApiError(err) && (err.code === "limit_exceeded" || err.code === "limited");
}

export function isForbiddenError(err: unknown) {
  return isApiError(err) && (err.status === 403 || err.code === "forbidden");
}

export function isUnauthorizedError(err: unknown) {
  return isApiError(err) && (err.status === 401 || err.code === "unauthorized");
}

export function isNotFoundError(err: unknown) {
  return isApiError(err) && (err.status === 404 || err.code === "not_found");
}

export function isConflictError(err: unknown) {
  return isApiError(err) && (err.status === 409 || err.code === "conflict");
}

export function isValidationError(err: unknown) {
  return isApiError(err) && (err.status === 422 || err.code === "validation_failed");
}
