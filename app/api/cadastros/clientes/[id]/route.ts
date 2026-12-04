import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, fetchBackendRaw, handleProxyError } from "@/app/api/_proxy/backendFetch";
import type { ClienteData } from "@/features/registry/entities/clientes/types";

type BackendCustomerDto = {
  id: string;
  tenantId: string;
  name: string;
  cpf?: string | null;
  rg?: string | null;
  birthDate?: string | null;
  gender?: string | null;
  email?: string | null;
  phone?: string | null;
  whatsapp?: string | null;
  address?: string | null;
  tags?: string[] | null;
  notes?: string | null;
  insuranceId?: string | null;
  customerType?: string | null;
  code?: string | null;
  createdAt: string;
  updatedAt: string;
};

type RegistryRecord<TData> = {
  id: string;
  version: number;
  status: "active" | "inactive" | "blocked";
  createdAt: string;
  updatedAt: string;
  createdBy?: string;
  updatedBy?: string;
  branchName?: string;
  notes?: string;
  audit: any[];
  attachments: any[];
  related?: unknown;
  data: TData;
};

type CustomerPatchBody = {
  version?: number;
  data?: Record<string, unknown>;
  status?: "active" | "inactive" | "blocked";
  notes?: string;
  branchName?: string;
  updatedBy?: string;
  auditNote?: string;
  changedFields?: string[];
};

function safeJsonParse<T>(value: string | null | undefined): T | null {
  if (!value) return null;
  try {
    return JSON.parse(value) as T;
  } catch {
    return null;
  }
}

function toClienteData(dto: BackendCustomerDto): ClienteData {
  const parsedAddress = safeJsonParse<any>(dto.address ?? null);
  const address = {
    cep: parsedAddress?.cep ?? parsedAddress?.zip ?? "",
    street: parsedAddress?.street ?? "",
    number: parsedAddress?.number ?? "",
    complement: parsedAddress?.complement ?? "",
    neighborhood: parsedAddress?.neighborhood ?? parsedAddress?.district ?? "",
    city: parsedAddress?.city ?? "",
    state: parsedAddress?.state ?? ""
  };

  const phone = (dto.phone ?? "").replace(/\D/g, "");
  const whatsapp = (dto.whatsapp ?? "").replace(/\D/g, "");

  const contact = {
    name: dto.name ?? "",
    phone: phone.length >= 8 ? phone : (whatsapp.length >= 8 ? whatsapp : phone),
    email: dto.email ?? ""
  };

  const codeTag = (dto.tags ?? []).find((t) => t.startsWith("code:"));
  const friendlyCode = codeTag ? codeTag.replace("code:", "") : (dto.code || (dto.id?.slice(0, 8) ?? ""));
  const cleanTags = (dto.tags ?? []).filter((t) => !t.startsWith("code:"));

  return {
    code: friendlyCode,
    name: dto.name ?? "",
    document: (dto.cpf ?? "").replace(/\D/g, ""),
    rg: (dto.rg ?? "").replace(/\D/g, "") || undefined,
    contact,
    address,
    gender: (dto.gender as any) ?? undefined,
    birthDate: dto.birthDate ?? undefined,
    tags: cleanTags,
    notes: dto.notes ?? "",
    convenio: null,
    tipo: (dto.customerType as any) ?? undefined
  };
}

function toRegistryRecord(
  dto: BackendCustomerDto,
  totalSpent?: number,
  osInProgress?: number,
  lastPurchase?: string | null
): RegistryRecord<ClienteData> & { totalSpent?: number; osInProgress?: number } {
  return {
    id: dto.id,
    version: 1,
    status: "active",
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt,
    notes: dto.notes ?? undefined,
    audit: [],
    attachments: [],
    totalSpent,
    osInProgress,
    data: {
      ...toClienteData(dto),
      lastPurchase: lastPurchase ?? undefined
    } as any
  };
}

async function getCustomerWithStats(
  paramsId: string,
  dto: BackendCustomerDto,
  headers: Headers
) {
  // Fetch sales to calculate total spent
  let totalSpent = 0;
  let lastPurchase: string | null = null;
  try {
    const salesRes = await fetchBackendJson({
      path: `/sales?customerId=${encodeURIComponent(paramsId)}`,
      method: "GET",
      requestHeaders: headers
    });
    const salesList = (salesRes?.payload?.items ?? salesRes?.payload ?? []) as any[];
    totalSpent = salesList.reduce((acc, sale) => acc + (sale.totalAmount ?? 0), 0);

    // Calculate last purchase date
    if (salesList.length > 0) {
      const dates = salesList
        .map(s => s.soldAt ?? s.createdAt)
        .filter(Boolean)
        .map(d => new Date(d).getTime());
      if (dates.length > 0) {
        lastPurchase = new Date(Math.max(...dates)).toISOString();
      }
    }
  } catch {}

  // Fetch work orders to calculate OS in progress
  let osInProgress = 0;
  try {
    const woRes = await fetchBackendJson({
      path: `/api/work-orders`,
      method: "GET",
      requestHeaders: headers
    });
    const woList = (woRes?.payload ?? []) as any[];
    osInProgress = woList.filter(
      (wo: any) => wo.customerId === paramsId && wo.status !== "delivered" && wo.status !== "cancelled"
    ).length;
  } catch {}

  return toRegistryRecord(dto, totalSpent, osInProgress, lastPurchase);
}

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return handleProxyError(res, payload, "Falha ao buscar");
    }

    const dto = (payload?.data ?? payload) as BackendCustomerDto;
    const recordWithStats = await getCustomerWithStats(params.id, dto, request.headers);
    return NextResponse.json(recordWithStats);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PATCH(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as CustomerPatchBody | null;

    const values = (body?.data ?? null) as Partial<ClienteData> | null;
    if (!values) {
      return NextResponse.json({ message: "Body invÃ¡lido" }, { status: 400 });
    }

    const normalizedDocument = String(values.document ?? "").replace(/\D/g, "");
    const cpf = normalizedDocument.length === 11 ? normalizedDocument : null;

    const backendBody = {
      name: values.name !== undefined ? String(values.name).trim() : undefined,
      cpf: values.document !== undefined ? cpf : undefined,
      rg: values.rg !== undefined ? (values.rg ? String(values.rg).replace(/\D/g, "") : null) : undefined,
      birthDate: values.birthDate !== undefined ? (values.birthDate ? String(values.birthDate).slice(0, 10) : null) : undefined,
      gender: values.gender !== undefined ? values.gender : undefined,
      email: values.contact?.email !== undefined ? (values.contact.email ? String(values.contact.email).trim() : null) : undefined,
      phone: values.contact?.phone !== undefined ? (values.contact.phone ? String(values.contact.phone).replace(/\D/g, "") : null) : undefined,
      whatsapp: values.contact?.phone !== undefined ? (values.contact.phone ? String(values.contact.phone).replace(/\D/g, "") : null) : undefined,
      address: values.address !== undefined ? (values.address ? JSON.stringify(values.address) : null) : undefined,
      tags: values.tags !== undefined ? (Array.isArray(values.tags) ? values.tags : []) : undefined,
      notes: values.notes !== undefined ? (typeof values.notes === "string" ? values.notes : null) : undefined,
      insuranceId: undefined,
      customerType: values.tipo !== undefined ? values.tipo : undefined
    };

    const { res, payload } = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "PUT",
      body: backendBody,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return handleProxyError(res, payload, "Falha ao atualizar");
    }

    const getRes = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (!getRes.res.ok) {
      return handleProxyError(getRes.res, getRes.payload, "Falha ao buscar dados atualizados do cliente");
    }

    const dto = (getRes.payload?.data ?? getRes.payload) as BackendCustomerDto;
    const recordWithStats = await getCustomerWithStats(params.id, dto, request.headers);
    return NextResponse.json(recordWithStats);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function DELETE(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendRaw({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return handleProxyError(res, payload, "Falha ao excluir");
    }

    if (res.status === 204) {
      return new NextResponse(null, { status: 204 });
    }

    return NextResponse.json(payload ?? { ok: true }, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

