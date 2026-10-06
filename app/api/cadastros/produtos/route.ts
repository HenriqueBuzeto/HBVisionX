import { NextRequest, NextResponse } from "next/server";
import { fetchBackendJson } from "@/app/api/_proxy/backendFetch";
import type { ProdutoData } from "@/features/registry/entities/produtos/types";

type BackendProductDto = {
  id: string;
  tenantId: string;
  sku?: string | null;
  name: string;
  description?: string | null;
  price?: number | null;
  cost?: number | null;
  status: string;
  stockControl: boolean;
  productType: string;
  createdAt: string;
  stock?: number | null;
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

function toProdutoData(dto: BackendProductDto): ProdutoData {
  return {
    nome: dto.name ?? "",
    codigoInterno: dto.sku ?? dto.id?.slice(0, 8) ?? "",
    sku: dto.sku ?? "",
    codigoBarras: dto.sku ? "" : (dto.id?.slice(0, 8) ?? ""),
    descricao: dto.description ?? "",
    categoria: "Armação",
    subcategoria: undefined,
    marca: undefined,
    modelo: undefined,
    colecao: undefined,
    tipo: "produto",
    status: dto.status === "active" ? "active" : "inactive",
    categoriaOptica: "armacao",
    fiscal: {
      ncm: "",
      cfopPadrao: "",
      origemProduto: "0"
    },
    precoCustos: {
      custo: dto.cost ?? 0,
      precoVenda: dto.price ?? 0,
      precoPorFilial: []
    },
    estoque: {
      controlaEstoque: dto.stockControl,
      branchName: "Matriz",
      estoqueAtual: dto.stock ?? 0,
      reservado: 0,
      emCondicional: 0,
      emTransito: 0,
      disponivel: dto.stock ?? 0
    },
    variacoes: [],
    fornecedores: [],
    midia: {
      galeriaUrls: [],
      arquivosTecnicos: []
    }
  };
}

function toRegistryRecord(dto: BackendProductDto): RegistryRecord<ProdutoData> {
  return {
    id: dto.id,
    version: 1,
    status: dto.status === "active" ? "active" : "inactive",
    createdAt: dto.createdAt,
    updatedAt: dto.createdAt,
    audit: [],
    attachments: [],
    data: toProdutoData(dto)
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
      path: "/catalog/products",
      method: "GET",
      query: backendQuery,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro" }, { status: res.status });
    }

    const backend = (payload?.data ?? payload) as any;
    const list = Array.isArray(backend)
      ? (backend as BackendProductDto[])
      : backend && Array.isArray(backend.items)
        ? (backend.items as BackendProductDto[])
        : backend && Array.isArray(backend.Items)
          ? (backend.Items as BackendProductDto[])
          : [];

    const page = typeof backend?.page === "number" ? backend.page : Math.max(1, Number(query.get("page") ?? "1"));
    const pageSize = typeof backend?.pageSize === "number" ? backend.pageSize : Math.max(1, Number(query.get("pageSize") ?? "20"));
    const total = typeof backend?.total === "number" 
      ? backend.total 
      : typeof backend?.totalCount === "number"
        ? backend.totalCount
        : list.length;

    const items = list.map(toRegistryRecord);
    const response: RegistryListResponse<ProdutoData> = {
      items,
      total,
      page,
      pageSize
    };

    return NextResponse.json(response);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

function toBackendProductUpsert(raw: any) {
  const data = raw?.data ?? raw;
  return {
    name: data?.nome ?? data?.name ?? "",
    sku: data?.sku ?? data?.codigoInterno ?? null,
    description: data?.descricao ?? data?.description ?? null,
    brandId: data?.brandId || null,
    categoryId: data?.categoryId || null,
    collectionId: data?.collectionId || null,
    status: raw?.status ?? data?.status ?? "active",
    price: data?.precoCustos?.precoVenda ?? data?.price ?? null,
    cost: data?.precoCustos?.custo ?? data?.cost ?? null,
    stockControl: data?.estoque?.controlaEstoque ?? data?.stockControl ?? true,
    productType: data?.productType ?? data?.tipo ?? "frame",
    attributes: data?.modelId ? JSON.stringify({ modelId: data.modelId, modelName: data.modelName }) : null
  };
}

export async function POST(request: NextRequest) {
  try {
    const body = await request.json().catch(() => ({}));
    const payloadToSend = toBackendProductUpsert(body);

    const { res, payload } = await fetchBackendJson({
      path: "/catalog/products",
      method: "POST",
      body: payloadToSend,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao cadastrar produto" }, { status: res.status });
    }

    const dto = payload as BackendProductDto;
    const record = toRegistryRecord(dto);
    return NextResponse.json(record, { status: 201 });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
