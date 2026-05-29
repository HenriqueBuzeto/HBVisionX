import { z } from "zod";

const digits = (min: number, max?: number) => {
  if (typeof max === "number") {
    return z
      .string()
      .min(min, "Campo obrigatório")
      .max(max, "Valor inválido")
      .regex(/^\d+$/, "Somente dígitos");
  }
  return z
    .string()
    .min(min, "Campo obrigatório")
    .regex(/^\d+$/, "Somente dígitos");
};

export const fornecedorAddressSchema = z.object({
  cep: z.string().min(1, "CEP obrigatório"),
  street: z.string().min(1, "Logradouro obrigatório"),
  number: z.string().min(1, "Número obrigatório"),
  complement: z.string().optional().default(""),
  neighborhood: z.string().optional().default(""),
  city: z.string().min(1, "Cidade obrigatória"),
  state: z.string().min(2, "UF inválida").max(2, "UF inválida")
});

export const fornecedorContactSchema = z.object({
  name: z.string().min(1, "Nome do contato obrigatório"),
  phone: digits(10, 11).refine((v) => v.length === 10 || v.length === 11, "Telefone inválido"),
  email: z.string().email("E-mail inválido").optional().or(z.literal(""))
});

export const fornecedorFiscalSchema = z.object({
  razaoSocial: z.string().min(2, "Razão social obrigatória"),
  nomeFantasia: z.string().optional().default(""),
  cnpj: digits(14, 14).refine((v) => v.length === 14, "CNPJ inválido"),
  ie: z.string().optional().default(""),
  ieIsento: z.boolean().optional().default(false),
  im: z.string().optional().default(""),
  regimeTributario: z.string().optional().default("")
});

export const fornecedorFinanceiroSchema = z
  .object({
    prazoPagamentoDias: z.number().min(0).max(365).optional(),
    banco: z.string().optional().default(""),
    agencia: z.string().optional().default(""),
    conta: z.string().optional().default(""),
    pixChave: z.string().optional().default("")
  })
  .optional();

export const fornecedorDataSchema = z.object({
  code: z.string().min(1, "Código obrigatório"),
  name: z.string().min(2, "Nome obrigatório"),
  contact: fornecedorContactSchema,
  address: fornecedorAddressSchema,
  fiscal: fornecedorFiscalSchema,
  financeiro: fornecedorFinanceiroSchema,
  tags: z.array(z.string()).default([]),
  notes: z.string().optional().default("")
});

export type FornecedorDataValues = z.infer<typeof fornecedorDataSchema>;
