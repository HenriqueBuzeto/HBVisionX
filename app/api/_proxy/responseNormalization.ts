import { NextResponse } from "next/server";

type ApiErrorEnvelope = {
  error: {
    code: string;
    message: string;
    details?: unknown;
    traceId?: string;
  };
};

type ApiPagedEnvelope<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
};

type ApiDataEnvelope<T> = {
  data: T;
};

type ApiActionEnvelope<T> = {
  data: T;
  message?: string;
  metadata?: unknown;
};

function pickTraceId(res?: Response | null, payload?: any) {
  return (
    payload?.error?.traceId ||
    payload?.traceId ||
    res?.headers?.get("x-trace-id") ||
    res?.headers?.get("trace-id") ||
    res?.headers?.get("x-request-id") ||
    res?.headers?.get("request-id") ||
    res?.headers?.get("traceparent") ||
    undefined
  );
}

function unwrapBackendPayload(payload: any) {
  if (payload && typeof payload === "object" && "data" in payload) return payload.data;
  return payload;
}

export function jsonPaged<T>(input: {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  status?: number;
}) {
  const body: ApiPagedEnvelope<T> = {
    items: input.items,
    page: input.page,
    pageSize: input.pageSize,
    total: input.total
  };
  return NextResponse.json(body, { status: input.status ?? 200 });
}

export function jsonData<T>(data: T, init?: { status?: number }) {
  const body: ApiDataEnvelope<T> = { data };
  return NextResponse.json(body, { status: init?.status ?? 200 });
}

export function jsonAction<T>(data: T, init?: { status?: number; message?: string; metadata?: unknown }) {
  const body: ApiActionEnvelope<T> = {
    data,
    message: init?.message,
    metadata: init?.metadata
  };
  return NextResponse.json(body, { status: init?.status ?? 200 });
}

export function jsonError(status: number, error: ApiErrorEnvelope["error"]) {
  const body: ApiErrorEnvelope = { error };
  return NextResponse.json(body, { status });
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

export function jsonBackendError(input: { res: Response; payload: any; defaultMessage?: string }) {
  const status = input.res.status;
  const traceId = pickTraceId(input.res, input.payload);

  const normalizedPayload = input.payload ?? {};
  const code =
    normalizedPayload?.error?.code ||
    normalizedPayload?.code ||
    normalizedPayload?.type ||
    defaultCodeFromStatus(status);

  const message =
    normalizedPayload?.error?.message ||
    normalizedPayload?.message ||
    input.defaultMessage ||
    input.res.statusText ||
    "Erro";

  const details =
    normalizedPayload?.error?.details ??
    normalizedPayload?.details ??
    (typeof normalizedPayload === "string" ? { raw: normalizedPayload } : normalizedPayload);

  return jsonError(status, { code: String(code), message: String(message), details, traceId });
}

export function parseQueryPaging(query: URLSearchParams, defaults?: { page?: number; pageSize?: number; maxPageSize?: number }) {
  const page = Math.max(1, Math.trunc(Number(query.get("page") ?? defaults?.page ?? 1)));
  const maxPageSize = defaults?.maxPageSize ?? 200;
  const pageSizeRaw = Math.trunc(Number(query.get("pageSize") ?? defaults?.pageSize ?? 50));
  const pageSize = Math.min(maxPageSize, Math.max(1, pageSizeRaw || (defaults?.pageSize ?? 50)));
  return { page, pageSize };
}

export function normalizeBackendListResult<T>(input: { payload: any; page: number; pageSize: number }) {
  const data = unwrapBackendPayload(input.payload);

  if (data && typeof data === "object" && Array.isArray(data.items)) {
    const totalRaw = (data as any).total;
    const total = Number.isFinite(Number(totalRaw)) ? Number(totalRaw) : (data as any).items.length;
    return { items: (data as any).items as T[], page: Number((data as any).page ?? input.page), pageSize: Number((data as any).pageSize ?? input.pageSize), total };
  }

  if (Array.isArray(data)) {
    return { items: data as T[], page: input.page, pageSize: input.pageSize, total: data.length };
  }

  return { items: [] as T[], page: input.page, pageSize: input.pageSize, total: 0 };
}

export function unwrapBackendData(payload: any) {
  return unwrapBackendPayload(payload);
}
