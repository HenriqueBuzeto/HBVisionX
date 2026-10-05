import { z } from "zod";

const EyePrescriptionSchema = z.object({
  sphere: z.number().multipleOf(0.25),
  cylinder: z.number().multipleOf(0.25),
  axis: z.number().int().min(1).max(180).nullable().optional(),
  addition: z.number().multipleOf(0.25).min(0),
  prismHorizontal: z.number().multipleOf(0.25).min(0),
  prismHorizontalBase: z.string(),
  prismVertical: z.number().multipleOf(0.25).min(0),
  prismVerticalBase: z.string(),
}).superRefine((data, ctx) => {
  if (data.cylinder !== 0 && (data.axis === null || data.axis === undefined)) {
    ctx.addIssue({
      code: z.ZodIssueCode.custom,
      message: "Eixo é obrigatório quando há cilindro",
      path: ["axis"],
    });
  }
  if (data.cylinder === 0 && data.axis !== null && data.axis !== undefined) {
    ctx.addIssue({
      code: z.ZodIssueCode.custom,
      message: "Eixo deve ser vazio quando não há cilindro",
      path: ["axis"],
    });
  }
  if (data.prismHorizontal > 0 && !data.prismHorizontalBase) {
    ctx.addIssue({
      code: z.ZodIssueCode.custom,
      message: "Base horizontal é obrigatória para prisma horizontal",
      path: ["prismHorizontalBase"],
    });
  }
  if (data.prismVertical > 0 && !data.prismVerticalBase) {
    ctx.addIssue({
      code: z.ZodIssueCode.custom,
      message: "Base vertical é obrigatória para prisma vertical",
      path: ["prismVerticalBase"],
    });
  }
});

const PrescriptionSchema = z.object({
  prescriptionDate: z.string().min(1, "Data é obrigatória"),
  expiryDate: z.string().min(1, "Validade é obrigatória"),
  prescriberName: z.string().min(1, "Nome do prescritor é obrigatório"),
  prescriberRegistration: z.string(),
  notes: z.string(),
  sourcePrescriptionId: z.string().nullable().optional(),
  rightEye: EyePrescriptionSchema.nullable().optional(),
  leftEye: EyePrescriptionSchema.nullable().optional(),
});

const MeasurementsSchema = z.object({
  dnpRight: z.number().min(0),
  dnpLeft: z.number().min(0),
  rightHeight: z.number().min(0),
  leftHeight: z.number().min(0),
  binocularPd: z.number().min(0),
  nearPd: z.number().min(0),
}).superRefine((data, ctx) => {
  // basic validations, usually if height > 0 it must make sense, etc
});

const FrameSchema = z.object({
  source: z.enum(["CUSTOMER_OWNED", "EXTERNAL", "CATALOG"]),
  productId: z.string().nullable().optional(),
  productVariantId: z.string().nullable().optional(),
  brand: z.string(),
  model: z.string(),
  reference: z.string(),
  sku: z.string(),
  color: z.string(),
  material: z.string(),
  shape: z.string(),
  measureA: z.number().min(0),
  measureB: z.number().min(0),
  dbl: z.number().min(0),
  ed: z.number().min(0),
  templeLength: z.number().min(0),
});

const LensSchema = z.object({
  eye: z.enum(["RIGHT", "LEFT"]),
  productId: z.string().nullable().optional(),
  productVariantId: z.string().nullable().optional(),
  manufacturer: z.string(),
  line: z.string(),
  design: z.string(),
  visionType: z.string(),
  material: z.string(),
  refractiveIndex: z.string(),
  treatment: z.string(),
  photochromic: z.boolean(),
  photochromicTechnology: z.string(),
  polarized: z.boolean(),
  color: z.string(),
  diameter: z.number().min(0),
  notes: z.string(),
});

export const OSSchema = z.object({
  customerId: z.string().min(1, "Cliente é obrigatório"),
  sellerProfileId: z.string().nullable().optional(),
  expectedDeliveryAt: z.string().nullable().optional(),
  quoteId: z.string().nullable().optional(),
  saleId: z.string().nullable().optional(),
  prescription: PrescriptionSchema.nullable().optional(),
  measurements: MeasurementsSchema.nullable().optional(),
  frame: FrameSchema.nullable().optional(),
  lenses: z.array(LensSchema).optional(),
});

export type OSFormValues = z.infer<typeof OSSchema>;
