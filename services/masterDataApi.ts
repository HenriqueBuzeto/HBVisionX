export interface MasterDataLookupDto {
  id: string;
  label: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface ProductCategoryLookupDto {
  id: string;
  name: string;
  code?: string | null;
  nodeType: "GROUP" | "CATEGORY" | "SUBGROUP";
  parentId?: string | null;
  isActive: boolean;
  version: number;
}

export interface ProductCategoryNodeDto {
  id: string;
  name: string;
  code?: string | null;
  nodeType: "GROUP" | "CATEGORY" | "SUBGROUP";
  parentId?: string | null;
  sortOrder: number;
  isActive: boolean;
  version: number;
  usageCount: number;
  createdAt: string;
  updatedAt: string;
  children: ProductCategoryNodeDto[];
}

export interface BrandSupplierItemDto {
  id: string;
  supplierId: string;
  supplierName: string;
  isDefault: boolean;
  isActive: boolean;
  notes?: string | null;
}

export interface ProductBrandLookupDto {
  id: string;
  name: string;
  code?: string | null;
  defaultSupplierId?: string | null;
  defaultSupplierName?: string | null;
  segment?: string | null;
  defaultWarrantyMonths?: number | null;
  suggestedMarkupPercent?: number | null;
  isActive: boolean;
  version: number;
}

export interface ProductBrandAdminDto {
  id: string;
  name: string;
  code?: string | null;
  normalizedName: string;
  manufacturerName?: string | null;
  segment?: string | null;
  defaultSupplierId?: string | null;
  defaultSupplierName?: string | null;
  defaultWarrantyMonths?: number | null;
  suggestedMarkupPercent?: number | null;
  representativeName?: string | null;
  representativePhone?: string | null;
  representativeEmail?: string | null;
  notes?: string | null;
  isActive: boolean;
  version: number;
  usageCount: number;
  suppliers: BrandSupplierItemDto[];
  createdAt: string;
  updatedAt: string;
}

export interface ProductModelLookupDto {
  id: string;
  brandId: string;
  name: string;
  code: string;
  isActive: boolean;
  version: number;
}

export interface ProductModelAdminDto {
  id: string;
  brandId: string;
  brandName: string;
  name: string;
  code: string;
  normalizedCode: string;
  description?: string | null;
  isActive: boolean;
  version: number;
  usageCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface ProductCollectionLookupDto {
  id: string;
  name: string;
}

export interface ProductCollectionAdminDto {
  id: string;
  name: string;
  usageCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface FrameMaterialDto {
  id: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CatalogColorDto {
  id: string;
  name: string;
  hexCode?: string | null;
  isActive: boolean;
  version: number;
}

export interface FrameShapeDto {
  id: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CatalogGenderDto {
  id: string;
  name: string;
  code: string;
  isActive: boolean;
  version: number;
}

export interface FrameMountTypeDto {
  id: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface LensManufacturerDto {
  id: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface LensLineDto {
  id: string;
  manufacturerId: string;
  manufacturerName: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface LensDesignDto {
  id: string;
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface LensMaterialDto {
  id: string;
  name: string;
  defaultIndex?: number | null;
  abbeValue?: number | null;
  isActive: boolean;
  version: number;
}

export interface LensRefractiveIndexDto {
  id: string;
  value: number;
  label: string;
  sortOrder: number;
  isActive: boolean;
  version: number;
}

export interface LensTreatmentDto {
  id: string;
  name: string;
  category: string;
  isActive: boolean;
  version: number;
}

export interface PaginatedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface BrandSupplierInputRequest {
  supplierId: string;
  isDefault: boolean;
  isActive: boolean;
  notes?: string | null;
}

// Request Types
export interface CreateProductBrandRequest {
  name: string;
  code?: string | null;
  manufacturerName?: string | null;
  segment?: string | null;
  defaultSupplierId?: string | null;
  defaultWarrantyMonths?: number | null;
  suggestedMarkupPercent?: number | null;
  representativeName?: string | null;
  representativePhone?: string | null;
  representativeEmail?: string | null;
  notes?: string | null;
  suppliers?: BrandSupplierInputRequest[] | null;
}

export interface UpdateProductBrandRequest {
  name: string;
  code?: string | null;
  manufacturerName?: string | null;
  segment?: string | null;
  defaultSupplierId?: string | null;
  defaultWarrantyMonths?: number | null;
  suggestedMarkupPercent?: number | null;
  representativeName?: string | null;
  representativePhone?: string | null;
  representativeEmail?: string | null;
  notes?: string | null;
  isActive: boolean;
  version: number;
  suppliers?: BrandSupplierInputRequest[] | null;
}

export interface CreateProductModelRequest {
  brandId: string;
  name: string;
  code: string;
  description?: string | null;
}

export interface UpdateProductModelRequest {
  name: string;
  code: string;
  description?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateProductCategoryRequest {
  name: string;
  code?: string | null;
  nodeType: "GROUP" | "CATEGORY" | "SUBGROUP";
  parentId?: string | null;
  sortOrder?: number;
}

export interface UpdateProductCategoryRequest {
  name: string;
  code?: string | null;
  sortOrder: number;
  isActive: boolean;
  version: number;
}

export interface CreateProductCollectionRequest {
  name: string;
}

export interface UpdateProductCollectionRequest {
  name: string;
}

export interface CreateFrameMaterialRequest {
  name: string;
  code?: string | null;
}

export interface UpdateFrameMaterialRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateCatalogColorRequest {
  name: string;
  hexCode?: string | null;
}

export interface UpdateCatalogColorRequest {
  name: string;
  hexCode?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateFrameShapeRequest {
  name: string;
  code?: string | null;
}

export interface UpdateFrameShapeRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateFrameMountTypeRequest {
  name: string;
  code?: string | null;
}

export interface UpdateFrameMountTypeRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateLensManufacturerRequest {
  name: string;
  code?: string | null;
}

export interface UpdateLensManufacturerRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateLensLineRequest {
  manufacturerId: string;
  name: string;
  code?: string | null;
}

export interface UpdateLensLineRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateLensDesignRequest {
  name: string;
  code?: string | null;
}

export interface UpdateLensDesignRequest {
  name: string;
  code?: string | null;
  isActive: boolean;
  version: number;
}

export interface CreateLensMaterialRequest {
  name: string;
  defaultIndex?: number | null;
  abbeValue?: number | null;
}

export interface UpdateLensMaterialRequest {
  name: string;
  defaultIndex?: number | null;
  abbeValue?: number | null;
  isActive: boolean;
  version: number;
}

export interface CreateLensRefractiveIndexRequest {
  value: number;
  label: string;
  sortOrder?: number;
}

export interface UpdateLensRefractiveIndexRequest {
  value: number;
  label: string;
  sortOrder: number;
  isActive: boolean;
  version: number;
}

export interface CreateLensTreatmentRequest {
  name: string;
  category: string;
}

export interface UpdateLensTreatmentRequest {
  name: string;
  category: string;
  isActive: boolean;
  version: number;
}

// Client API Helper
async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const res = await fetch(`/api/catalog${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      Accept: "application/json",
      ...(options?.headers || {})
    }
  });

  if (res.status === 204) {
    return undefined as unknown as T;
  }

  const data = await res.json().catch(() => null);

  if (!res.ok) {
    const error = new Error(data?.message || `Request failed with status ${res.status}`);
    (error as any).status = res.status;
    (error as any).code = data?.code || "UNKNOWN_ERROR";
    (error as any).data = data;
    throw error;
  }

  return data as T;
}

export const masterDataApi = {
  // Lookups compactos para Comboboxes
  lookups: {
    brands: (params?: { q?: string; activeOnly?: boolean; limit?: number }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      if (params?.limit) q.set("limit", String(params.limit));
      const qs = q.toString();
      return request<MasterDataLookupDto[]>(`/lookup/brands${qs ? `?${qs}` : ""}`);
    },

    models: (params?: { brandId?: string; q?: string; activeOnly?: boolean; limit?: number }) => {
      const q = new URLSearchParams();
      if (params?.brandId) q.set("brandId", params.brandId);
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      if (params?.limit) q.set("limit", String(params.limit));
      const qs = q.toString();
      return request<MasterDataLookupDto[]>(`/lookup/models${qs ? `?${qs}` : ""}`);
    },

    categories: (params?: { nodeType?: "GROUP" | "CATEGORY" | "SUBGROUP"; parentId?: string; q?: string; activeOnly?: boolean; limit?: number }) => {
      const q = new URLSearchParams();
      if (params?.nodeType) q.set("nodeType", params.nodeType);
      if (params?.parentId) q.set("parentId", params.parentId);
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      if (params?.limit) q.set("limit", String(params.limit));
      const qs = q.toString();
      return request<ProductCategoryLookupDto[]>(`/lookup/categories${qs ? `?${qs}` : ""}`);
    },

    collections: (params?: { q?: string; limit?: number }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.limit) q.set("limit", String(params.limit));
      const qs = q.toString();
      return request<ProductCollectionLookupDto[]>(`/lookup/collections${qs ? `?${qs}` : ""}`);
    },

    frameMaterials: (params?: { q?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<FrameMaterialDto[]>(`/lookup/frame-materials${qs ? `?${qs}` : ""}`);
    },

    colors: (params?: { q?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<CatalogColorDto[]>(`/lookup/catalog-colors${qs ? `?${qs}` : ""}`);
    },

    shapes: (params?: { q?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<FrameShapeDto[]>(`/lookup/frame-shapes${qs ? `?${qs}` : ""}`);
    },

    genders: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<CatalogGenderDto[]>(`/lookup/catalog-genders${qs ? `?${qs}` : ""}`);
    },

    mountTypes: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<FrameMountTypeDto[]>(`/lookup/frame-mount-types${qs ? `?${qs}` : ""}`);
    },

    lensManufacturers: (params?: { q?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensManufacturerDto[]>(`/lookup/lens-manufacturers${qs ? `?${qs}` : ""}`);
    },

    lensLines: (params?: { manufacturerId?: string; q?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.manufacturerId) q.set("manufacturerId", params.manufacturerId);
      if (params?.q) q.set("q", params.q);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensLineDto[]>(`/lookup/lens-lines${qs ? `?${qs}` : ""}`);
    },

    lensDesigns: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensDesignDto[]>(`/lookup/lens-designs${qs ? `?${qs}` : ""}`);
    },

    lensMaterials: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensMaterialDto[]>(`/lookup/lens-materials${qs ? `?${qs}` : ""}`);
    },

    lensRefractiveIndexes: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensRefractiveIndexDto[]>(`/lookup/lens-refractive-indexes${qs ? `?${qs}` : ""}`);
    },

    lensTreatments: (params?: { category?: string; activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.category) q.set("category", params.category);
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<LensTreatmentDto[]>(`/lookup/lens-treatments${qs ? `?${qs}` : ""}`);
    }
  },

  // CRUD Admin APIs
  brands: {
    list: (params?: { q?: string; isActive?: boolean; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.isActive !== undefined) q.set("isActive", String(params.isActive));
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return request<PaginatedResult<ProductBrandAdminDto>>(`/brands${qs ? `?${qs}` : ""}`);
    },
    get: (id: string) => request<ProductBrandAdminDto>(`/brands/${id}`),
    create: (body: CreateProductBrandRequest) =>
      request<ProductBrandLookupDto>("/brands", {
        method: "POST",
        body: JSON.stringify(body)
      }),
    update: (id: string, body: UpdateProductBrandRequest) =>
      request<ProductBrandLookupDto>(`/brands/${id}`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    delete: (id: string) =>
      request<void>(`/brands/${id}`, {
        method: "DELETE"
      })
  },

  models: {
    list: (params?: { brandId?: string; q?: string; isActive?: boolean; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.brandId) q.set("brandId", params.brandId);
      if (params?.q) q.set("q", params.q);
      if (params?.isActive !== undefined) q.set("isActive", String(params.isActive));
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return request<PaginatedResult<ProductModelAdminDto>>(`/models${qs ? `?${qs}` : ""}`);
    },
    get: (id: string) => request<ProductModelAdminDto>(`/models/${id}`),
    create: (body: CreateProductModelRequest) =>
      request<ProductModelLookupDto>("/models", {
        method: "POST",
        body: JSON.stringify(body)
      }),
    update: (id: string, body: UpdateProductModelRequest) =>
      request<ProductModelLookupDto>(`/models/${id}`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    delete: (id: string) =>
      request<void>(`/models/${id}`, {
        method: "DELETE"
      })
  },

  categories: {
    tree: (params?: { activeOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.activeOnly !== undefined) q.set("activeOnly", String(params.activeOnly));
      const qs = q.toString();
      return request<ProductCategoryNodeDto[]>(`/categories/tree${qs ? `?${qs}` : ""}`);
    },
    create: (body: CreateProductCategoryRequest) =>
      request<ProductCategoryLookupDto>("/categories", {
        method: "POST",
        body: JSON.stringify(body)
      }),
    update: (id: string, body: UpdateProductCategoryRequest) =>
      request<ProductCategoryLookupDto>(`/categories/${id}`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    delete: (id: string) =>
      request<void>(`/categories/${id}`, {
        method: "DELETE"
      })
  },

  collections: {
    list: (params?: { q?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.q) q.set("q", params.q);
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return request<PaginatedResult<ProductCollectionAdminDto>>(`/collections${qs ? `?${qs}` : ""}`);
    },
    create: (body: CreateProductCollectionRequest) =>
      request<ProductCollectionLookupDto>("/collections", {
        method: "POST",
        body: JSON.stringify(body)
      }),
    update: (id: string, body: UpdateProductCollectionRequest) =>
      request<ProductCollectionLookupDto>(`/collections/${id}`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    delete: (id: string) =>
      request<void>(`/collections/${id}`, {
        method: "DELETE"
      })
  },

  frameMaterials: {
    create: (body: CreateFrameMaterialRequest) =>
      request<FrameMaterialDto>("/frame-materials", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  colors: {
    create: (body: CreateCatalogColorRequest) =>
      request<CatalogColorDto>("/catalog-colors", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  shapes: {
    create: (body: CreateFrameShapeRequest) =>
      request<FrameShapeDto>("/frame-shapes", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  lensManufacturers: {
    create: (body: CreateLensManufacturerRequest) =>
      request<LensManufacturerDto>("/lens-manufacturers", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  lensLines: {
    create: (body: CreateLensLineRequest) =>
      request<LensLineDto>("/lens-lines", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  lensTreatments: {
    create: (body: CreateLensTreatmentRequest) =>
      request<LensTreatmentDto>("/lens-treatments", {
        method: "POST",
        body: JSON.stringify(body)
      })
  },

  // Sectional Product APIs
  products: {
    getDetails: (id: string) => request<any>(`/products/${id}/details`),
    updateGeneral: (id: string, body: any) =>
      request<any>(`/products/${id}/general`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    updateOpticalSpecification: (id: string, body: any) =>
      request<any>(`/products/${id}/optical-specification`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    updateCommercial: (id: string, body: any) =>
      request<any>(`/products/${id}/commercial`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    updateFiscal: (id: string, body: any) =>
      request<any>(`/products/${id}/fiscal`, {
        method: "PUT",
        body: JSON.stringify(body)
      }),
    addBarcode: (id: string, body: { barcode: string; type?: string; isPrimary: boolean }) =>
      request<any>(`/products/${id}/barcodes`, {
        method: "POST",
        body: JSON.stringify(body)
      }),
    deleteBarcode: (id: string, barcodeId: string) =>
      request<any>(`/products/${id}/barcodes/${barcodeId}`, {
        method: "DELETE"
      }),
    addSupplier: (id: string, body: any) =>
      request<any>(`/products/${id}/suppliers`, {
        method: "POST",
        body: JSON.stringify(body)
      }),
    deleteSupplier: (id: string, supplierAssignmentId: string) =>
      request<any>(`/products/${id}/suppliers/${supplierAssignmentId}`, {
        method: "DELETE"
      })
  }
};
