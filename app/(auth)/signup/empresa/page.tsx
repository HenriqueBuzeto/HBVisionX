"use client";

import { useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  Building2,
  CheckCircle2,
  Crown,
  Mail,
  ShieldCheck,
  Sparkles,
  User,
  Wallet
} from "lucide-react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import { Badge } from "@/components/ui/badge";
import { cn } from "@/utils/cn";

function digitsOnly(v: string) {
  return (v || "").replace(/\D/g, "");
}

function allSameChar(value: string) {
  if (!value) return false;
  for (let i = 1; i < value.length; i++) {
    if (value[i] !== value[0]) return false;
  }
  return true;
}

function cleanAlphanumericCnpj(v: string) {
  return (v || "").toUpperCase().replace(/[^A-Z0-9]/g, "");
}

function isValidCnpj(rawCnpj: string) {
  if (!rawCnpj) return false;
  const clean = cleanAlphanumericCnpj(rawCnpj);
  if (clean.length !== 14) return false;
  if (allSameChar(clean)) return false;

  // Posições 13 e 14 (DVs) devem ser dígitos numéricos estritos
  if (!/^\d$/.test(clean[12]) || !/^\d$/.test(clean[13])) return false;

  const values: number[] = new Array(14);
  for (let i = 0; i < 12; i++) {
    const code = clean.charCodeAt(i);
    if (code >= 48 && code <= 57) {
      values[i] = code - 48; // '0'-'9'
    } else if (code >= 65 && code <= 90) {
      values[i] = code - 48; // Regra RFB ASCII-48: 'A' (65-48=17) até 'Z' (90-48=42)
    } else {
      return false;
    }
  }

  values[12] = Number(clean[12]);
  values[13] = Number(clean[13]);

  const calcDigit = (weights: number[]) => {
    let sum = 0;
    for (let i = 0; i < 12; i++) {
      sum += values[i] * weights[i];
    }
    const mod = sum % 11;
    return mod < 2 ? 0 : 11 - mod;
  };

  const d1 = calcDigit([5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  if (values[12] !== d1) return false;

  const d2 = calcDigit([6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  return values[13] === d2;
}

function isValidCpfDigits(cpfDigits: string) {
  if (!cpfDigits) return false;
  if (cpfDigits.length !== 11) return false;
  if (!/^\d+$/.test(cpfDigits)) return false;
  if (allSameChar(cpfDigits)) return false;

  const numbers = cpfDigits.split("").map((c) => Number(c));

  const calc = (length: number) => {
    let sum = 0;
    for (let i = 0; i < length; i++) {
      sum += numbers[i] * (length + 1 - i);
    }
    const mod = sum % 11;
    return mod < 2 ? 0 : 11 - mod;
  };

  const d1 = calc(9);
  if (numbers[9] !== d1) return false;

  const d2 = calc(10);
  return numbers[10] === d2;
}

function removeDiacritics(value: string) {
  return (value || "")
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .normalize("NFC");
}

function toDomainSlug(value: string) {
  const s = removeDiacritics(value)
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/-+/g, "-")
    .replace(/^-|-$/g, "");

  if (!s) return "empresa";
  return s.length > 80 ? s.slice(0, 80).replace(/-+$/g, "") : s;
}

function toEmailLocalPart(value: string) {
  const s = removeDiacritics(value)
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/-+/g, "-")
    .replace(/^-|-$/g, "");
  return s;
}

function firstSurname(fullLastName: string) {
  const parts = (fullLastName || "").trim().split(/\s+/).filter(Boolean);
  return parts[0] || "";
}

const planOptions = [
  {
    code: "BASIC" as const,
    name: "Basic",
    price: "R$ 299,00/mês",
    icon: Wallet,
    accent: "from-sky-700 to-sky-500",
    perks: ["PDV, OS e estoque essencial", "Vendas, caixa e financeiro básico", "Suporte padrão", "R$ 299,00/loja/mês"]
  },
  {
    code: "PRO" as const,
    name: "Pro",
    price: "R$ 499,00/mês",
    icon: Crown,
    accent: "from-orange-600 to-amber-500",
    perks: ["Tudo do Basic", "DRE Gerencial e DRE por filial", "CRM com IA e Insights", "Gestão de metas e comissões", "Suporte prioritário"]
  }
];

type StepKey = "empresa" | "responsavel" | "plano" | "revisao" | "sucesso";

const steps: { key: StepKey; title: string; description: string }[] = [
  { key: "empresa", title: "Empresa", description: "Dados iniciais e domínio interno." },
  { key: "responsavel", title: "Responsável", description: "Dados do administrador e credenciais." },
  { key: "plano", title: "Plano", description: "Escolha o melhor plano para sua operação." },
  { key: "revisao", title: "Revisão", description: "Confirme e crie sua conta." },
  { key: "sucesso", title: "Concluído", description: "Sua empresa foi criada." }
];

const schema = z
  .object({
    tradeName: z.string().min(2, "Nome fantasia é obrigatório"),
    legalName: z.string().min(2, "Razão social é obrigatória"),
    cnpj: z
      .string()
      .min(1, "CNPJ é obrigatório")
      .transform((v) => cleanAlphanumericCnpj(v))
      .refine((v) => v.length === 14, "CNPJ deve ter 14 caracteres")
      .refine((v) => isValidCnpj(v), "CNPJ inválido"),
    stateRegistration: z.string().optional().or(z.literal("")),
    phone: z.string().optional().or(z.literal("")),
    segment: z.string().optional().or(z.literal("")),
    branchCount: z.coerce.number().int().min(1).max(50).optional(),
    domainSlug: z.string().min(1, "Domínio curto é obrigatório"),

    firstName: z.string().min(2, "Primeiro nome é obrigatório"),
    lastName: z.string().min(2, "Sobrenome completo é obrigatório"),
    cpf: z
      .string()
      .optional()
      .transform((v) => (v ? digitsOnly(v) : ""))
      .refine((v) => v === "" || v.length === 11, "CPF deve ter 11 dígitos")
      .refine((v) => v === "" || isValidCpfDigits(v), "CPF inválido"),
    whatsapp: z.string().optional().or(z.literal("")),
    secondaryEmail: z.string().min(1, "E-mail secundário é obrigatório").email("Informe um e-mail válido"),
    jobTitle: z.string().optional().or(z.literal("")),

    password: z.string().min(8, "A senha deve ter no mínimo 8 caracteres"),
    confirmPassword: z.string().min(8, "A confirmação deve ter no mínimo 8 caracteres"),

    planCode: z.enum(["BASIC", "PRO"], { error: "Selecione um plano" }),

    acceptTerms: z.boolean().refine((v) => v === true, { message: "Você precisa aceitar os termos" })
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "As senhas não conferem",
    path: ["confirmPassword"]
  });

type FormValues = z.infer<typeof schema>;

type ApiOk = {
  success: true;
  data: {
    internalEmail: string;
    internalEmailDomain: string;
    domainSlug: string;
    planCode: string;
  };
};

export default function SignupEmpresaPage() {
  const router = useRouter();
  const [step, setStep] = useState<StepKey>("empresa");
  const [highestStep, setHighestStep] = useState<StepKey>("empresa");
  const [creating, setCreating] = useState(false);
  const [result, setResult] = useState<ApiOk["data"] | null>(null);

  const {
    register,
    handleSubmit,
    trigger,
    setValue,
    watch,
    formState: { errors }
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      tradeName: "",
      legalName: "",
      cnpj: "",
      stateRegistration: "",
      phone: "",
      segment: "Ótica",
      branchCount: 1,
      domainSlug: "",

      firstName: "",
      lastName: "",
      cpf: "",
      whatsapp: "",
      secondaryEmail: "",
      jobTitle: "",

      password: "",
      confirmPassword: "",
      planCode: "PRO",
      acceptTerms: false
    }
  });

  const currentIndex = useMemo(() => steps.findIndex((s) => s.key === step), [step]);
  const progress = useMemo(() => {
    const idx = Math.max(0, currentIndex);
    const max = steps.length - 2;
    if (idx >= max) return 100;
    return Math.round(((idx + 1) / (max + 1)) * 100);
  }, [currentIndex]);

  const tradeName = watch("tradeName");
  const domainSlug = watch("domainSlug");
  const firstName = watch("firstName");
  const lastName = watch("lastName");
  const planCode = watch("planCode");

  const baseDomain = String(process.env.NEXT_PUBLIC_INTERNAL_EMAIL_BASE_DOMAIN ?? "oticasaas.com")
    .trim()
    .replace(/^\.+|\.+$/g, "")
    .toLowerCase();

  const computedSlug = useMemo(() => {
    const v = domainSlug || tradeName;
    return toDomainSlug(v);
  }, [domainSlug, tradeName]);

  const internalEmailDomainPreview = useMemo(() => {
    return `${computedSlug}.${baseDomain}`;
  }, [computedSlug, baseDomain]);

  const internalEmailPreview = useMemo(() => {
    const first = toEmailLocalPart(firstName);
    const surname = toEmailLocalPart(firstSurname(lastName));
    if (!first || !surname) return "-";
    return `${first}.${surname}@${computedSlug}.com`;
  }, [firstName, lastName, computedSlug]);

  function canNavigateTo(target: StepKey) {
    if (target === "sucesso") return step === "sucesso";
    const targetIdx = steps.findIndex((s) => s.key === target);
    const highestIdx = steps.findIndex((s) => s.key === highestStep);
    return targetIdx <= highestIdx;
  }

  function goto(next: StepKey) {
    if (!canNavigateTo(next)) return;
    setStep(next);
  }

  async function nextFromEmpresa() {
    setValue("domainSlug", computedSlug, { shouldDirty: true, shouldValidate: true });

    const ok = await trigger([
      "tradeName",
      "legalName",
      "cnpj",
      "stateRegistration",
      "phone",
      "segment",
      "branchCount",
      "domainSlug"
    ]);

    if (!ok) return;
    setHighestStep((prev) => (steps.findIndex((s) => s.key === prev) < 1 ? "responsavel" : prev));
    setStep("responsavel");
  }

  async function nextFromResponsavel() {
    const ok = await trigger([
      "firstName",
      "lastName",
      "cpf",
      "whatsapp",
      "secondaryEmail",
      "jobTitle",
      "password",
      "confirmPassword"
    ]);

    if (!ok) return;
    setHighestStep((prev) => (steps.findIndex((s) => s.key === prev) < 2 ? "plano" : prev));
    setStep("plano");
  }

  async function nextFromPlano() {
    const ok = await trigger(["planCode"]);
    if (!ok) return;
    setHighestStep((prev) => (steps.findIndex((s) => s.key === prev) < 3 ? "revisao" : prev));
    setStep("revisao");
  }

  const onCreate = handleSubmit(async (values) => {
    setCreating(true);
    try {
      const res = await fetch("/api/auth/signup-v2", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          tradeName: values.tradeName,
          legalName: values.legalName,
          cnpj: values.cnpj,
          stateRegistration: values.stateRegistration || null,
          phone: values.phone || null,
          segment: values.segment || "Ótica",
          branchCount: values.branchCount ?? 1,
          domainSlug: computedSlug,

          firstName: values.firstName,
          lastName: values.lastName,
          cpf: values.cpf || null,
          secondaryEmail: values.secondaryEmail,
          whatsapp: values.whatsapp || null,
          jobTitle: values.jobTitle || null,

          password: values.password,
          planCode: values.planCode,
          acceptTerms: values.acceptTerms
        })
      });

      const json = (await res.json()) as any;
      if (!res.ok) {
        throw new Error(String(json?.message ?? "Não foi possível criar a conta"));
      }

      const data = json?.data as ApiOk["data"];
      setResult(data);
      setStep("sucesso");
      setHighestStep("sucesso");

      toast.success("Conta criada com sucesso", {
        description: "Seu ambiente foi criado e já está pronto para acesso."
      });
    } catch (err: any) {
      toast.error("Falha ao criar conta", {
        description: String(err?.message ?? "Erro")
      });
    } finally {
      setCreating(false);
    }
  });

  return (
    <div className="h-full w-full overflow-auto">
      <div className="mx-auto flex w-full max-w-5xl flex-col gap-6 px-4 py-10 sm:px-6">
        <div className="flex items-start justify-between gap-4">
          <div className="min-w-0">
            <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">Criar sua empresa</h1>
            <p className="mt-2 text-sm leading-relaxed text-muted-foreground">
              Onboarding empresarial em etapas. Seu acesso será criado com um e-mail interno corporativo.
            </p>
          </div>
          <div className="shrink-0">
            <Button asChild variant="outline">
              <Link href="/access">Já tenho conta</Link>
            </Button>
          </div>
        </div>

        <Card className="bg-white/85 backdrop-blur-sm shadow-sm">
          <CardHeader className="border-b">
            <div className="flex flex-col gap-4">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <CardTitle className="text-base">{steps[currentIndex]?.title ?? ""}</CardTitle>
                  <CardDescription>{steps[currentIndex]?.description ?? ""}</CardDescription>
                </div>
                <div className="flex items-center gap-2">
                  <Badge variant="secondary" className="bg-orange-500/10 text-orange-700 dark:text-orange-200 ring-1 ring-orange-400/30">
                    <ShieldCheck className="h-3.5 w-3.5" />
                    Cadastro seguro
                  </Badge>
                </div>
              </div>

              <Progress value={progress} className="h-1.5 bg-muted/70" />

              <div className="flex flex-wrap gap-2">
                {steps
                  .filter((s) => s.key !== "sucesso")
                  .map((s) => {
                    const active = s.key === step;
                    const enabled = canNavigateTo(s.key);
                    const Icon = s.key === "empresa" ? Building2 : s.key === "responsavel" ? User : s.key === "plano" ? Wallet : ShieldCheck;

                    return (
                      <button
                        key={s.key}
                        type="button"
                        disabled={!enabled}
                        onClick={() => goto(s.key)}
                        className={cn(
                          "inline-flex items-center gap-2 rounded-full border px-3 py-1.5 text-xs font-semibold transition-all",
                          enabled ? "hover:bg-muted/60" : "opacity-40 cursor-not-allowed",
                          active ? "border-orange-500/30 bg-orange-500/10 text-orange-900" : "bg-white"
                        )}
                      >
                        <Icon className="h-3.5 w-3.5" />
                        {s.title}
                      </button>
                    );
                  })}
              </div>
            </div>
          </CardHeader>

          <CardContent>
            {step === "empresa" ? (
              <div className="grid gap-6 lg:grid-cols-12">
                <div className="space-y-4 lg:col-span-7">
                  <div>
                    <p className="text-xs font-medium text-muted-foreground mb-1">Nome fantasia</p>
                    <Input placeholder="Ex.: Ótica Renata" {...register("tradeName")} />
                    {errors.tradeName?.message ? (
                      <p className="mt-1 text-xs text-rose-600">{String(errors.tradeName.message)}</p>
                    ) : null}
                  </div>

                  <div>
                    <p className="text-xs font-medium text-muted-foreground mb-1">Razão social</p>
                    <Input placeholder="Ex.: Ótica Renata LTDA" {...register("legalName")} />
                    {errors.legalName?.message ? (
                      <p className="mt-1 text-xs text-rose-600">{String(errors.legalName.message)}</p>
                    ) : null}
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">CNPJ (matriz)</p>
                      <Input placeholder="00.000.000/0001-00" inputMode="numeric" {...register("cnpj")} />
                      {errors.cnpj?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.cnpj.message)}</p>
                      ) : null}
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Inscrição estadual (opcional)</p>
                      <Input placeholder="" {...register("stateRegistration")} />
                    </div>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Telefone comercial</p>
                      <Input placeholder="(11) 99999-9999" {...register("phone")} />
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Quantidade de filiais</p>
                      <Input type="number" min={1} max={50} {...register("branchCount")} />
                      {errors.branchCount?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.branchCount.message)}</p>
                      ) : null}
                    </div>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Segmento</p>
                      <Input placeholder="Ótica" {...register("segment")} />
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Nome curto (domínio)</p>
                      <Input
                        placeholder="Ex.: otica-renata"
                        {...register("domainSlug")}
                        onBlur={(e) => {
                          const v = toDomainSlug(e.target.value || tradeName);
                          setValue("domainSlug", v, { shouldValidate: true, shouldDirty: true });
                        }}
                      />
                      {errors.domainSlug?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.domainSlug.message)}</p>
                      ) : (
                        <p className="mt-1 text-xs text-muted-foreground">Usado para gerar seu domínio interno corporativo.</p>
                      )}
                    </div>
                  </div>
                </div>

                <div className="lg:col-span-5">
                  <div className="rounded-2xl border bg-white p-5 shadow-sm">
                    <p className="text-xs font-semibold tracking-wide text-muted-foreground">PREVIEW</p>

                    <div className="mt-4 space-y-4">
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Domínio da empresa</p>
                        <p className="mt-1 font-semibold tabular-nums">{internalEmailDomainPreview}</p>
                      </div>

                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">E-mail do administrador</p>
                        <p className="mt-1 font-semibold break-all">{internalEmailPreview}</p>
                        <p className="mt-1 text-xs text-muted-foreground">Este será seu e-mail de acesso ao sistema.</p>
                      </div>

                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Observação</p>
                        <p className="mt-1 text-xs text-muted-foreground">
                          Você pode ajustar informações fiscais e endereço depois. O domínio é único e identifica sua empresa no sistema.
                        </p>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            ) : null}

            {step === "responsavel" ? (
              <div className="grid gap-6 lg:grid-cols-12">
                <div className="space-y-4 lg:col-span-7">
                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Primeiro nome</p>
                      <Input placeholder="Henrique" {...register("firstName")} />
                      {errors.firstName?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.firstName.message)}</p>
                      ) : null}
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Sobrenome completo</p>
                      <Input placeholder="Buzeto Vieira" {...register("lastName")} />
                      {errors.lastName?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.lastName.message)}</p>
                      ) : null}
                    </div>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">CPF (opcional)</p>
                      <Input placeholder="000.000.000-00" inputMode="numeric" {...register("cpf")} />
                      {errors.cpf?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.cpf.message)}</p>
                      ) : null}
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Telefone / WhatsApp</p>
                      <Input placeholder="(11) 99999-9999" {...register("whatsapp")} />
                    </div>
                  </div>

                  <div>
                    <p className="text-xs font-medium text-muted-foreground mb-1">E-mail secundário (recuperação/contato)</p>
                    <Input type="email" placeholder="henrique@gmail.com" {...register("secondaryEmail")} />
                    {errors.secondaryEmail?.message ? (
                      <p className="mt-1 text-xs text-rose-600">{String(errors.secondaryEmail.message)}</p>
                    ) : (
                      <p className="mt-1 text-xs text-muted-foreground">
                        Usado para confirmação, recuperação de senha e comunicação comercial. Pode ser o mesmo em outras empresas.
                      </p>
                    )}
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Cargo/Função</p>
                      <Input placeholder="Diretor(a)" {...register("jobTitle")} />
                    </div>
                    <div>
                      <p className="text-xs font-medium text-muted-foreground mb-1">Senha</p>
                      <Input type="password" placeholder="********" {...register("password")} />
                      {errors.password?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.password.message)}</p>
                      ) : null}
                    </div>
                  </div>

                  <div className="grid gap-4 sm:grid-cols-2">
                    <div className="sm:col-span-1">
                      <p className="text-xs font-medium text-muted-foreground mb-1">Confirmar senha</p>
                      <Input type="password" placeholder="********" {...register("confirmPassword")} />
                      {errors.confirmPassword?.message ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.confirmPassword.message)}</p>
                      ) : null}
                    </div>
                  </div>
                </div>

                <div className="lg:col-span-5">
                  <div className="rounded-2xl border bg-white p-5 shadow-sm">
                    <p className="text-xs font-semibold tracking-wide text-muted-foreground">PREVIEW</p>
                    <div className="mt-4 space-y-3">
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">E-mail interno (login)</p>
                        <p className="mt-1 font-semibold break-all">{internalEmailPreview}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">E-mail secundário</p>
                        <p className="mt-1 font-semibold break-all">{watch("secondaryEmail") || "-"}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Segurança</p>
                        <p className="mt-1 text-xs text-muted-foreground">
                          Nunca enviamos sua senha por e-mail. Proteja suas credenciais e ative MFA quando disponível.
                        </p>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            ) : null}

            {step === "plano" ? (
              <div className="space-y-4">
                <div className="grid gap-4 md:grid-cols-3">
                  {planOptions.map((p) => {
                    const selected = planCode === p.code;
                    const Icon = p.icon;
                    return (
                      <button
                        key={p.code}
                        type="button"
                        onClick={() => setValue("planCode", p.code, { shouldValidate: true, shouldDirty: true })}
                        className={cn(
                          "text-left rounded-2xl border bg-white shadow-sm transition-all hover:shadow-md focus:outline-none focus-visible:ring-2 focus-visible:ring-orange-400/40",
                          selected ? "border-orange-500/30 ring-2 ring-orange-400/20" : "border-border"
                        )}
                      >
                        <div className={cn("h-2 w-full bg-gradient-to-r", p.accent)} />
                        <div className="p-5">
                          <div className="flex items-start justify-between gap-3">
                            <div>
                              <div className="flex items-center gap-2">
                                <Icon className="h-4 w-4 text-foreground/80" />
                                <p className="text-sm font-semibold">{p.name}</p>
                                {p.code === "PRO" ? (
                                  <Badge className="bg-orange-600 text-white">Recomendado</Badge>
                                ) : null}
                              </div>
                              <p className="mt-2 text-xl font-semibold tracking-tight">{p.price}</p>
                            </div>
                            <div className={cn(
                              "mt-1 flex h-5 w-5 items-center justify-center rounded-full border",
                              selected ? "border-orange-500 bg-orange-500 text-white" : "border-muted-foreground/30"
                            )}>
                              {selected ? <CheckCircle2 className="h-4 w-4" /> : null}
                            </div>
                          </div>

                          <div className="mt-4 space-y-2">
                            {p.perks.map((perk) => (
                              <div key={perk} className="flex items-center gap-2 text-sm text-muted-foreground">
                                <span className="h-1.5 w-1.5 rounded-full bg-orange-500/70" />
                                <span>{perk}</span>
                              </div>
                            ))}
                          </div>

                          <div className="mt-5">
                            <Button
                              type="button"
                              className={cn(
                                "w-full",
                                selected ? "bg-orange-600 hover:bg-orange-700" : "bg-muted text-foreground hover:bg-muted/80"
                              )}
                            >
                              {selected ? "Selecionado" : "Selecionar"}
                            </Button>
                          </div>
                        </div>
                      </button>
                    );
                  })}
                </div>

                {errors.planCode?.message ? (
                  <p className="text-xs text-rose-600">{String(errors.planCode.message)}</p>
                ) : null}

                <p className="text-xs text-muted-foreground">
                  Você poderá solicitar troca de plano futuramente conforme contrato, disponibilidade e regras comerciais.
                </p>
              </div>
            ) : null}

            {step === "revisao" ? (
              <div className="grid gap-6 lg:grid-cols-12">
                <div className="lg:col-span-7 space-y-4">
                  <div className="rounded-2xl border bg-white p-5 shadow-sm">
                    <p className="text-sm font-semibold">Resumo</p>
                    <div className="mt-4 grid gap-3 sm:grid-cols-2">
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Empresa</p>
                        <p className="mt-1 font-semibold">{tradeName || "-"}</p>
                        <p className="mt-1 text-xs text-muted-foreground">{watch("legalName") || "-"}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">CNPJ</p>
                        <p className="mt-1 font-semibold tabular-nums">{watch("cnpj") || "-"}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Responsável</p>
                        <p className="mt-1 font-semibold">{`${firstName} ${lastName}`.trim() || "-"}</p>
                        <p className="mt-1 text-xs text-muted-foreground">{watch("jobTitle") || ""}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">E-mail secundário</p>
                        <p className="mt-1 font-semibold break-all">{watch("secondaryEmail") || "-"}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3 sm:col-span-2">
                        <p className="text-xs text-muted-foreground">E-mail interno criado</p>
                        <p className="mt-1 font-semibold break-all">{internalEmailPreview}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Plano</p>
                        <p className="mt-1 font-semibold">{planCode}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Domínio</p>
                        <p className="mt-1 font-semibold break-all">{internalEmailDomainPreview}</p>
                      </div>
                    </div>

                    <div className="mt-5 flex items-start gap-3 rounded-xl border bg-white p-4">
                      <input
                        type="checkbox"
                        className="mt-0.5 h-4 w-4 rounded border-border"
                        {...register("acceptTerms")}
                      />
                      <div className="min-w-0">
                        <p className="text-sm font-medium">Aceite dos termos</p>
                        <p className="mt-1 text-xs text-muted-foreground">
                          Ao criar sua conta você concorda com nossos termos de uso e política de privacidade.
                        </p>
                        {errors.acceptTerms?.message ? (
                          <p className="mt-1 text-xs text-rose-600">{String(errors.acceptTerms.message)}</p>
                        ) : null}
                      </div>
                    </div>
                  </div>
                </div>

                <div className="lg:col-span-5">
                  <div className="rounded-2xl border bg-white p-5 shadow-sm">
                    <div className="flex items-center gap-2">
                      <Mail className="h-4 w-4 text-orange-600" />
                      <p className="text-sm font-semibold">Próximos passos</p>
                    </div>
                    <div className="mt-3 space-y-2 text-sm text-muted-foreground">
                      <p>
                        1) Você receberá um e-mail no endereço secundário com orientações para confirmação e segurança.
                      </p>
                      <p>2) Após criar, você já poderá acessar e continuar o onboarding empresarial no sistema.</p>
                      <p>3) Não enviamos senha por e-mail.</p>
                    </div>
                  </div>
                </div>
              </div>
            ) : null}

            {step === "sucesso" ? (
              <div className="grid gap-6 lg:grid-cols-12">
                <div className="lg:col-span-7">
                  <div className="rounded-2xl border bg-white p-6 shadow-sm">
                    <div className="flex items-start gap-3">
                      <div className="grid h-10 w-10 place-items-center rounded-xl bg-emerald-600 text-white">
                        <CheckCircle2 className="h-5 w-5" />
                      </div>
                      <div className="min-w-0">
                        <p className="text-lg font-semibold">Conta criada com sucesso</p>
                        <p className="mt-1 text-sm text-muted-foreground">
                          Sua empresa já está pronta. Você pode entrar no sistema agora.
                        </p>
                      </div>
                    </div>

                    <div className="mt-6 grid gap-3 sm:grid-cols-2">
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">E-mail interno (login)</p>
                        <p className="mt-1 font-semibold break-all">{result?.internalEmail || internalEmailPreview}</p>
                      </div>
                      <div className="rounded-xl border bg-muted/20 p-3">
                        <p className="text-xs text-muted-foreground">Plano</p>
                        <p className="mt-1 font-semibold">{result?.planCode || planCode}</p>
                      </div>
                    </div>

                    <div className="mt-6 flex flex-col gap-2 sm:flex-row">
                      <Button
                        onClick={() => router.replace("/dashboard")}
                        className="bg-orange-600 hover:bg-orange-700"
                      >
                        Ir para o sistema
                      </Button>
                      <Button variant="outline" onClick={() => router.replace("/onboarding/empresa")}
                      >
                        Completar cadastro da empresa
                      </Button>
                    </div>
                  </div>
                </div>

                <div className="lg:col-span-5">
                  <div className="rounded-2xl border bg-white p-5 shadow-sm">
                    <p className="text-sm font-semibold">Dicas rápidas</p>
                    <div className="mt-3 space-y-2 text-sm text-muted-foreground">
                      <p>
                        Guarde seu e-mail interno: ele é o login padrão do sistema.
                      </p>
                      <p>
                        Seu e-mail secundário continuará sendo o canal oficial de recuperação e comunicação.
                      </p>
                    </div>
                  </div>
                </div>
              </div>
            ) : null}
          </CardContent>

          <CardFooter className="justify-between">
            <div className="text-xs text-muted-foreground">
              {step !== "sucesso" ? (
                <span>
                  {creating ? "Criando sua empresa… Configurando ambiente… Quase pronto…" : ""}
                </span>
              ) : (
                <span />
              )}
            </div>

            {step !== "sucesso" ? (
              <div className="flex gap-2">
                {step !== "empresa" ? (
                  <Button
                    type="button"
                    variant="outline"
                    onClick={() => {
                      if (step === "responsavel") setStep("empresa");
                      else if (step === "plano") setStep("responsavel");
                      else if (step === "revisao") setStep("plano");
                    }}
                    disabled={creating}
                  >
                    Voltar
                  </Button>
                ) : null}

                {step === "empresa" ? (
                  <Button type="button" onClick={nextFromEmpresa} className="bg-orange-600 hover:bg-orange-700" disabled={creating}>
                    Continuar
                  </Button>
                ) : null}

                {step === "responsavel" ? (
                  <Button type="button" onClick={nextFromResponsavel} className="bg-orange-600 hover:bg-orange-700" disabled={creating}>
                    Continuar
                  </Button>
                ) : null}

                {step === "plano" ? (
                  <Button type="button" onClick={nextFromPlano} className="bg-orange-600 hover:bg-orange-700" disabled={creating}>
                    Continuar
                  </Button>
                ) : null}

                {step === "revisao" ? (
                  <Button type="button" onClick={onCreate} className="bg-orange-600 hover:bg-orange-700" disabled={creating}>
                    {creating ? "Criando…" : "Criar conta"}
                  </Button>
                ) : null}
              </div>
            ) : null}
          </CardFooter>
        </Card>

        <div className="text-center text-xs text-muted-foreground">
          <span className="inline-flex items-center gap-1">
            <ShieldCheck className="h-3.5 w-3.5" />
            Não enviamos senha por e-mail. Validações são aplicadas no backend.
          </span>
        </div>
      </div>
    </div>
  );
}
