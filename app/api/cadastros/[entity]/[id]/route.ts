import { NextRequest, NextResponse } from "next/server";
import type { RegistryEntityStatus } from "../../../_registry/storage";
import {
  deleteEntityRecord,
  getEntityRecord,
  patchEntityRecord,
  sanitizeEntity
} from "../../../_registry/storage";
import { mapCadastroEntityToBackendPath } from "@/app/api/_proxy/entityBackendMap";
import { fetchBackendJson, fetchBackendRaw } from "@/app/api/_proxy/backendFetch";

export async function GET(request: NextRequest, context: { params: Promise<{ entity: string; id: string }> }) {
  const params = await context.params;
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const { res, payload } = await fetchBackendJson({
        path: `${backendPath}/${encodeURIComponent(params.id)}`,
        method: "GET",
        requestHeaders: request.headers
      });

      if (!res.ok) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }

      const data = payload?.data ?? payload;
      return NextResponse.json(data);
    }

    const record = await getEntityRecord(entity, params.id);
    if (!record) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    return NextResponse.json(record);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PATCH(request: NextRequest, context: { params: Promise<{ entity: string; id: string }> }) {
  const params = await context.params;
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const body = (await request.json().catch(() => null)) as unknown;

      const { res, payload } = await fetchBackendJson({
        path: `${backendPath}/${encodeURIComponent(params.id)}`,
        method: "PATCH",
        body,
        requestHeaders: request.headers
      });

      if (!res.ok) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }

      const data = payload?.data ?? payload;
      return NextResponse.json(data);
    }

    const body = (await request.json()) as {
      version?: number;
      data?: any;
      status?: RegistryEntityStatus;
      notes?: string;
      branchName?: string;
      updatedBy?: string;
      auditNote?: string;
    };

    if (!body?.version || typeof body.version !== "number") {
      return NextResponse.json(
        { message: "Campo `version` Ã© obrigatÃ³rio para concorrÃªncia otimista." },
        { status: 400 }
      );
    }

    const res = await patchEntityRecord({
      entity,
      id: params.id,
      expectedVersion: body.version,
      updatedBy: body.updatedBy ?? "Sistema",
      auditNote: body.auditNote,
      patch: {
        status: body.status,
        notes: body.notes,
        branchName: body.branchName,
        data: body.data
      }
    });

    if (res.conflict) {
      return NextResponse.json(
        {
          message: "Conflito de versÃ£o (registro foi alterado).",
          current: res.record
        },
        { status: 409 }
      );
    }

    return NextResponse.json(res.record);
  } catch (err: any) {
    if (err?.message === "NotFound") {
      return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    }
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export const PUT = PATCH;

export async function DELETE(request: NextRequest, context: { params: Promise<{ entity: string; id: string }> }) {
  const params = await context.params;
  try {
    const entity = sanitizeEntity(params.entity);

    const backendPath = mapCadastroEntityToBackendPath(entity);
    if (backendPath) {
      const { res, payload } = await fetchBackendRaw({
        path: `${backendPath}/${encodeURIComponent(params.id)}`,
        method: "DELETE",
        requestHeaders: request.headers
      });

      if (!res.ok) {
        return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
      }

       if (res.status === 204) {
         return new NextResponse(null, { status: 204 });
       }

      const data = payload?.data ?? payload;
      if (data && typeof data === "object") return NextResponse.json(data);
      return NextResponse.json({ ok: true });
    }

    const ok = await deleteEntityRecord(entity, params.id);
    if (!ok) return NextResponse.json({ message: "NÃ£o encontrado" }, { status: 404 });
    return NextResponse.json({ ok: true });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

