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

export const medicoDataSchema = z.object({
  code: z.string().min(1, "Código obrigatório"),
  name: z.string().min(2, "Nome obrigatório"),
  crm: z.string().min(2, "CRM obrigatório"),
  crmUf: z.string().min(2, "UF inválida").max(2, "UF inválida"),
  specialty: z.string().min(2, "Especialidade obrigatória"),
  phone: digits(10, 11).refine((v) => v.length === 10 || v.length === 11, "Telefone inválido"),
  cpf: digits(11, 11).optional().or(z.literal("")),
  email: z.string().email("E-mail inválido").optional().or(z.literal("")),
  address: z
    .object({
      cep: z.string().optional().default(""),
      street: z.string().optional().default(""),
      number: z.string().optional().default(""),
      complement: z.string().optional().default(""),
      neighborhood: z.string().optional().default(""),
      city: z.string().optional().default(""),
      state: z.string().optional().default("")
    })
    .optional(),
  tags: z.array(z.string()).default([]),
  notes: z.string().optional().default("")
});

export type MedicoDataValues = z.infer<typeof medicoDataSchema>;
