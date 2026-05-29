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

export const clienteAddressSchema = z.object({
  cep: z.string().min(1, "CEP obrigatório"),
  street: z.string().min(1, "Logradouro obrigatório"),
  number: z.string().min(1, "Número obrigatório"),
  complement: z.string().optional().default(""),
  neighborhood: z.string().optional().default(""),
  city: z.string().min(1, "Cidade obrigatória"),
  state: z.string().min(2, "UF inválida").max(2, "UF inválida")
});

export const clienteContactSchema = z.object({
  name: z.string().min(1, "Nome do contato obrigatório"),
  phone: digits(10, 11).refine((v) => v.length === 10 || v.length === 11, "Telefone inválido"),
  email: z.string().email("E-mail inválido").optional().or(z.literal(""))
});

export const clienteDataSchema = z.object({
  code: z.string().min(2, "Código obrigatório"),
  name: z.string().min(2, "Nome obrigatório"),
  document: digits(11, 14).refine((v) => v.length === 11 || v.length === 14, "Documento inválido"),
  contact: clienteContactSchema,
  address: clienteAddressSchema,
  gender: z.enum(["feminino", "masculino", "outro"]).optional(),
  birthDate: z.string().optional(),
  tags: z.array(z.string()).default([]),
  notes: z.string().optional().default("")
});

export type ClienteDataValues = z.infer<typeof clienteDataSchema>;

