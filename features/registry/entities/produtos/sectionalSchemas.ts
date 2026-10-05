import { z } from "zod";
import { validateGtin } from "@/lib/utils/gtinValidator";

/**
 * 1. GENERAL SECTION SCHEMA
 * Corresponds 1:1 to UpdateProductGeneralRequest backend DTO
 */
export const updateGeneralSchema = z.object({
  name: z.string().trim().min(2, "Nome é obrigatório e deve ter no mínimo 2 caracteres"),
  sku: z.string().trim().optional().nullable(),
  description: z.string().trim().optional().nullable(),
  brandId: z.string().uuid("ID de marca inválido").optional().nullable().or(z.literal("")),
  categoryId: z.string().uuid("ID de categoria inválido").optional().nullable().or(z.literal("")),
  collectionId: z.string().uuid("ID de coleção inválido").optional().nullable().or(z.literal("")),
  status: z.enum(["active", "inactive", "blocked"]).default("active"),
  stockControl: z.boolean().default(true),
  productType: z.enum(["frame", "lens", "contact_lens", "sunglass", "accessory", "service"]).default("frame"),
  version: z.number().int()
});

export type UpdateGeneralFormValues = z.infer<typeof updateGeneralSchema>;

/**
 * 2. OPTICAL SPECIFICATION SCHEMA
 * Corresponds 1:1 to UpdateProductOpticalSpecificationRequest backend DTO
 */
export const updateOpticalFrameSchema = z.object({
  model: z.string().trim().optional().nullable(),
  color: z.string().trim().optional().nullable(),
  material: z.string().trim().optional().nullable(),
  gender: z.string().trim().optional().nullable(),
  shape: z.string().trim().optional().nullable(),
  eyeSize: z.number().min(0, "Aro (A) deve ser positivo").optional().nullable(),
  bridge: z.number().min(0, "Ponte (DBL) deve ser positiva").optional().nullable(),
  temple: z.number().min(0, "Haste deve ser positiva").optional().nullable(),
  measureB: z.number().min(0, "Altura (B) deve ser positiva").optional().nullable(),
  ed: z.number().min(0, "Diagonal (ED) deve ser positiva").optional().nullable(),
  manufacturerCode: z.string().trim().optional().nullable(),
  internalCode: z.string().trim().optional().nullable()
});

export const updateOpticalLensSchema = z.object({
  manufacturer: z.string().trim().optional().nullable(),
  line: z.string().trim().optional().nullable(),
  lensType: z.string().trim().optional().nullable(),
  index: z.number().min(1, "Índice de refração inválido").max(2.5, "Índice de refração inválido").optional().nullable(),
  material: z.string().trim().optional().nullable(),
  blueLight: z.boolean().default(false),
  photosensitive: z.boolean().default(false),
  polarized: z.boolean().default(false),
  antiReflective: z.boolean().default(false),
  warrantyMonths: z.number().int().min(0, "Meses de garantia inválido").optional().nullable()
});

export const updateOpticalSpecificationSchema = z.object({
  productType: z.string().min(1),
  version: z.number().int(),
  frame: updateOpticalFrameSchema.optional().nullable(),
  lens: updateOpticalLensSchema.optional().nullable()
});

export type UpdateOpticalSpecificationFormValues = z.infer<typeof updateOpticalSpecificationSchema>;

/**
 * 3. COMMERCIAL SECTION SCHEMA
 * Corresponds 1:1 to UpdateProductCommercialRequest backend DTO
 */
export const updateCommercialSchema = z.object({
  price: z.number({ invalid_type_error: "Preço de venda deve ser numérico" }).min(0, "Preço de venda não pode ser negativo"),
  cost: z.number({ invalid_type_error: "Custo deve ser numérico" }).min(0, "Custo não pode ser negativo").optional().nullable(),
  version: z.number().int()
});

export type UpdateCommercialFormValues = z.infer<typeof updateCommercialSchema>;

/**
 * 4. FISCAL SECTION SCHEMA
 * Corresponds 1:1 to UpdateProductFiscalRequest backend DTO
 */
const ncmRegex = /^\d{8}$/;
const cestRegex = /^\d{7}$/;

export const updateFiscalSchema = z.object({
  ncm: z.string().trim().optional().nullable().refine((v) => !v || ncmRegex.test(v), "NCM deve conter exatamente 8 dígitos"),
  cest: z.string().trim().optional().nullable().refine((v) => !v || cestRegex.test(v), "CEST deve conter exatamente 7 dígitos"),
  originCode: z.number().int().min(0).max(8).optional().nullable(),
  taxUnit: z.string().trim().min(1, "Unidade tributável obrigatória").default("UN"),
  cfopSaidaInterna: z.string().trim().min(4, "CFOP deve conter no mínimo 4 dígitos").default("5.102"),
  version: z.number().int()
});

export type UpdateFiscalFormValues = z.infer<typeof updateFiscalSchema>;

/**
 * 5. BARCODE ADD SCHEMA
 * Corresponds 1:1 to AddProductBarcodeRequest backend DTO
 */
export const addBarcodeSchema = z.object({
  barcode: z.string().trim().min(1, "Código de barras obrigatório").refine((val) => {
    const res = validateGtin(val);
    return res.isValid;
  }, "Código de barras GTIN/EAN inválido ou dígito verificador incorreto"),
  type: z.enum(["gtin_8", "gtin_12", "gtin_13", "gtin_14", "ean", "internal"]).default("gtin_13"),
  isPrimary: z.boolean().default(false)
});

export type AddBarcodeFormValues = z.infer<typeof addBarcodeSchema>;
