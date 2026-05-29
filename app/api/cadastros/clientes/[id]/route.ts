import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, fetchBackendRaw } from "@/app/api/_proxy/backendFetch";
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
  const address =
    safeJsonParse<ClienteData["address"]>(dto.address ?? null) ??
    ({ cep: "", street: "", number: "", complement: "", neighborhood: "", city: "", state: "" } as any);

  const contact = {
    name: dto.name ?? "",
    phone: (dto.phone ?? "").replace(/\D/g, ""),
    email: dto.email ?? ""
  };

  return {
    code: dto.id?.slice(0, 8) ?? "",
    name: dto.name ?? "",
    document: (dto.cpf ?? "").replace(/\D/g, ""),
    rg: (dto.rg ?? "").replace(/\D/g, "") || undefined,
    contact,
    address,
    gender: (dto.gender as any) ?? undefined,
    birthDate: dto.birthDate ?? undefined,
    tags: dto.tags ?? [],
    notes: dto.notes ?? "",
    convenio: null,
    tipo: (dto.customerType as any) ?? undefined
  };
}

function toRegistryRecord(dto: BackendCustomerDto): RegistryRecord<ClienteData> {
  return {
    id: dto.id,
    version: 1,
    status: "active",
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt,
    notes: dto.notes ?? undefined,
    audit: [],
    attachments: [],
    data: toClienteData(dto)
  };
}

export async function GET(request: NextRequest, { params }: { params: { id: string } }) {
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendCustomerDto;
    return NextResponse.json(toRegistryRecord(dto));
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PATCH(request: NextRequest, { params }: { params: { id: string } }) {
  try {
    const body = (await request.json().catch(() => null)) as CustomerPatchBody | null;

    const values = (body?.data ?? null) as Partial<ClienteData> | null;
    if (!values) {
      return NextResponse.json({ message: "Body inválido" }, { status: 400 });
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
      method: "PATCH",
      body: backendBody,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendCustomerDto;
    return NextResponse.json(toRegistryRecord(dto));
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function DELETE(request: NextRequest, { params }: { params: { id: string } }) {
  try {
    const { res, payload } = await fetchBackendRaw({
      path: `/customers/${encodeURIComponent(params.id)}`,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    if (res.status === 204) {
      return new NextResponse(null, { status: 204 });
    }

    return NextResponse.json(payload ?? { ok: true }, { status: res.status });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

