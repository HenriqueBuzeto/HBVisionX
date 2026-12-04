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
  cep: z.string().optional().default(""),
  street: z.string().optional().default(""),
  number: z.string().optional().default("S/N"),
  complement: z.string().optional().default(""),
  neighborhood: z.string().optional().default(""),
  city: z.string().optional().default(""),
  state: z.string().optional().default("")
});

export const clienteContactSchema = z.object({
  name: z.string().optional().default(""),
  phone: z
    .string()
    .min(1, "Telefone é obrigatório")
    .refine((v) => {
      const d = v.replace(/\D/g, "");
      return d.length >= 10 && d.length <= 11;
    }, "Telefone inválido (deve ter DDD + 8 ou 9 dígitos)"),
  email: z.string().email("E-mail inválido").optional().or(z.literal("")).default("")
});

function isValidCpf(cpf: string): boolean {
  const clean = cpf.replace(/\D/g, "");
  if (clean.length !== 11) return false;
  if (/^(\d)\1{10}$/.test(clean)) return false;

  let sum = 0;
  for (let i = 0; i < 9; i++) {
    sum += Number.parseInt(clean.charAt(i), 10) * (10 - i);
  }
  let rev = 11 - (sum % 11);
  if (rev === 10 || rev === 11) rev = 0;
  if (rev !== Number.parseInt(clean.charAt(9), 10)) return false;

  sum = 0;
  for (let i = 0; i < 10; i++) {
    sum += Number.parseInt(clean.charAt(i), 10) * (11 - i);
  }
  rev = 11 - (sum % 11);
  if (rev === 10 || rev === 11) rev = 0;
  if (rev !== Number.parseInt(clean.charAt(10), 10)) return false;

  return true;
}

function isValidCnpj(cnpj: string): boolean {
  const clean = cnpj.replace(/\D/g, "");
  if (clean.length !== 14) return false;
  if (/^(\d)\1{13}$/.test(clean)) return false;

  let length = clean.length - 2;
  let numbers = clean.substring(0, length);
  const digits = clean.substring(length);
  let sum = 0;
  let pos = length - 7;
  for (let i = length; i >= 1; i--) {
    sum += Number.parseInt(numbers.charAt(length - i), 10) * pos--;
    if (pos < 2) pos = 9;
  }
  let result = sum % 11 < 2 ? 0 : 11 - (sum % 11);
  if (result !== Number.parseInt(digits.charAt(0), 10)) return false;

  length = length + 1;
  numbers = clean.substring(0, length);
  sum = 0;
  pos = length - 7;
  for (let i = length; i >= 1; i--) {
    sum += Number.parseInt(numbers.charAt(length - i), 10) * pos--;
    if (pos < 2) pos = 9;
  }
  result = sum % 11 < 2 ? 0 : 11 - (sum % 11);
  if (result !== Number.parseInt(digits.charAt(1), 10)) return false;

  return true;
}

export const clienteDataSchema = z.object({
  code: z.string().optional().default(""),
  name: z.string().min(2, "Nome do cliente é obrigatório (mínimo 2 caracteres)"),
  document: z
    .string()
    .min(1, "CPF ou CNPJ é obrigatório")
    .refine((v) => {
      const d = v.replace(/\D/g, "");
      if (d.length === 11) return isValidCpf(d);
      if (d.length === 14) return isValidCnpj(d);
      return false;
    }, "CPF ou CNPJ inválido (verifique os dígitos digitados)"),
  rg: z.string().optional().default(""),
  contact: clienteContactSchema,
  address: clienteAddressSchema,
  gender: z.preprocess((v) => (v === "" || v === null ? undefined : v), z.enum(["feminino", "masculino", "outro"]).optional()),
  birthDate: z.preprocess((v) => (v === "" || v === null ? undefined : v), z.string().optional()),
  tags: z.array(z.string()).default([]),
  notes: z.string().optional().default("")
});

export type ClienteDataValues = z.infer<typeof clienteDataSchema>;

