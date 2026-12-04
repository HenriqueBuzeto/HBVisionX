import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson, fetchBackendRaw } from "@/app/api/_proxy/backendFetch";
import type { MedicoData } from "@/features/registry/entities/medicos/types";

type BackendDoctorDto = {
  id: string;
  tenantId: string;
  name: string;
  crm?: string | null;
  specialty?: string | null;
  cpf?: string | null;
  email?: string | null;
  phone?: string | null;
  address?: string | null;
  tags?: string[] | null;
  notes?: string | null;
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

function safeJsonParse<T>(value: string | null | undefined): T | null {
  if (!value) return null;
  try {
    return JSON.parse(value) as T;
  } catch {
    return null;
  }
}

function parseCrm(crm?: string | null): { crm: string; crmUf: string } {
  const value = String(crm ?? "").trim();
  if (!value) return { crm: "", crmUf: "" };
  const parts = value.split("/");
  if (parts.length >= 2) {
    return { crm: parts[0] ?? "", crmUf: (parts[1] ?? "").toUpperCase() };
  }
  return { crm: value, crmUf: "" };
}

function toMedicoData(dto: BackendDoctorDto): MedicoData {
  const address = safeJsonParse<MedicoData["address"]>(dto.address ?? null) ?? undefined;
  const crmParts = parseCrm(dto.crm);

  return {
    code: dto.id?.slice(0, 8) ?? "",
    name: dto.name ?? "",
    crm: crmParts.crm,
    crmUf: crmParts.crmUf,
    specialty: dto.specialty ?? "",
    phone: String(dto.phone ?? "").replace(/\D/g, ""),
    cpf: dto.cpf ? String(dto.cpf).replace(/\D/g, "") : undefined,
    email: dto.email ?? undefined,
    address,
    tags: dto.tags ?? [],
    notes: dto.notes ?? ""
  };
}

function toRegistryRecord(dto: BackendDoctorDto): RegistryRecord<MedicoData> {
  return {
    id: dto.id,
    version: 1,
    status: "active",
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt,
    notes: dto.notes ?? undefined,
    audit: [],
    attachments: [],
    data: toMedicoData(dto)
  };
}

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/doctors/${params.id}`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendDoctorDto;
    return NextResponse.json(toRegistryRecord(dto));
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PATCH(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = (await request.json().catch(() => null)) as any;
    const values = (body?.data ?? body) as Partial<MedicoData> | null;

    if (!values || typeof values !== "object") {
      return NextResponse.json({ message: "Body invÃ¡lido" }, { status: 400 });
    }

    const crm = values.crm != null ? String(values.crm ?? "").trim() : null;
    const crmUf = values.crmUf != null ? String(values.crmUf ?? "").trim().toUpperCase() : null;

    const crmCombined = crm != null ? (crm && crmUf ? `${crm}/${crmUf}` : crm || null) : undefined;

    const backendBody: any = {
      name: values.name != null ? String(values.name).trim() : undefined,
      crm: crmCombined,
      specialty: values.specialty != null ? String(values.specialty).trim() : undefined,
      cpf: values.cpf != null ? String(values.cpf).replace(/\D/g, "") : undefined,
      email: values.email != null ? String(values.email).trim() : undefined,
      phone: values.phone != null ? String(values.phone).replace(/\D/g, "") : undefined,
      address: values.address != null ? JSON.stringify(values.address) : undefined,
      tags: values.tags != null ? (Array.isArray(values.tags) ? values.tags : []) : undefined,
      notes: values.notes != null ? String(values.notes) : undefined
    };

    const { res, payload } = await fetchBackendJson({
      path: `/doctors/${params.id}`,
      method: "PATCH",
      body: backendBody,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendDoctorDto;
    return NextResponse.json(toRegistryRecord(dto));
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export const PUT = PATCH;

export async function DELETE(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  const { res, payload } = await fetchBackendRaw({
    path: `/doctors/${params.id}`,
    method: "DELETE",
    requestHeaders: request.headers
  });

  if (!res.ok) {
    return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
  }

  return new NextResponse(null, { status: 204 });
}
