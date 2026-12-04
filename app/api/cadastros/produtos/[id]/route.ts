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
  version?: number;
  createdAt: string;
  updatedAt?: string;
  stock?: number | null;
  categoryId?: string | null;
  categoryName?: string | null;
  brandId?: string | null;
  brandName?: string | null;
  collectionId?: string | null;
  collectionName?: string | null;
  taxProfile?: any;
  attributes?: any;
  barcodes?: Array<{ id?: string; barcode: string; isPrimary?: boolean; type?: string }>;
  fiscalProfile?: {
    ncm?: string | null;
    cest?: string | null;
    cfopSaidaInterna?: string | null;
    originCode?: number | null;
    taxUnit?: string | null;
  } | null;
  frame?: {
    model?: string | null;
    color?: string | null;
    material?: string | null;
    gender?: string | null;
    shape?: string | null;
    bridge?: number | null;
    temple?: number | null;
    eyeSize?: number | null;
    measureB?: number | null;
    ed?: number | null;
    manufacturerCode?: string | null;
    internalCode?: string | null;
    shapeId?: string | null;
    shapeName?: string | null;
    genderId?: string | null;
    genderName?: string | null;
    mountTypeId?: string | null;
    mountTypeName?: string | null;
    primaryColorId?: string | null;
    primaryColorName?: string | null;
    materials?: Array<{ id: string; name: string; code?: string | null; isActive?: boolean; version?: number }> | null;
  } | null;
  lens?: {
    manufacturer?: string | null;
    line?: string | null;
    lensType?: string | null;
    index?: string | null;
    material?: string | null;
    blueLight?: boolean | null;
    photosensitive?: boolean | null;
    polarized?: boolean | null;
    antiReflective?: boolean | null;
    warrantyMonths?: number | null;
    manufacturerId?: string | null;
    manufacturerName?: string | null;
    lineId?: string | null;
    lineName?: string | null;
    designId?: string | null;
    designName?: string | null;
    materialId?: string | null;
    materialName?: string | null;
    refractiveIndexId?: string | null;
    refractiveIndexValue?: number | null;
    refractiveIndexLabel?: string | null;
    treatments?: Array<{ id: string; name: string; category?: string; isActive?: boolean; version?: number }> | null;
  } | null;
  brand?: { id: string; name: string; code?: string | null; isActive: boolean; version: number } | null;
  model?: { id: string; brandId: string; name: string; code: string; isActive: boolean; version: number } | null;
  category?: { id: string; name: string; code?: string | null; nodeType: "GROUP" | "CATEGORY" | "SUBGROUP"; parentId?: string | null; isActive: boolean; version: number } | null;
  collection?: { id: string; name: string } | null;
  stockBalances?: Array<{
    branchId: string;
    branchName: string;
    balance?: number;
    physicalQuantity?: number;
    reserved?: number;
    reservedQuantity?: number;
    available?: number;
    availableQuantity?: number;
    minStock?: number;
    maxStock?: number;
    location?: string;
  }>;
  suppliers?: Array<{
    id?: string;
    supplierId: string;
    supplierName?: string;
    name?: string;
    supplierDocument?: string;
    supplierCnpj?: string;
    supplierProductCode?: string;
    supplierReference?: string;
    lastCost?: number | null;
    costPrice?: number | null;
    leadTimeDays?: number | null;
    deliveryDays?: number | null;
    isPreferred?: boolean;
    principal?: boolean;
    notes?: string | null;
  }>;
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

function toProdutoData(dto: BackendProductDto): ProdutoData {
  const primaryBarcode = dto.barcodes?.find((b) => b.isPrimary)?.barcode || dto.barcodes?.[0]?.barcode || "";
  const optCategory: ProdutoData["categoriaOptica"] = 
    dto.productType === "frame" ? "armacao" :
    dto.productType === "lens" ? "lente" :
    dto.productType === "contact_lens" ? "lente_contato" :
    dto.productType === "accessory" ? "acessorio" : "outro";

  const totalBalance = dto.stockBalances && dto.stockBalances.length > 0
    ? dto.stockBalances.reduce((acc, b) => acc + (b.physicalQuantity ?? b.balance ?? 0), 0)
    : (dto.stock ?? 0);

  const totalReserved = dto.stockBalances && dto.stockBalances.length > 0
    ? dto.stockBalances.reduce((acc, b) => acc + (b.reservedQuantity ?? b.reserved ?? 0), 0)
    : 0;

  return {
    nome: dto.name ?? "",
    codigoInterno: dto.sku ?? dto.id?.slice(0, 8) ?? "",
    sku: dto.sku ?? "",
    codigoBarras: primaryBarcode || undefined,
    barcodes: dto.barcodes?.map((b) => ({
      id: b.id,
      barcode: b.barcode,
      type: b.type ?? "ean13",
      isPrimary: b.isPrimary ?? false
    })) ?? (primaryBarcode ? [{ barcode: primaryBarcode, type: "ean13", isPrimary: true }] : []),
    descricao: dto.description ?? "",
    categoria: dto.categoryName || (dto.productType === "lens" ? "Lente" : "Armação"),
    categoriaId: dto.categoryId || undefined,
    subcategoria: undefined,
    marca: dto.brandName || undefined,
    marcaId: dto.brandId || undefined,
    modelo: dto.frame?.model || undefined,
    colecao: dto.collectionName || undefined,
    colecaoId: dto.collectionId || undefined,
    tipo: dto.productType === "service" ? "servico" : "produto",
    status: dto.status === "active" ? "active" : dto.status === "blocked" ? "blocked" : "inactive",
    categoriaOptica: optCategory,
    fiscal: {
      ncm: dto.fiscalProfile?.ncm || "",
      cest: dto.fiscalProfile?.cest || undefined,
      cfopPadrao: dto.fiscalProfile?.cfopSaidaInterna || "5.102",
      cfopSaidaInterna: dto.fiscalProfile?.cfopSaidaInterna || "5.102",
      origemProduto: dto.fiscalProfile?.originCode !== undefined && dto.fiscalProfile?.originCode !== null
        ? String(dto.fiscalProfile.originCode)
        : undefined,
      originCode: dto.fiscalProfile?.originCode ?? undefined,
      taxUnit: dto.fiscalProfile?.taxUnit || "UN"
    },
    precoCustos: {
      custo: dto.cost ?? (null as any),
      precoVenda: dto.price ?? 0,
      margem: dto.price && dto.cost !== null && dto.cost !== undefined && dto.price > 0 ? ((dto.price - dto.cost) / dto.price) * 100 : undefined,
      markup: dto.cost && dto.cost > 0 && dto.price ? ((dto.price - dto.cost) / dto.cost) * 100 : undefined,
      precoPorFilial: []
    },
    estoque: {
      controlaEstoque: dto.stockControl,
      branchName: "Matriz",
      estoqueAtual: totalBalance,
      reservado: totalReserved,
      emCondicional: 0,
      emTransito: 0,
      disponivel: Math.max(0, totalBalance - totalReserved),
      balancesByBranch: dto.stockBalances?.map((sb) => {
        const phys = sb.physicalQuantity ?? sb.balance ?? 0;
        const res = sb.reservedQuantity ?? sb.reserved ?? 0;
        const avail = sb.availableQuantity ?? sb.available ?? Math.max(0, phys - res);
        return {
          branchId: sb.branchId,
          branchName: sb.branchName,
          balance: phys,
          reserved: res,
          available: avail,
          minStock: sb.minStock,
          maxStock: sb.maxStock
        };
      }) || []
    },
    opticoArmacao: dto.frame ? {
      ponte: dto.frame.bridge !== null && dto.frame.bridge !== undefined ? String(dto.frame.bridge) : undefined,
      haste: dto.frame.temple !== null && dto.frame.temple !== undefined ? String(dto.frame.temple) : undefined,
      frontal: dto.frame.eyeSize !== null && dto.frame.eyeSize !== undefined ? String(dto.frame.eyeSize) : undefined,
      medidaB: dto.frame.measureB !== null && dto.frame.measureB !== undefined ? String(dto.frame.measureB) : undefined,
      ed: dto.frame.ed !== null && dto.frame.ed !== undefined ? String(dto.frame.ed) : undefined,
      material: dto.frame.material || undefined,
      cor: dto.frame.color || undefined,
      formato: dto.frame.shape || undefined,
      genero: dto.frame.gender || undefined,
      codigoFabricante: dto.frame.manufacturerCode || undefined,
      codigoInterno: dto.frame.internalCode || undefined,
      shapeId: dto.frame.shapeId || undefined,
      shapeName: dto.frame.shapeName || undefined,
      genderId: dto.frame.genderId || undefined,
      genderName: dto.frame.genderName || undefined,
      mountTypeId: dto.frame.mountTypeId || undefined,
      mountTypeName: dto.frame.mountTypeName || undefined,
      primaryColorId: dto.frame.primaryColorId || undefined,
      primaryColorName: dto.frame.primaryColorName || undefined,
      materials: dto.frame.materials || []
    } : undefined,
    opticoLente: dto.lens ? {
      fabricante: dto.lens.manufacturer || undefined,
      linha: dto.lens.line || undefined,
      tipoLente: (dto.lens.lensType as any) || undefined,
      indice: dto.lens.index || undefined,
      material: dto.lens.material || undefined,
      luzAzul: dto.lens.blueLight ?? null,
      fotossensivel: dto.lens.photosensitive ?? null,
      polarizada: dto.lens.polarized ?? null,
      antirreflexo: dto.lens.antiReflective ?? null,
      garantiaMeses: dto.lens.warrantyMonths ?? undefined,
      manufacturerId: dto.lens.manufacturerId || undefined,
      manufacturerName: dto.lens.manufacturerName || undefined,
      lineId: dto.lens.lineId || undefined,
      lineName: dto.lens.lineName || undefined,
      designId: dto.lens.designId || undefined,
      designName: dto.lens.designName || undefined,
      materialId: dto.lens.materialId || undefined,
      materialName: dto.lens.materialName || undefined,
      refractiveIndexId: dto.lens.refractiveIndexId || undefined,
      refractiveIndexValue: dto.lens.refractiveIndexValue ?? undefined,
      refractiveIndexLabel: dto.lens.refractiveIndexLabel || undefined,
      treatments: dto.lens.treatments || []
    } : undefined,
    variacoes: [],
    brandLookup: dto.brand || undefined,
    modelLookup: dto.model || undefined,
    categoryLookup: dto.category || undefined,
    collectionLookup: dto.collection || undefined,
    fornecedores: dto.suppliers?.map((s: any) => ({
      id: s.id,
      supplierId: s.supplierId,
      fornecedorNome: s.supplierName || s.name || "Fornecedor",
      principal: Boolean(s.isPreferred ?? s.isPrimary ?? s.principal ?? false),
      precoCompra: s.lastCost ?? s.costPrice ?? (dto.cost !== undefined ? dto.cost : undefined),
      prazoEntregaDias: s.leadTimeDays ?? s.deliveryDays ?? undefined,
      codigoFornecedor: s.supplierProductCode || s.supplierReference || "",
      referenciaFornecedor: s.supplierReference || undefined,
      observacoes: s.notes || undefined
    })) || [],
    midia: {
      galeriaUrls: [],
      arquivosTecnicos: []
    }
  };
}

function toRegistryRecord(dto: BackendProductDto): RegistryRecord<ProdutoData> {
  return {
    id: dto.id,
    version: dto.version ?? 1,
    status: dto.status === "active" ? "active" : dto.status === "blocked" ? "blocked" : "inactive",
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt || dto.createdAt,
    audit: [],
    attachments: [],
    data: toProdutoData(dto)
  };
}

function toBackendProductUpsert(raw: any) {
  const data = raw?.data ?? raw;
  const optCat = data?.categoriaOptica;
  const pType = data?.tipo === "servico" ? "service" :
    optCat === "armacao" ? "frame" :
    optCat === "lente" ? "lens" :
    optCat === "lente_contato" ? "contact_lens" :
    optCat === "solar" ? "sunglass" :
    optCat === "acessorio" ? "accessory" : (data?.productType ?? "frame");

  return {
    name: data?.nome ?? data?.name ?? "",
    sku: data?.sku ?? data?.codigoInterno ?? null,
    description: data?.descricao ?? data?.description ?? null,
    status: raw?.status ?? data?.status ?? "active",
    price: data?.precoCustos?.precoVenda ?? data?.price ?? null,
    cost: data?.precoCustos?.custo ?? data?.cost ?? null,
    stockControl: data?.estoque?.controlaEstoque ?? data?.stockControl ?? true,
    productType: pType,
    brandId: data?.marcaId || null,
    categoryId: data?.categoriaId || null,
    collectionId: data?.colecaoId || null,
    taxProfile: {
      ncm: data?.fiscal?.ncm || null,
      cest: data?.fiscal?.cest || null,
      cfop: data?.fiscal?.cfopPadrao || null,
      origin: data?.fiscal?.origemProduto || "0",
      cstIcms: data?.fiscal?.cstIcms || null,
      csosn: data?.fiscal?.csosn || null,
      cstPis: data?.fiscal?.cstPis || null,
      cstCofins: data?.fiscal?.cstCofins || null,
      ibs: data?.fiscal?.ibs || null,
      cbs: data?.fiscal?.cbs || null
    },
    attributes: {
      opticalCategory: optCat,
      opticoArmacao: data?.opticoArmacao || null,
      opticoLente: data?.opticoLente || null
    }
  };
}

export async function GET(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}`,
      method: "GET",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao buscar produto" }, { status: res.status });
    }

    const dto = payload as BackendProductDto;
    const record = toRegistryRecord(dto);
    return NextResponse.json(record);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PUT(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const body = await request.json().catch(() => ({}));
    const payloadToSend = toBackendProductUpsert(body);

    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}`,
      method: "PUT",
      body: payloadToSend,
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao atualizar produto" }, { status: res.status });
    }

    const dto = payload as BackendProductDto;
    const record = toRegistryRecord(dto);
    return NextResponse.json(record);
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}

export async function PATCH(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  return PUT(request, context);
}

export async function DELETE(request: NextRequest, context: { params: Promise<{ id: string }> }) {
  const params = await context.params;
  try {
    const { res, payload } = await fetchBackendJson({
      path: `/catalog/products/${encodeURIComponent(params.id)}`,
      method: "DELETE",
      requestHeaders: request.headers
    });

    if (!res.ok) {
      return NextResponse.json(payload ?? { message: "Erro ao excluir produto" }, { status: res.status });
    }

    return NextResponse.json(payload ?? { success: true });
  } catch (err: any) {
    return NextResponse.json({ message: err?.message ?? "Erro" }, { status: 400 });
  }
}
