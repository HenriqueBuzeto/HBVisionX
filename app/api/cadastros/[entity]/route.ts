import { NextRequest, NextResponse } from "next/server";
import type { RegistryEntityStatus } from "../../_registry/storage";
import {
  createEntityRecord,
  listEntityRecords,
  sanitizeEntity
} from "../../_registry/storage";
import { mapCadastroEntityToBackendPath } from "@/app/api/_proxy/entityBackendMap";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ entity: string }> }) {
  const params = await context.params;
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
      let rawItems = Array.isArray(data?.items) ? data.items : Array.isArray(data) ? data : [];
      const total = typeof data?.total === "number" ? data.total : rawItems.length;
      const page = Math.max(1, Number(query.get("page") ?? "1"));
      const pageSize = Math.max(1, Number(query.get("pageSize") ?? "20"));

      if (entity === "clientes") {
        rawItems = rawItems.map((c: any) => {
          if (c.data && c.id) return c; // jÃ¡ envelopado
          return {
            id: c.id || c.Id,
            version: 1,
            status: c.status || "active",
            createdAt: c.createdAt || c.CreatedAt || new Date().toISOString(),
            updatedAt: c.updatedAt || c.UpdatedAt || new Date().toISOString(),
            branchName: c.branchName || "Matriz",
            notes: c.notes || c.Notes || "",
            audit: [],
            attachments: [],
            data: {
              code: c.id ? String(c.id).substring(0, 8).toUpperCase() : "CLI",
              name: c.name || c.Name || "Cliente Sem Nome",
              document: c.cpf || c.Cpf || c.document || "",
              contact: {
                phone: c.phone || c.Phone || c.whatsapp || c.Whatsapp || "",
                email: c.email || c.Email || ""
              },
              address: {
                street: c.address || c.Address || "",
                city: c.city || c.City || "",
                state: c.state || c.State || ""
              },
              tipo: c.customerType || c.CustomerType || "PF",
              convenio: c.insuranceId || c.InsuranceId || null,
              tags: c.tags || c.Tags || []
            }
          };
        });
      }

      if (entity === "fornecedores") {
        rawItems = rawItems.map((s: any) => {
          if (s.data && s.id) return s;
          return {
            id: s.id || s.Id,
            version: s.version ?? 1,
            status: s.status || (s.isActive === false ? "inactive" : "active"),
            createdAt: s.createdAt || new Date().toISOString(),
            updatedAt: s.updatedAt || new Date().toISOString(),
            branchName: "Matriz",
            audit: [],
            attachments: [],
            data: {
              razaoSocial: s.name || s.razaoSocial || "Fornecedor",
              nomeFantasia: s.tradeName || s.nomeFantasia || s.name || "Fornecedor",
              cnpj: s.document || s.cnpj || "",
              email: s.email || "",
              telefone: s.phone || ""
            }
          };
        });
      }

      return NextResponse.json({ items: rawItems, total, page, pageSize });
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

export async function POST(request: NextRequest, context: { params: Promise<{ entity: string }> }) {
  const params = await context.params;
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
      return NextResponse.json({ message: "Body invÃ¡lido" }, { status: 400 });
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

