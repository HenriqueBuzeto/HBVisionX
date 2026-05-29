"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { AnimatePresence, motion } from "framer-motion";
import Image from "next/image";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Controller, useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  Building2,
  CheckCircle2,
  Crown,
  Eye,
  EyeOff,
  Hash,
  Loader2,
  Lock,
  Mail,
  Phone,
  ShieldCheck,
  Sparkles,
  User
} from "lucide-react";

import { cn } from "@/utils/cn";
import { Button } from "@/components/ui/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { AuthField } from "@/components/auth/AuthField";
import { AuthInput } from "@/components/auth/AuthInput";
import { login as loginWithSession } from "@/services/authService";
import { toast } from "sonner";

type AuthMode = "login" | "signup";

type AuthSplitCardProps = {
  mode: AuthMode;
  onModeChange: (mode: AuthMode) => void;
  hideSignupLink?: boolean;
};

const loginSchema = z.object({
  email: z
    .string()
    .min(1, "E-mail é obrigatório")
    .email("Informe um e-mail válido"),
  password: z.string().min(1, "Senha é obrigatória"),
  rememberMe: z.boolean().optional()
});

type LoginFormValues = z.infer<typeof loginSchema>;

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

function isValidCnpjDigits(cnpjDigits: string) {
  if (!cnpjDigits) return false;
  if (cnpjDigits.length !== 14) return false;
  if (!/^\d+$/.test(cnpjDigits)) return false;
  if (allSameChar(cnpjDigits)) return false;

  const numbers = cnpjDigits.split("").map((c) => Number(c));

  const calcDigit = (weights: number[]) => {
    let sum = 0;
    for (let i = 0; i < weights.length; i++) {
      sum += numbers[i] * weights[i];
    }
    const mod = sum % 11;
    return mod < 2 ? 0 : 11 - mod;
  };

  const d1 = calcDigit([5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  if (numbers[12] !== d1) return false;

  const d2 = calcDigit([6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
  return numbers[13] === d2;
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

const signupSchema = z
  .object({
    tradeName: z.string().min(2, "Nome fantasia é obrigatório"),
    legalName: z.string().min(2, "Razão social é obrigatória"),
    cnpj: z
      .string()
      .min(1, "CNPJ é obrigatório")
      .transform((v) => digitsOnly(v))
      .refine((v) => v.length === 14, "CNPJ deve ter 14 dígitos")
      .refine((v) => isValidCnpjDigits(v), "CNPJ inválido"),
    stateRegistration: z.string().optional().or(z.literal("")),
    phone: z
      .string()
      .optional()
      .or(z.literal(""))
      .transform((v) => (v ? digitsOnly(v) : ""))
      .refine((v) => v === "" || (v.length >= 10 && v.length <= 11), "Telefone inválido"),
    
    domainSlug: z.string().min(1, "Domínio curto é obrigatório"),

    firstName: z.string().min(2, "Primeiro nome é obrigatório"),
    lastName: z.string().min(2, "Sobrenome completo é obrigatório"),
    cpf: z
      .string()
      .optional()
      .transform((v) => (v ? digitsOnly(v) : ""))
      .refine((v) => v === "" || v.length === 11, "CPF deve ter 11 dígitos")
      .refine((v) => v === "" || isValidCpfDigits(v), "CPF inválido"),
    whatsapp: z
      .string()
      .optional()
      .or(z.literal(""))
      .transform((v) => (v ? digitsOnly(v) : ""))
      .refine((v) => v === "" || (v.length >= 10 && v.length <= 11), "WhatsApp inválido"),
    secondaryEmail: z.string().min(1, "E-mail secundário é obrigatório").email("Informe um e-mail válido"),
    jobTitle: z.enum(["Diretor(a)", "Administrativo", "Vendedor", "Gerente", "Financeiro"]).optional().or(z.literal("")),

    password: z.string().min(8, "A senha deve ter no mínimo 8 caracteres"),
    confirmPassword: z.string().min(8, "A confirmação deve ter no mínimo 8 caracteres"),

    planCode: z.enum(["START", "PRO", "PLUS"], { required_error: "Selecione um plano" }),

    acceptTerms: z.boolean().refine((v) => v === true, { message: "Você precisa aceitar os termos" })
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: "As senhas não conferem",
    path: ["confirmPassword"]
  });

type SignupFormValues = z.infer<typeof signupSchema>;

const jobTitleOptions = [
  "Diretor(a)",
  "Administrativo",
  "Vendedor",
  "Gerente",
  "Financeiro"
] as const;

function maskCpf(value: string) {
  const v = digitsOnly(value).slice(0, 11);
  const p1 = v.slice(0, 3);
  const p2 = v.slice(3, 6);
  const p3 = v.slice(6, 9);
  const p4 = v.slice(9, 11);
  if (v.length <= 3) return p1;
  if (v.length <= 6) return `${p1}.${p2}`;
  if (v.length <= 9) return `${p1}.${p2}.${p3}`;
  return `${p1}.${p2}.${p3}-${p4}`;
}

function maskCnpj(value: string) {
  const v = digitsOnly(value).slice(0, 14);
  const p1 = v.slice(0, 2);
  const p2 = v.slice(2, 5);
  const p3 = v.slice(5, 8);
  const p4 = v.slice(8, 12);
  const p5 = v.slice(12, 14);
  if (v.length <= 2) return p1;
  if (v.length <= 5) return `${p1}.${p2}`;
  if (v.length <= 8) return `${p1}.${p2}.${p3}`;
  if (v.length <= 12) return `${p1}.${p2}.${p3}/${p4}`;
  return `${p1}.${p2}.${p3}/${p4}-${p5}`;
}

function maskPhoneBr(value: string) {
  const v = digitsOnly(value).slice(0, 11);
  const ddd = v.slice(0, 2);
  const rest = v.slice(2);
  if (!ddd) return "";
  if (v.length <= 2) return `(${ddd}`;
  if (v.length <= 6) return `(${ddd}) ${rest}`;
  if (v.length <= 10) {
    const p1 = rest.slice(0, 4);
    const p2 = rest.slice(4, 8);
    return `(${ddd}) ${p1}${p2 ? `-${p2}` : ""}`;
  }
  const p1 = rest.slice(0, 5);
  const p2 = rest.slice(5, 9);
  return `(${ddd}) ${p1}${p2 ? `-${p2}` : ""}`;
}

function HeroPanel({
  mode,
  onToggle
}: {
  mode: AuthMode;
  onToggle: () => void;
}) {
  const isLogin = mode === "login";

  return (
    <div className="relative h-full w-full overflow-hidden bg-neutral-950">
      <div className="absolute inset-0">
        <Image
          src={isLogin ? "/auth/login.jpg" : "/auth/cadastro.jpg"}
          alt=""
          fill
          priority
          className="object-cover"
        />
      </div>
    </div>
  );
}

function PasswordStrength({ password }: { password: string }) {
  const strength = useMemo(() => {
    const s = String(password ?? "");
    let score = 0;
    if (s.length >= 8) score += 1;
    if (s.length >= 12) score += 1;
    if (/[a-z]/.test(s) && /[A-Z]/.test(s)) score += 1;
    if (/[0-9]/.test(s)) score += 1;
    if (/[^A-Za-z0-9]/.test(s)) score += 1;

    const label =
      score <= 1 ? "Fraca" : score === 2 ? "Média" : score === 3 ? "Boa" : score === 4 ? "Forte" : "Muito forte";
    const pct = score === 0 ? 10 : score === 1 ? 25 : score === 2 ? 45 : score === 3 ? 65 : score === 4 ? 85 : 100;
    const barClass =
      score <= 1
        ? "from-rose-500 to-rose-400"
        : score === 2
          ? "from-amber-500 to-amber-400"
          : score === 3
            ? "from-primary to-orange-400"
            : score === 4
              ? "from-primary to-orange-500"
              : "from-emerald-500 to-lime-400";

    return { label, pct, barClass };
  }, [password]);

  return (
    <div className="-mt-1.5">
      <div className="flex items-center justify-between">
        <p className="text-[11px] font-medium text-muted-foreground">Força da senha</p>
        <p className="text-[11px] font-semibold text-foreground/70">{strength.label}</p>
      </div>
      <div className="mt-2 h-2 w-full overflow-hidden rounded-full bg-muted/60 shadow-[inset_0_1px_2px_rgba(15,23,42,0.12)]">
        <motion.div
          className={cn(
            "h-full rounded-full bg-gradient-to-r",
            strength.barClass,
            "shadow-[0_6px_18px_rgba(234,88,12,0.25)]"
          )}
          initial={false}
          animate={{ width: `${strength.pct}%` }}
          transition={{ duration: 0.35, ease: [0.22, 1, 0.36, 1] }}
        />
      </div>
    </div>
  );
}

function LoginForm({
  onToggle,
  hideSignupLink
}: {
  onToggle: () => void;
  hideSignupLink?: boolean;
}) {
  const router = useRouter();
  const [showPassword, setShowPassword] = useState(false);

  const {
    register,
    handleSubmit,
    setError,
    setValue,
    getValues,
    formState: { errors, isSubmitting }
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: {
      email: "",
      password: "",
      rememberMe: true
    }
  });

  const syncAutofill = useCallback(() => {
    const emailEl = document.querySelector<HTMLInputElement>('input[name="email"]');
    const passEl = document.querySelector<HTMLInputElement>('input[name="password"]');

    const current = getValues();

    const email = emailEl?.value ?? "";
    const password = passEl?.value ?? "";

    if (email && email !== current.email) {
      setValue("email", email, { shouldValidate: true, shouldDirty: true });
    }

    if (password && password !== current.password) {
      setValue("password", password, { shouldValidate: true, shouldDirty: true });
    }
  }, [getValues, setValue]);

  useEffect(() => {
    const t = window.setTimeout(syncAutofill, 0);
    return () => window.clearTimeout(t);
  }, [syncAutofill]);

  const onSubmit = async (values: LoginFormValues) => {
    const email = values.email.trim().toLowerCase();
    const password = values.password;

    try {
      await loginWithSession({ email, password, rememberMe: Boolean(values.rememberMe) });
      router.push("/dashboard");
    } catch (err: any) {
      const msg = String(err?.message ?? "Credenciais inválidas");
      setError("email", { type: "manual", message: msg });
      setError("password", { type: "manual", message: msg });
    }
  };

  return (
    <div className="flex h-full w-full flex-col justify-center">
      <div className="space-y-5">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">Acesse sua conta</h1>
          <p className="mt-2 text-sm leading-relaxed text-muted-foreground">Entre para continuar sua operação.</p>
        </div>
      </div>

      <div className="mt-6 h-px w-full bg-gradient-to-r from-transparent via-border to-transparent" />

      <form
        onSubmit={(e) => {
          syncAutofill();
          return handleSubmit(onSubmit)(e);
        }}
        className="mt-6 space-y-4"
      >
        <AuthField label="E-mail" error={errors.email}>
          <AuthInput
            type="email"
            autoComplete="email"
            placeholder="voce@empresa.com"
            leftIcon={<Mail className="h-4 w-4" />}
            {...register("email")}
          />
        </AuthField>

        <AuthField label="Senha" error={errors.password}>
          <AuthInput
            type={showPassword ? "text" : "password"}
            autoComplete="current-password"
            placeholder="Sua senha"
            leftIcon={<Lock className="h-4 w-4" />}
            rightSlot={
              <button
                type="button"
                onClick={() => setShowPassword((v) => !v)}
                className="grid h-9 w-9 place-items-center rounded-lg text-muted-foreground transition-colors hover:bg-foreground/5 hover:text-foreground"
                aria-label={showPassword ? "Ocultar senha" : "Mostrar senha"}
              >
                {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
              </button>
            }
            {...register("password")}
          />
        </AuthField>

        <div className="flex items-center justify-between gap-3 pt-1">
          <label className="flex items-center gap-2 text-sm text-muted-foreground">
            <input
              type="checkbox"
              className="h-4 w-4 rounded border-input text-primary transition-shadow focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/20"
              {...register("rememberMe")}
            />
            Lembrar-me
          </label>

          <Link
            href="/forgot-password"
            className="text-sm font-medium text-primary transition-colors hover:text-primary/90 hover:underline underline-offset-4"
          >
            Esqueci minha senha
          </Link>
        </div>

        <motion.div whileHover={{ y: -1 }} whileTap={{ scale: 0.99 }} transition={{ duration: 0.18 }}>
          <Button
            type="submit"
            size="lg"
            className="mt-2 h-11 w-full !bg-[#f97316] !text-white shadow-[0_14px_34px_rgba(234,88,12,0.22)] transition-all duration-150 hover:-translate-y-px hover:!bg-[#ea580c] hover:shadow-[0_18px_44px_rgba(234,88,12,0.28)] focus-visible:ring-2 focus-visible:ring-[#fb923c]/40 active:translate-y-0 active:scale-[0.99]"
            disabled={isSubmitting}
          >
            {isSubmitting ? (
              <span className="inline-flex items-center justify-center gap-2">
                <Loader2 className="h-4 w-4 animate-spin" />
                Entrando...
              </span>
            ) : (
              "Entrar"
            )}
          </Button>
        </motion.div>

        {!hideSignupLink && (
          <div className="pt-1 text-center text-sm text-muted-foreground">
            <span>Não tem conta?</span>{" "}
            <button
              type="button"
              onClick={onToggle}
              className="font-semibold text-primary transition-colors hover:text-primary/90 hover:underline underline-offset-4"
            >
              Criar conta
            </button>
          </div>
        )}
      </form>
    </div>
  );
}

function SignupForm({
  onToggle
}: {
  onToggle: () => void;
}) {
  const router = useRouter();
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [step, setStep] = useState<0 | 1 | 2 | 3>(0);

  const {
    register,
    handleSubmit,
    getValues,
    control,
    trigger,
    watch,
    setValue,
    formState: { errors, isSubmitting }
  } = useForm<SignupFormValues>({
    resolver: zodResolver(signupSchema),
    mode: "onChange",
    reValidateMode: "onChange",
    defaultValues: {
      tradeName: "",
      legalName: "",
      cnpj: "",
      stateRegistration: "",
      phone: "",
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

  const pwd = watch("password");

  const tradeName = watch("tradeName");
  const domainSlug = watch("domainSlug");
  const firstName = watch("firstName");
  const lastName = watch("lastName");
  const planCode = watch("planCode");

  const baseDomain = String(process.env.NEXT_PUBLIC_INTERNAL_EMAIL_BASE_DOMAIN ?? "seusistema.com")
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
    return `${first}.${surname}@${internalEmailDomainPreview}`;
  }, [firstName, lastName, internalEmailDomainPreview]);

  const stepMeta = useMemo(
    () =>
      [
        { title: "Responsável", subtitle: "Dados do administrador e credenciais." },
        { title: "Empresa", subtitle: "Informações da empresa e domínio interno." },
        { title: "Plano", subtitle: "Escolha o plano ideal." },
        { title: "Revisão", subtitle: "Confirme e crie sua conta." }
      ] as const,
    []
  );

  const progressValue = useMemo(() => {
    const current = Number(step);
    return Math.round(((current + 1) / 4) * 100);
  }, [step]);

  const stepperItems = useMemo(() => ["1", "2", "3", "4"], []);

  const syncAutofill = useCallback(() => {
    const fields: Array<[keyof SignupFormValues, string]> = [
      ["firstName", 'input[name="firstName"]'],
      ["lastName", 'input[name="lastName"]'],
      ["cpf", 'input[name="cpf"]'],
      ["whatsapp", 'input[name="whatsapp"]'],
      ["secondaryEmail", 'input[name="secondaryEmail"]'],
      ["password", 'input[name="password"]'],
      ["confirmPassword", 'input[name="confirmPassword"]'],
      ["tradeName", 'input[name="tradeName"]'],
      ["legalName", 'input[name="legalName"]'],
      ["cnpj", 'input[name="cnpj"]'],
      ["stateRegistration", 'input[name="stateRegistration"]'],
      ["phone", 'input[name="phone"]'],
      ["domainSlug", 'input[name="domainSlug"]']
    ];

    const current = getValues();

    for (const [key, selector] of fields) {
      const el = document.querySelector<HTMLInputElement>(selector);
      const raw = el?.value ?? "";
      if (raw && raw !== String((current as any)[key] ?? "")) {
        setValue(key as any, raw as any, { shouldValidate: true, shouldDirty: true });
      }
    }
  }, [getValues, setValue]);

  useEffect(() => {
    const t = window.setTimeout(syncAutofill, 0);
    return () => window.clearTimeout(t);
  }, [syncAutofill]);

  const goNext = useCallback(async () => {
    syncAutofill();
    if (step === 0) {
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
      setStep(1);
      return;
    }

    if (step === 1) {
      setValue("domainSlug", computedSlug, { shouldDirty: true, shouldValidate: true });
      const ok = await trigger([
        "tradeName",
        "legalName",
        "cnpj",
        "stateRegistration",
        "phone",
        "domainSlug"
      ]);
      if (!ok) return;
      setStep(2);
      return;
    }

    if (step === 2) {
      const ok = await trigger(["planCode"]);
      if (!ok) return;
      setStep(3);
    }
  }, [computedSlug, setValue, step, syncAutofill, trigger]);

  const goBack = useCallback(() => {
    setStep((s) => (s > 0 ? ((s - 1) as 0 | 1 | 2 | 3) : s));
  }, []);

  const onSubmit = async (values: SignupFormValues) => {
    try {
      setValue("domainSlug", computedSlug, { shouldDirty: true, shouldValidate: true });

      const res = await fetch("/api/auth/signup-v2", {
        method: "POST",
        headers: {
          "Content-Type": "application/json"
        },
        body: JSON.stringify({
          tradeName: values.tradeName,
          legalName: values.legalName,
          password: values.password,
          phone: values.phone || null,
          cnpj: values.cnpj,
          stateRegistration: values.stateRegistration || null,
          domainSlug: computedSlug,

          firstName: values.firstName,
          lastName: values.lastName,
          cpf: values.cpf || null,
          secondaryEmail: values.secondaryEmail,
          whatsapp: values.whatsapp || null,
          jobTitle: values.jobTitle || null,

          planCode: values.planCode,
          acceptTerms: values.acceptTerms
        })
      });

      const payload = await res.json().catch(() => null);

      if (!res.ok) {
        toast.error(String(payload?.message ?? "Não foi possível criar a conta."));
        return;
      }

      router.replace("/dashboard");
    } catch (err: any) {
      toast.error(String(err?.message ?? "Não foi possível criar a conta."));
    }
  };

  return (
    <div className="flex h-full w-full flex-col justify-center">
      <div className="space-y-5">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight text-foreground">Criar conta</h1>
          <p className="mt-2 text-sm text-muted-foreground">
            {stepMeta[step].subtitle}
          </p>
        </div>
      </div>

      <div className="mt-6 h-px w-full bg-gradient-to-r from-transparent via-border to-transparent" />

      <form
        onSubmit={(e) => {
          syncAutofill();
          return handleSubmit(onSubmit)(e);
        }}
        className="mt-6 space-y-3"
      >
        <div className="flex items-center justify-between gap-3">
          <p className="text-sm font-semibold text-foreground/80">{stepMeta[step].title}</p>
          <p className="text-xs font-medium text-muted-foreground">{progressValue}%</p>
        </div>

        <div className="rounded-2xl border border-border/70 bg-white p-3 shadow-sm">
          <div className="relative rounded-2xl bg-muted/40 p-1">
            <motion.div
              className="absolute inset-y-1 left-1 w-[calc(25%-0.25rem)] rounded-xl bg-orange-100 shadow-[0_14px_34px_rgba(234,88,12,0.16)]"
              initial={false}
              animate={{ x: `${step * 100}%` }}
              transition={{ type: "spring", stiffness: 420, damping: 34 }}
            />

            <div className="relative grid grid-cols-4 gap-1">
              {["Responsável", "Empresa", "Plano", "Revisão"].map((label, idx) => {
                const active = idx === step;
                const done = idx < step;
                return (
                  <div
                    key={label}
                    className={cn(
                      "flex flex-col items-center justify-center rounded-xl px-2 py-2 text-center",
                      "select-none"
                    )}
                  >
                    <div
                      className={cn(
                        "grid size-7 place-items-center rounded-full text-[11px] font-semibold",
                        active
                          ? "bg-orange-100 text-orange-950 shadow-[0_10px_26px_rgba(234,88,12,0.18)]"
                          : done
                            ? "bg-primary/15 text-primary"
                            : "bg-white/70 text-muted-foreground"
                      )}
                    >
                      {done ? <CheckCircle2 className="size-4" /> : idx + 1}
                    </div>
                    <p className={cn("mt-1 text-[11px] font-medium", active ? "text-orange-950" : "text-foreground/70")}>{label}</p>
                  </div>
                );
              })}
            </div>
          </div>
        </div>

        <AnimatePresence mode="wait" initial={false}>
          <motion.div
            key={step}
            initial={{ opacity: 0, y: 10 }}
            animate={{ opacity: 1, y: 0 }}
            exit={{ opacity: 0, y: -10 }}
            transition={{ duration: 0.18, ease: [0.22, 1, 0.36, 1] }}
            className="space-y-3"
          >
            {step === 0 ? (
              <>
            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="Primeiro nome" error={errors.firstName as any} compact>
                <AuthInput
                  autoComplete="given-name"
                  placeholder="Ex.: Henrique"
                  leftIcon={<User className="h-4 w-4" />}
                  {...register("firstName")}
                />
              </AuthField>

              <AuthField label="Sobrenome completo" error={errors.lastName as any} compact>
                <AuthInput
                  autoComplete="family-name"
                  placeholder="Ex.: Santos"
                  leftIcon={<User className="h-4 w-4" />}
                  {...register("lastName")}
                />
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="CPF" description="Opcional" error={errors.cpf as any} compact>
                <Controller
                  control={control}
                  name="cpf"
                  render={({ field }) => (
                    <AuthInput
                      {...field}
                      value={field.value ?? ""}
                      autoComplete="off"
                      placeholder="Ex.: 000.000.000-00"
                      leftIcon={<Hash className="h-4 w-4" />}
                      onChange={(e) => field.onChange(maskCpf(e.target.value))}
                    />
                  )}
                />
              </AuthField>

              <AuthField label="WhatsApp" description="Opcional" error={errors.whatsapp as any} compact>
                <Controller
                  control={control}
                  name="whatsapp"
                  render={({ field }) => (
                    <AuthInput
                      {...field}
                      value={field.value ?? ""}
                      autoComplete="tel"
                      placeholder="Ex.: (11) 99999-9999"
                      leftIcon={<Phone className="h-4 w-4" />}
                      onChange={(e) => field.onChange(maskPhoneBr(e.target.value))}
                    />
                  )}
                />
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="E-mail secundário" error={errors.secondaryEmail as any} compact>
                <AuthInput
                  autoComplete="email"
                  type="email"
                  placeholder="Ex.: voce@empresa.com"
                  leftIcon={<Mail className="h-4 w-4" />}
                  {...register("secondaryEmail")}
                />
              </AuthField>

              <AuthField label="Cargo" description="Opcional" error={errors.jobTitle as any} compact>
                <Select
                  value={watch("jobTitle") || ""}
                  onValueChange={(v) => {
                    const next = jobTitleOptions.includes(v as any) ? (v as (typeof jobTitleOptions)[number]) : "";
                    setValue("jobTitle", next, { shouldDirty: true, shouldValidate: true });
                  }}
                >
                  <SelectTrigger className="w-full">
                    <SelectValue placeholder="Selecione um cargo" />
                  </SelectTrigger>
                  <SelectContent>
                    {jobTitleOptions.map((opt) => (
                      <SelectItem key={opt} value={opt}>
                        {opt}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="Confirmar senha" error={errors.confirmPassword as any} compact reserveErrorSpace={false}>
                <AuthInput
                  type={showConfirmPassword ? "text" : "password"}
                  autoComplete="new-password"
                  placeholder="Repita a senha"
                  leftIcon={<Lock className="h-4 w-4" />}
                  rightSlot={
                    <button
                      type="button"
                      onClick={() => setShowConfirmPassword((v) => !v)}
                      className="grid h-9 w-9 place-items-center rounded-lg text-muted-foreground transition-colors hover:bg-foreground/5 hover:text-foreground"
                      aria-label={showConfirmPassword ? "Ocultar senha" : "Mostrar senha"}
                    >
                      {showConfirmPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                    </button>
                  }
                  {...register("confirmPassword")}
                />
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="Senha" description="" error={errors.password as any} compact reserveErrorSpace={false}>
                <AuthInput
                  type={showPassword ? "text" : "password"}
                  autoComplete="new-password"
                  placeholder="Crie uma senha"
                  leftIcon={<Lock className="h-4 w-4" />}
                  rightSlot={
                    <button
                      type="button"
                      onClick={() => setShowPassword((v) => !v)}
                      className="grid h-9 w-9 place-items-center rounded-lg text-muted-foreground transition-colors hover:bg-foreground/5 hover:text-foreground"
                      aria-label={showPassword ? "Ocultar senha" : "Mostrar senha"}
                    >
                      {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                    </button>
                  }
                  {...register("password")}
                />
              </AuthField>
            </div>

            <PasswordStrength password={pwd ?? ""} />
              </>
            ) : null}

            {step === 1 ? (
              <>
            <div className="rounded-2xl border border-border/70 bg-white p-4 shadow-sm">
              <div className="flex items-center gap-2">
                <ShieldCheck className="h-4 w-4 text-primary" />
                <p className="text-[13px] font-semibold text-foreground/80">Preview do acesso</p>
              </div>
              <div className="mt-2 space-y-1.5 text-[13px] text-muted-foreground">
                <p className="flex items-center justify-between gap-3">
                  <span>Domínio interno</span>
                  <span className="font-semibold text-foreground/80 break-all">{internalEmailDomainPreview}</span>
                </p>
                <p className="flex items-center justify-between gap-3">
                  <span>E-mail (login)</span>
                  <span className="font-semibold text-foreground/80 break-all">{internalEmailPreview}</span>
                </p>
              </div>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="Nome fantasia" error={errors.tradeName as any} compact>
                <AuthInput
                  autoComplete="organization"
                  placeholder="Ex.: Ótica"
                  leftIcon={<Building2 className="h-4 w-4" />}
                  {...register("tradeName")}
                />
              </AuthField>

              <AuthField label="Razão social" error={errors.legalName as any} compact>
                <AuthInput
                  autoComplete="organization"
                  placeholder="Ex.: Ótica LTDA"
                  leftIcon={<Building2 className="h-4 w-4" />}
                  {...register("legalName")}
                />
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="CNPJ (matriz)" error={errors.cnpj as any} compact>
                <Controller
                  control={control}
                  name="cnpj"
                  render={({ field }) => (
                    <AuthInput
                      {...field}
                      value={field.value ?? ""}
                      autoComplete="off"
                      placeholder="Ex.: 00.000.000/0000-00"
                      leftIcon={<Hash className="h-4 w-4" />}
                      onChange={(e) => field.onChange(maskCnpj(e.target.value))}
                    />
                  )}
                />
              </AuthField>

              <AuthField label="Inscrição estadual" description="Opcional" error={errors.stateRegistration as any} compact>
                <AuthInput
                  autoComplete="off"
                  placeholder="Ex.: ISENTO"
                  leftIcon={<Hash className="h-4 w-4" />}
                  {...register("stateRegistration")}
                />
              </AuthField>
            </div>

            <div className="grid gap-3 sm:grid-cols-2">
              <AuthField label="Telefone" description="Opcional" error={errors.phone as any} compact>
                <Controller
                  control={control}
                  name="phone"
                  render={({ field }) => (
                    <AuthInput
                      {...field}
                      value={field.value ?? ""}
                      autoComplete="tel"
                      placeholder="Ex.: (11) 3333-3333"
                      leftIcon={<Phone className="h-4 w-4" />}
                      onChange={(e) => field.onChange(maskPhoneBr(e.target.value))}
                    />
                  )}
                />
              </AuthField>

              <AuthField label="Nome curto (domínio)" error={errors.domainSlug as any} compact>
                <AuthInput
                  autoComplete="off"
                  placeholder="Ex.: otica-renata"
                  leftIcon={<ShieldCheck className="h-4 w-4" />}
                  {...register("domainSlug")}
                  onBlur={(e) => {
                    const v = toDomainSlug(e.target.value || tradeName);
                    setValue("domainSlug", v, { shouldValidate: true, shouldDirty: true });
                  }}
                />
              </AuthField>
            </div>
              </>
            ) : null}

            {step === 2 ? (
              <div className="rounded-2xl border border-border/70 bg-white p-4 shadow-sm">
            <p className="text-[13px] font-semibold text-foreground/80">Plano</p>
            <p className="mt-1 text-[12px] text-muted-foreground">Você poderá solicitar troca de plano futuramente.</p>

            <div className="mt-3 grid gap-2">
              <button
                type="button"
                onClick={() => setValue("planCode", "START", { shouldDirty: true, shouldValidate: true })}
                className={cn(
                  "group relative flex items-center justify-between gap-3 overflow-hidden rounded-2xl border px-3 py-2 text-left transition-colors",
                  "shadow-sm hover:shadow-md",
                  planCode === "START" ? "border-sky-300/70 bg-sky-50" : "border-border/60 bg-white hover:bg-sky-50/40"
                )}
              >
                <div className={cn("absolute inset-y-0 left-0 w-1", planCode === "START" ? "bg-sky-500" : "bg-sky-500/30")} />
                <span className="inline-flex items-center gap-2 text-sm font-medium">
                  <Sparkles className={cn("h-4 w-4", planCode === "START" ? "text-sky-600" : "text-sky-600/70")} />
                  Start
                </span>
                {planCode === "START" ? <CheckCircle2 className="h-4 w-4 text-sky-600" /> : null}
              </button>

              <button
                type="button"
                onClick={() => setValue("planCode", "PRO", { shouldDirty: true, shouldValidate: true })}
                className={cn(
                  "group relative flex items-center justify-between gap-3 overflow-hidden rounded-2xl border px-3 py-2 text-left transition-colors",
                  "shadow-sm hover:shadow-md",
                  planCode === "PRO" ? "border-orange-300/70 bg-orange-50" : "border-border/60 bg-white hover:bg-orange-50/40"
                )}
              >
                <span className="inline-flex items-center gap-2 text-sm font-medium">
                  <Crown className={cn("h-4 w-4", planCode === "PRO" ? "text-orange-600" : "text-orange-600/70")} />
                  Pro
                  <span className="ml-1 rounded-full bg-orange-200/70 px-2 py-0.5 text-[11px] font-semibold text-orange-950">Recomendado</span>
                </span>
                <div className={cn("absolute inset-y-0 left-0 w-1", planCode === "PRO" ? "bg-orange-500" : "bg-orange-500/30")} />
                {planCode === "PRO" ? <CheckCircle2 className="h-4 w-4 text-orange-600" /> : null}
              </button>

              <button
                type="button"
                onClick={() => setValue("planCode", "PLUS", { shouldDirty: true, shouldValidate: true })}
                className={cn(
                  "group relative flex items-center justify-between gap-3 overflow-hidden rounded-2xl border px-3 py-2 text-left transition-colors",
                  "shadow-sm hover:shadow-md",
                  planCode === "PLUS" ? "border-violet-300/70 bg-violet-50" : "border-border/60 bg-white hover:bg-violet-50/40"
                )}
              >
                <div className={cn("absolute inset-y-0 left-0 w-1", planCode === "PLUS" ? "bg-violet-500" : "bg-violet-500/30")} />
                <span className="inline-flex items-center gap-2 text-sm font-medium">
                  <ShieldCheck className={cn("h-4 w-4", planCode === "PLUS" ? "text-violet-600" : "text-violet-600/70")} />
                  Plus
                </span>
                {planCode === "PLUS" ? <CheckCircle2 className="h-4 w-4 text-violet-600" /> : null}
              </button>
            </div>

            {errors.planCode?.message ? (
              <p className="mt-2 text-xs font-medium text-rose-600">{errors.planCode.message as any}</p>
            ) : null}
              </div>
            ) : null}

            {step === 3 ? (
              <>
            <div className="rounded-2xl border border-border/70 bg-white p-4 shadow-sm">
              <div className="flex items-center gap-2">
                <ShieldCheck className="h-4 w-4 text-primary" />
                <p className="text-[13px] font-semibold text-foreground/80">Revisão</p>
              </div>
              <div className="mt-2 space-y-1.5 text-[13px] text-muted-foreground">
                <p className="flex items-center justify-between gap-3">
                  <span>Empresa</span>
                  <span className="font-semibold text-foreground/80 break-all">{tradeName || "-"}</span>
                </p>
                <p className="flex items-center justify-between gap-3">
                  <span>Plano</span>
                  <span className="font-semibold text-foreground/80 break-all">{planCode}</span>
                </p>
                <p className="flex items-center justify-between gap-3">
                  <span>E-mail (login)</span>
                  <span className="font-semibold text-foreground/80 break-all">{internalEmailPreview}</span>
                </p>
              </div>
            </div>

            <div className="rounded-2xl border border-border/70 bg-white p-4 shadow-sm transition-colors hover:bg-muted/20">
              <div className="flex items-start gap-2">
                <input
                  id="acceptTerms"
                  type="checkbox"
                  className="mt-0.5 h-4 w-4 rounded border-input text-primary transition-shadow focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/20"
                  {...register("acceptTerms")}
                />
                <label htmlFor="acceptTerms" className="text-[13px] leading-snug text-muted-foreground">
                  Eu aceito os termos e a política de privacidade.
                </label>
              </div>
            </div>
            {errors.acceptTerms ? (
              <p className="text-xs font-medium text-rose-600">{errors.acceptTerms.message as any}</p>
            ) : null}
              </>
            ) : null}
          </motion.div>
        </AnimatePresence>

        <div className="flex items-center justify-between gap-3 pt-1">
          <Button type="button" variant="outline" onClick={goBack} disabled={isSubmitting || step === 0}>
            Voltar
          </Button>

          {step < 3 ? (
            <Button
              type="button"
              onClick={goNext}
              disabled={isSubmitting}
              className="!bg-[#f97316] !text-white shadow-[0_14px_34px_rgba(234,88,12,0.22)] transition-all duration-150 hover:-translate-y-px hover:!bg-[#ea580c] hover:shadow-[0_18px_44px_rgba(234,88,12,0.28)] focus-visible:ring-2 focus-visible:ring-[#fb923c]/40 active:translate-y-0 active:scale-[0.99]"
            >
              Continuar
            </Button>
          ) : (
            <motion.div whileHover={{ y: -1 }} whileTap={{ scale: 0.99 }} transition={{ duration: 0.18 }} className="w-full">
              <Button
                type="submit"
                size="lg"
                className="h-11 w-full !bg-[#f97316] !text-white shadow-[0_14px_34px_rgba(234,88,12,0.22)] transition-all duration-150 hover:-translate-y-px hover:!bg-[#ea580c] hover:shadow-[0_18px_44px_rgba(234,88,12,0.28)] focus-visible:ring-2 focus-visible:ring-[#fb923c]/40 active:translate-y-0 active:scale-[0.99]"
                disabled={isSubmitting}
              >
                {isSubmitting ? (
                  <span className="inline-flex items-center justify-center gap-2">
                    <Loader2 className="h-4 w-4 animate-spin" />
                    Criando conta...
                  </span>
                ) : (
                  "Criar conta"
                )}
              </Button>
            </motion.div>
          )}
        </div>

        <div className="pt-1 text-center text-sm text-muted-foreground">
          <span>Já tem conta?</span>{" "}
          <button
            type="button"
            onClick={onToggle}
            className="font-semibold text-primary transition-colors hover:text-primary/90 hover:underline underline-offset-4"
          >
            Entrar
          </button>
        </div>
      </form>
    </div>
  );
}

export function AuthSplitCard({ mode, onModeChange, hideSignupLink }: AuthSplitCardProps) {
  const isLogin = mode === "login";

  const toggle = () => onModeChange(isLogin ? "signup" : "login");

  const panelTransition = {
    type: "tween" as const,
    duration: 0.65,
    ease: [0.22, 1, 0.36, 1] as const
  };

  return (
    <section className="h-screen w-screen overflow-hidden">
      <div className="relative h-full w-full overflow-hidden">
        <motion.div
          className="absolute inset-y-0 left-0 hidden w-1/2 lg:block"
          initial={false}
          animate={{ x: isLogin ? "0%" : "100%" }}
          transition={panelTransition}
        >
          <HeroPanel mode={mode} onToggle={toggle} />
        </motion.div>

        <motion.div
          className="absolute inset-y-0 left-1/2 hidden w-1/2 lg:flex"
          initial={false}
          animate={{ x: isLogin ? "0%" : "-100%" }}
          transition={panelTransition}
        >
          <div className="relative flex h-full w-full items-center justify-center px-10">
            <div className="pointer-events-none absolute inset-0">
              <div className="absolute inset-0 bg-[radial-gradient(900px_circle_at_25%_0%,rgba(234,88,12,0.10),transparent_55%)]" />
              <div className="absolute inset-0 bg-[radial-gradient(900px_circle_at_100%_10%,rgba(15,23,42,0.04),transparent_60%)]" />
              <div className="absolute inset-0 bg-gradient-to-b from-background/60 via-background/80 to-background" />
            </div>
            <div className="w-full max-w-xl">
              <AnimatePresence mode="wait" initial={false}>
                {isLogin ? (
                  <motion.div
                    key="login"
                    initial={{ opacity: 0, y: 10 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, y: -8 }}
                    transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
                  >
                    <LoginForm onToggle={toggle} hideSignupLink={hideSignupLink} />
                  </motion.div>
                ) : (
                  <motion.div
                    key="signup"
                    initial={{ opacity: 0, y: 10 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, y: -8 }}
                    transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
                  >
                    <SignupForm onToggle={toggle} />
                  </motion.div>
                )}
              </AnimatePresence>
            </div>
          </div>
        </motion.div>

        <div className="absolute inset-0 lg:hidden">
          <div className="flex h-full w-full items-center justify-center px-6 sm:px-10">
            <div className="w-full max-w-xl">
              <AnimatePresence mode="wait" initial={false}>
                {isLogin ? (
                  <motion.div
                    key="login-mobile"
                    initial={{ opacity: 0, y: 10 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, y: -8 }}
                    transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
                  >
                    <LoginForm onToggle={toggle} hideSignupLink={hideSignupLink} />
                  </motion.div>
                ) : (
                  <motion.div
                    key="signup-mobile"
                    initial={{ opacity: 0, y: 10 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, y: -8 }}
                    transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
                  >
                    <SignupForm onToggle={toggle} />
                  </motion.div>
                )}
              </AnimatePresence>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}
