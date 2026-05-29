import { NextRequest, NextResponse } from "next/server";
import type { RegistryEntityStatus } from "../../_registry/storage";
import {
  createEntityRecord,
  listEntityRecords,
  sanitizeEntity
} from "../../_registry/storage";
import { mapCadastroEntityToBackendPath } from "@/app/api/_proxy/entityBackendMap";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(
  request: NextRequest,
  { params }: { params: { entity: string } }
) {
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const url = new URL(request.url);
      const query = new URLSearchParams(url.searchParams);

      console.info("[cadastros.proxy][GET] -> backend", {
        entity,
        backendPath,
        query: Object.fromEntries(query.entries()),
        tenantId: request.headers.get("x-tenant-id") ?? null,
        branchId: request.headers.get("x-branch-id") ?? null,
        hasAuth:
          Boolean(request.headers.get("authorization")) ||
          Boolean(request.headers.get("cookie")),
      });

      const { res, payload } = await fetchBackendJson({
        path: backendPath,
        method: "GET",
        query,
        requestHeaders: request.headers
      });

      if (!res.ok) {
        console.error("[cadastros.proxy][GET] backend non-OK", {
          entity,
          backendPath,
          status: res.status,
          payload,
        });

        return NextResponse.json(
          {
            error: {
              code: "backend_request_failed",
              message: `Backend returned ${res.status} for ${backendPath}`,
              status: res.status,
              entity,
              backendPath,
            },
            payload,
          },
          { status: res.status }
        );
      }

      const data = payload?.data ?? payload;
      if (data && Array.isArray(data.items) && typeof data.total === "number") {
        return NextResponse.json(data);
      }

      const items = Array.isArray(data?.items) ? data.items : Array.isArray(data) ? data : [];
      const total = typeof data?.total === "number" ? data.total : items.length;
      const page = Math.max(1, Number(query.get("page") ?? "1"));
      const pageSize = Math.max(1, Number(query.get("pageSize") ?? "20"));
      return NextResponse.json({ items, total, page, pageSize });
    }

    const url = new URL(request.url);
    const page = Math.max(1, Number(url.searchParams.get("page") ?? "1"));
    const pageSize = Math.max(1, Number(url.searchParams.get("pageSize") ?? "20"));
    const q = url.searchParams.get("q") ?? "";
    const status = (url.searchParams.get("status") ?? undefined) as RegistryEntityStatus | undefined;

    const { items } = await listEntityRecords(entity, { q, status });
    const total = items.length;
    const start = (page - 1) * pageSize;
    const paged = items.slice(start, start + pageSize);

    return NextResponse.json({
      items: paged,
      total,
      page,
      pageSize
    });
  } catch (err: any) {
    console.error("[cadastros.proxy][GET] unexpected error", {
      entity: params?.entity,
      message: err?.message,
      stack: err?.stack,
    });
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(
  request: NextRequest,
  { params }: { params: { entity: string } }
) {
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const body = (await request.json().catch(() => null)) as any;

      console.info("[cadastros.proxy][POST] -> backend", {
        entity,
        backendPath,
        tenantId: request.headers.get("x-tenant-id") ?? null,
        branchId: request.headers.get("x-branch-id") ?? null,
        hasAuth:
          Boolean(request.headers.get("authorization")) ||
          Boolean(request.headers.get("cookie")),
      });

      const { res, payload } = await fetchBackendJson({
        path: backendPath,
        method: "POST",
        body,
        requestHeaders: request.headers
      });

      if (!res.ok) {
        console.error("[cadastros.proxy][POST] backend non-OK", {
          entity,
          backendPath,
          status: res.status,
          payload,
        });

        return NextResponse.json(
          {
            error: {
              code: "backend_request_failed",
              message: `Backend returned ${res.status} for ${backendPath}`,
              status: res.status,
              entity,
              backendPath,
            },
            payload,
          },
          { status: res.status }
        );
      }

      const data = payload?.data ?? payload;
      return NextResponse.json(data, { status: 201 });
    }

    const body = (await request.json()) as {
      data?: any;
      status?: RegistryEntityStatus;
      createdBy?: string;
      branchName?: string;
      notes?: string;
    };

    if (!body || typeof body !== "object") {
      return NextResponse.json({ message: "Body inválido" }, { status: 400 });
    }

    const record = await createEntityRecord({
      entity,
      data: body.data ?? {},
      status: body.status ?? "active",
      createdBy: body.createdBy ?? "Sistema",
      branchName: body.branchName
    });

    if (typeof body.notes === "string") {
      record.notes = body.notes;
    }

    return NextResponse.json(record, { status: 201 });
  } catch (err: any) {
    console.error("[cadastros.proxy][POST] unexpected error", {
      entity: params?.entity,
      message: err?.message,
      stack: err?.stack,
    });
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

