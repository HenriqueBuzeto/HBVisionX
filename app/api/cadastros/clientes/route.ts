import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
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

type BackendCustomerListResponse = {
  items: BackendCustomerDto[];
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

export async function GET(request: NextRequest) {
  try {
    const url = new URL(request.url);

    const query = new URLSearchParams(url.searchParams);
    const q = (query.get("q") ?? "").trim();

    const backendQuery = new URLSearchParams(query);
    if (q) backendQuery.set("q", q);

    const { res, payload } = await fetchBackendJson({
      path: "/customers",
      method: "GET",
      query: backendQuery,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const backend = (payload?.data ?? payload) as any;
    const list = Array.isArray(backend)
      ? (backend as BackendCustomerDto[])
      : backend && Array.isArray(backend.items)
        ? (backend.items as BackendCustomerDto[])
        : backend && Array.isArray(backend.Items)
          ? (backend.Items as BackendCustomerDto[])
          : [];

    const page = typeof backend?.page === "number" ? backend.page : Math.max(1, Number(query.get("page") ?? "1"));
    const pageSize = typeof backend?.pageSize === "number" ? backend.pageSize : Math.max(1, Number(query.get("pageSize") ?? "20"));
    const total = typeof backend?.total === "number" 
      ? backend.total 
      : typeof backend?.totalCount === "number"
        ? backend.totalCount
        : list.length;

    const items = list.map(toRegistryRecord);
    const response: RegistryListResponse<ClienteData> = {
      items,
      total,
      page,
      pageSize
    }

    return NextResponse.json(response);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function POST(request: NextRequest) {
  try {
    const body = (await request.json().catch(() => null)) as any;

    const values = (body?.data ?? body) as Partial<ClienteData> | null;
    if (!values || typeof values !== "object") {
      return NextResponse.json({ message: "Body inválido" }, { status: 400 });
    }

    const normalizedDocument = String(values.document ?? "").replace(/\D/g, "");
    const cpf = normalizedDocument.length === 11 ? normalizedDocument : null;

    const tags = Array.isArray(values.tags) ? [...values.tags] : [];
    if (values.code && !tags.some((t) => t.startsWith("code:"))) {
      tags.push(`code:${values.code}`);
    }

    const backendBody = {
      name: String(values.name ?? "").trim(),
      cpf,
      rg: values.rg ? String(values.rg).replace(/\D/g, "") : null,
      birthDate: values.birthDate ? String(values.birthDate).slice(0, 10) : null,
      gender: values.gender ?? null,
      email: values.contact?.email ? String(values.contact.email).trim() : null,
      phone: values.contact?.phone ? String(values.contact.phone).replace(/\D/g, "") : null,
      whatsapp: values.contact?.phone ? String(values.contact.phone).replace(/\D/g, "") : null,
      address: values.address ? JSON.stringify(values.address) : null,
      tags,
      notes: typeof values.notes === "string" ? values.notes : null,
      insuranceId: null,
      customerType: values.tipo ?? null
    };

    if (!backendBody.name) {
      return NextResponse.json({ message: "Nome é obrigatório." }, { status: 400 });
    }

    const { res, payload } = await fetchBackendJson({
      path: "/customers",
      method: "POST",
      body: backendBody,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const dto = (payload?.data ?? payload) as BackendCustomerDto;
    return NextResponse.json(toRegistryRecord(dto), { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

