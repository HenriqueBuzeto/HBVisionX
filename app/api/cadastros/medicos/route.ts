import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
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

type BackendDoctorListResponse = {
  items: BackendDoctorDto[];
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

type RegistryListResponse<TData> = {
  items: RegistryRecord<TData>[];
  total: number;
  page: number;
  pageSize: number;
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

export async function GET(request: NextRequest) {
  try {
    const url = new URL(request.url);
    const query = new URLSearchParams(url.searchParams);

    const { res, payload } = await fetchBackendJson({
      path: "/doctors",
      method: "GET",
      query,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const backend = (payload?.data ?? payload) as BackendDoctorListResponse | BackendDoctorDto[] | null;
    const list = Array.isArray(backend)
      ? backend
      : backend && Array.isArray((backend as any).items)
        ? (backend as BackendDoctorListResponse).items
        : [];

    const page = Math.max(1, Number(query.get("page") ?? "1"));
    const pageSize = Math.max(1, Number(query.get("pageSize") ?? "20"));

    const items = list.map(toRegistryRecord);
    const response: RegistryListResponse<MedicoData> = {
      items,
      total: items.length,
      page,
      pageSize
    };

    return NextResponse.json(response);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: NextRequest) {
  try {
    const body = (await request.json().catch(() => null)) as any;
    const values = (body?.data ?? body) as Partial<MedicoData> | null;

    if (!values || typeof values !== "object") {
      return NextResponse.json({ message: "Body inválido" }, { status: 400 });
    }

    const crm = String(values.crm ?? "").trim();
    const crmUf = String(values.crmUf ?? "").trim().toUpperCase();
    const crmCombined = crm && crmUf ? `${crm}/${crmUf}` : crm || null;

    const backendBody = {
      name: String(values.name ?? "").trim(),
      crm: crmCombined,
      specialty: values.specialty ? String(values.specialty).trim() : null,
      cpf: values.cpf ? String(values.cpf).replace(/\D/g, "") : null,
      email: values.email ? String(values.email).trim() : null,
      phone: values.phone ? String(values.phone).replace(/\D/g, "") : null,
      address: values.address ? JSON.stringify(values.address) : null,
      tags: Array.isArray(values.tags) ? values.tags : [],
      notes: typeof values.notes === "string" ? values.notes : null
    };

    if (!backendBody.name) {
      return NextResponse.json({ message: "Nome é obrigatório." }, { status: 400 });
    }

    const { res, payload } = await fetchBackendJson({
      path: "/doctors",
      method: "POST",
      body: backendBody,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendDoctorDto;
    return NextResponse.json(toRegistryRecord(dto), { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
