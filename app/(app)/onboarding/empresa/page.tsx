"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";

import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { PageTitle } from "@/components/layout/PageTitle";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { Progress } from "@/components/ui/progress";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { apiFetch, isApiError } from "@/lib/apiFetch";

type ApiCompanyProfileDto = {
  id: string;
  tenantId: string;
  cnpj: string;
  cnpjRoot: string;
  razaoSocial?: string | null;
  nomeFantasia?: string | null;
  inscricaoEstadual?: string | null;
  inscricaoMunicipal?: string | null;
  regimeTributario?: string | null;
  cnaePrincipal?: string | null;
  emailFiscal?: string | null;
  emailFinanceiro?: string | null;
  telefone?: string | null;
  whatsapp?: string | null;
};

type ApiCompanyAddressDto = {
  id: string;
  companyProfileId: string;
  cep?: string | null;
  rua?: string | null;
  numero?: string | null;
  complemento?: string | null;
  bairro?: string | null;
  cidade?: string | null;
  estado?: string | null;
  pais?: string | null;
};

type ApiCompanyLegalResponsibleDto = {
  id: string;
  companyProfileId: string;
  nome?: string | null;
  cpf?: string | null;
  email?: string | null;
  telefone?: string | null;
  cargo?: string | null;
};

type ApiCompanyProfileGetResponse = {
  status: "pending" | "ok";
  companyProfile?: ApiCompanyProfileDto | null;
  address?: ApiCompanyAddressDto | null;
  legalResponsible?: ApiCompanyLegalResponsibleDto | null;
};

function digitsOnly(value: string) {
  return (value || "").replace(/\D/g, "");
}

const formSchema = z.object({
  // Empresa
  cnpj: z
    .string()
    .min(1, "CNPJ é obrigatório")
    .transform((v) => digitsOnly(v))
    .refine((v) => v.length === 14, "CNPJ deve ter 14 dígitos"),
  razaoSocial: z.string().optional(),
  nomeFantasia: z.string().optional(),
  inscricaoEstadual: z.string().optional(),
  inscricaoMunicipal: z.string().optional(),
  regimeTributario: z.string().optional(),
  cnaePrincipal: z.string().optional(),
  emailFiscal: z.string().email("E-mail inválido").optional().or(z.literal("")),
  emailFinanceiro: z.string().email("E-mail inválido").optional().or(z.literal("")),
  telefone: z.string().optional(),
  whatsapp: z.string().optional(),

  // Endereço
  cep: z.string().optional(),
  rua: z.string().optional(),
  numero: z.string().optional(),
  complemento: z.string().optional(),
  bairro: z.string().optional(),
  cidade: z.string().optional(),
  estado: z.string().optional(),
  pais: z.string().optional(),

  // Responsável legal
  respNome: z.string().optional(),
  respCpf: z
    .string()
    .optional()
    .transform((v) => (v ? digitsOnly(v) : ""))
    .refine((v) => v === "" || v.length === 11, "CPF deve ter 11 dígitos"),
  respEmail: z.string().email("E-mail inválido").optional().or(z.literal("")),
  respTelefone: z.string().optional(),
  respCargo: z.string().optional()
});

type FormValues = z.infer<typeof formSchema>;

type StepKey = "empresa" | "endereco" | "responsavel" | "revisao";

const steps: { key: StepKey; title: string; description: string }[] = [
  {
    key: "empresa",
    title: "Empresa",
    description: "Dados legais e contatos fiscais/financeiros."
  },
  {
    key: "endereco",
    title: "Endereço",
    description: "Endereço completo da empresa (matriz)."
  },
  {
    key: "responsavel",
    title: "Responsável legal",
    description: "Pessoa responsável perante a empresa."
  },
  {
    key: "revisao",
    title: "Revisão e concluir",
    description: "Confira os dados e finalize o onboarding."
  }
];

export default function OnboardingEmpresaPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [stepIndex, setStepIndex] = useState(0);
  const [exists, setExists] = useState(false);

  const step = steps[stepIndex];
  const progress = useMemo(() => Math.round(((stepIndex + 1) / steps.length) * 100), [stepIndex]);

  const {
    register,
    handleSubmit,
    formState: { errors },
    setValue,
    watch,
    trigger
  } = useForm<FormValues>({
    resolver: zodResolver(formSchema),
    defaultValues: {
      cnpj: "",
      razaoSocial: "",
      nomeFantasia: "",
      inscricaoEstadual: "",
      inscricaoMunicipal: "",
      regimeTributario: "",
      cnaePrincipal: "",
      emailFiscal: "",
      emailFinanceiro: "",
      telefone: "",
      whatsapp: "",
      cep: "",
      rua: "",
      numero: "",
      complemento: "",
      bairro: "",
      cidade: "",
      estado: "",
      pais: "BR",
      respNome: "",
      respCpf: "",
      respEmail: "",
      respTelefone: "",
      respCargo: ""
    }
  });

  useEffect(() => {
    let cancelled = false;

    (async () => {
      setLoading(true);
      try {
        const res = await apiFetch<ApiCompanyProfileGetResponse>("/api/company-profile", { cache: "no-store" });
        if (cancelled) return;

        if (res?.status === "ok" && res.companyProfile) {
          setExists(true);

          setValue("cnpj", res.companyProfile.cnpj ?? "");
          setValue("razaoSocial", res.companyProfile.razaoSocial ?? "");
          setValue("nomeFantasia", res.companyProfile.nomeFantasia ?? "");
          setValue("inscricaoEstadual", res.companyProfile.inscricaoEstadual ?? "");
          setValue("inscricaoMunicipal", res.companyProfile.inscricaoMunicipal ?? "");
          setValue("regimeTributario", res.companyProfile.regimeTributario ?? "");
          setValue("cnaePrincipal", res.companyProfile.cnaePrincipal ?? "");
          setValue("emailFiscal", res.companyProfile.emailFiscal ?? "");
          setValue("emailFinanceiro", res.companyProfile.emailFinanceiro ?? "");
          setValue("telefone", res.companyProfile.telefone ?? "");
          setValue("whatsapp", res.companyProfile.whatsapp ?? "");

          if (res.address) {
            setValue("cep", res.address.cep ?? "");
            setValue("rua", res.address.rua ?? "");
            setValue("numero", res.address.numero ?? "");
            setValue("complemento", res.address.complemento ?? "");
            setValue("bairro", res.address.bairro ?? "");
            setValue("cidade", res.address.cidade ?? "");
            setValue("estado", res.address.estado ?? "");
            setValue("pais", res.address.pais ?? "BR");
          }

          if (res.legalResponsible) {
            setValue("respNome", res.legalResponsible.nome ?? "");
            setValue("respCpf", res.legalResponsible.cpf ?? "");
            setValue("respEmail", res.legalResponsible.email ?? "");
            setValue("respTelefone", res.legalResponsible.telefone ?? "");
            setValue("respCargo", res.legalResponsible.cargo ?? "");
          }
        } else {
          setExists(false);
        }
      } catch (err: unknown) {
        if (cancelled) return;
        if (isApiError(err)) {
          toast.error(err.message);
        } else {
          toast.error("Não foi possível carregar o onboarding.");
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [setValue]);

  async function goNext() {
    if (step.key === "empresa") {
      const ok = await trigger(["cnpj"]);
      if (!ok) return;
    }

    setStepIndex((i) => Math.min(steps.length - 1, i + 1));
  }

  function goBack() {
    setStepIndex((i) => Math.max(0, i - 1));
  }

  const submit = handleSubmit(async (values) => {
    setSaving(true);
    try {
      const payload = {
        companyProfile: {
          cnpj: values.cnpj,
          razaoSocial: values.razaoSocial || null,
          nomeFantasia: values.nomeFantasia || null,
          inscricaoEstadual: values.inscricaoEstadual || null,
          inscricaoMunicipal: values.inscricaoMunicipal || null,
          regimeTributario: values.regimeTributario || null,
          cnaePrincipal: values.cnaePrincipal || null,
          emailFiscal: values.emailFiscal || null,
          emailFinanceiro: values.emailFinanceiro || null,
          telefone: values.telefone || null,
          whatsapp: values.whatsapp || null
        },
        address: {
          cep: values.cep || null,
          rua: values.rua || null,
          numero: values.numero || null,
          complemento: values.complemento || null,
          bairro: values.bairro || null,
          cidade: values.cidade || null,
          estado: values.estado || null,
          pais: values.pais || null
        },
        legalResponsible: {
          nome: values.respNome || null,
          cpf: values.respCpf || null,
          email: values.respEmail || null,
          telefone: values.respTelefone || null,
          cargo: values.respCargo || null
        }
      };

      const method = exists ? "PUT" : "POST";
      await apiFetch("/api/company-profile", { method, body: payload });

      toast.success("Cadastro empresarial concluído", {
        description: "Dados salvos com sucesso. Você já pode usar o sistema normalmente."
      });

      router.replace("/dashboard");
    } catch (err: unknown) {
      if (isApiError(err)) {
        toast.error(err.message);
      } else {
        toast.error("Não foi possível salvar o onboarding.");
      }
    } finally {
      setSaving(false);
    }
  });

  const watchedCnpj = watch("cnpj");

  return (
    <div className="space-y-6">
      <Breadcrumbs
        items={[{ label: "Dashboard", href: "/dashboard" }, { label: "Onboarding" }, { label: "Empresa" }]}
      />

      <PageTitle
        title="Onboarding empresarial"
        description="Complete o cadastro legal da empresa para habilitar integrações fiscais e operações profissionais."
      />

      <div className="grid gap-6 lg:grid-cols-12">
        <div className="lg:col-span-4 space-y-4">
          <Card>
            <CardHeader className="border-b">
              <CardTitle>Progresso</CardTitle>
              <CardDescription>{progress}% concluído</CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <Progress value={progress} />

              <div className="space-y-2">
                {steps.map((s, idx) => {
                  const active = idx === stepIndex;
                  const done = idx < stepIndex;

                  return (
                    <button
                      key={s.key}
                      type="button"
                      onClick={() => setStepIndex(idx)}
                      disabled={loading}
                      className={
                        "w-full rounded-lg border px-3 py-2 text-left transition-colors " +
                        (active
                          ? "border-primary/40 bg-primary/5"
                          : done
                            ? "border-emerald-500/30 bg-emerald-500/5 hover:bg-emerald-500/10"
                            : "border-border/60 bg-background hover:bg-muted/40")
                      }
                    >
                      <div className="flex items-center justify-between gap-2">
                        <span className="text-sm font-semibold">{s.title}</span>
                        <span className="text-xs text-muted-foreground">
                          {done ? "Concluída" : active ? "Atual" : "Pendente"}
                        </span>
                      </div>
                      <p className="mt-1 text-xs text-muted-foreground">{s.description}</p>
                    </button>
                  );
                })}
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="border-b">
              <CardTitle>Regras</CardTitle>
              <CardDescription>Dados são validados e normalizados automaticamente.</CardDescription>
            </CardHeader>
            <CardContent className="space-y-2">
              <p className="text-sm text-muted-foreground">
                - CNPJ é validado (dígitos verificadores) e vincula o tenant pela raiz.
              </p>
              <p className="text-sm text-muted-foreground">- CPF do responsável é validado quando informado.</p>
              <p className="text-sm text-muted-foreground">- Telefones e CEP são salvos apenas com dígitos.</p>
            </CardContent>
          </Card>
        </div>

        <div className="lg:col-span-8">
          <form onSubmit={submit}>
            <Card>
              <CardHeader className="border-b">
                <CardTitle>{step.title}</CardTitle>
                <CardDescription>{step.description}</CardDescription>
              </CardHeader>

              <CardContent className="space-y-6">
                {loading ? (
                  <div className="space-y-2">
                    <div className="h-4 w-48 rounded bg-muted" />
                    <div className="h-4 w-72 rounded bg-muted" />
                    <div className="h-4 w-64 rounded bg-muted" />
                  </div>
                ) : step.key === "empresa" ? (
                  <div className="grid gap-4 md:grid-cols-2">
                    <div className="md:col-span-2">
                      <label className="text-xs font-medium text-muted-foreground">CNPJ (matriz)</label>
                      <Input placeholder="00.000.000/0000-00" {...register("cnpj")} />
                      {errors.cnpj ? <p className="mt-1 text-xs text-rose-600">{String(errors.cnpj.message)}</p> : null}
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Razão social</label>
                      <Input placeholder="Razão social" {...register("razaoSocial")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Nome fantasia</label>
                      <Input placeholder="Nome fantasia" {...register("nomeFantasia")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Inscrição estadual</label>
                      <Input placeholder="IE" {...register("inscricaoEstadual")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Inscrição municipal</label>
                      <Input placeholder="IM" {...register("inscricaoMunicipal")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Regime tributário</label>
                      <Select value={watch("regimeTributario") || ""} onValueChange={(v) => setValue("regimeTributario", v)}>
                        <SelectTrigger>
                          <SelectValue placeholder="Selecione" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="simples">Simples Nacional</SelectItem>
                          <SelectItem value="presumido">Lucro Presumido</SelectItem>
                          <SelectItem value="real">Lucro Real</SelectItem>
                          <SelectItem value="mei">MEI</SelectItem>
                        </SelectContent>
                      </Select>
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">CNAE principal</label>
                      <Input placeholder="Ex.: 4774-1/00" {...register("cnaePrincipal")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">E-mail fiscal</label>
                      <Input placeholder="fiscal@empresa.com" {...register("emailFiscal")} />
                      {errors.emailFiscal ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.emailFiscal.message)}</p>
                      ) : null}
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">E-mail financeiro</label>
                      <Input placeholder="financeiro@empresa.com" {...register("emailFinanceiro")} />
                      {errors.emailFinanceiro ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.emailFinanceiro.message)}</p>
                      ) : null}
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Telefone</label>
                      <Input placeholder="(00) 0000-0000" {...register("telefone")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">WhatsApp</label>
                      <Input placeholder="(00) 00000-0000" {...register("whatsapp")} />
                    </div>
                  </div>
                ) : step.key === "endereco" ? (
                  <div className="grid gap-4 md:grid-cols-2">
                    <div>
                      <label className="text-xs font-medium text-muted-foreground">CEP</label>
                      <Input placeholder="00000-000" {...register("cep")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">País</label>
                      <Select value={watch("pais") || "BR"} onValueChange={(v) => setValue("pais", v)}>
                        <SelectTrigger>
                          <SelectValue placeholder="Selecione" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="BR">Brasil</SelectItem>
                        </SelectContent>
                      </Select>
                    </div>

                    <div className="md:col-span-2">
                      <label className="text-xs font-medium text-muted-foreground">Rua</label>
                      <Input placeholder="Rua" {...register("rua")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Número</label>
                      <Input placeholder="Número" {...register("numero")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Complemento</label>
                      <Input placeholder="Complemento" {...register("complemento")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Bairro</label>
                      <Input placeholder="Bairro" {...register("bairro")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Cidade</label>
                      <Input placeholder="Cidade" {...register("cidade")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Estado (UF)</label>
                      <Input placeholder="SP" {...register("estado")} />
                    </div>
                  </div>
                ) : step.key === "responsavel" ? (
                  <div className="grid gap-4 md:grid-cols-2">
                    <div className="md:col-span-2">
                      <label className="text-xs font-medium text-muted-foreground">Nome</label>
                      <Input placeholder="Nome do responsável legal" {...register("respNome")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">CPF</label>
                      <Input placeholder="000.000.000-00" {...register("respCpf")} />
                      {errors.respCpf ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.respCpf.message)}</p>
                      ) : null}
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Cargo</label>
                      <Input placeholder="Cargo" {...register("respCargo")} />
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">E-mail</label>
                      <Input placeholder="responsavel@empresa.com" {...register("respEmail")} />
                      {errors.respEmail ? (
                        <p className="mt-1 text-xs text-rose-600">{String(errors.respEmail.message)}</p>
                      ) : null}
                    </div>

                    <div>
                      <label className="text-xs font-medium text-muted-foreground">Telefone/WhatsApp</label>
                      <Input placeholder="(00) 00000-0000" {...register("respTelefone")} />
                    </div>
                  </div>
                ) : (
                  <div className="space-y-4">
                    <div className="rounded-xl border bg-background/60 p-4">
                      <p className="text-xs font-medium text-muted-foreground">CNPJ</p>
                      <p className="mt-1 text-sm font-semibold tabular-nums">{watchedCnpj || "-"}</p>
                      <p className="mt-1 text-xs text-muted-foreground">
                        Confirme os dados e conclua. Caso algo esteja errado, volte nas etapas.
                      </p>
                    </div>

                    <div className="rounded-xl border bg-background/60 p-4">
                      <p className="text-xs font-medium text-muted-foreground">Observação</p>
                      <p className="mt-1 text-sm text-muted-foreground">
                        Este fluxo já está preparado para futuramente bloquear acesso ao sistema enquanto o onboarding estiver pendente.
                      </p>
                    </div>
                  </div>
                )}
              </CardContent>

              <CardFooter className="justify-between">
                <Button type="button" variant="outline" onClick={goBack} disabled={loading || saving || stepIndex === 0}>
                  Voltar
                </Button>

                <div className="flex items-center gap-2">
                  {stepIndex < steps.length - 1 ? (
                    <Button type="button" onClick={goNext} disabled={loading || saving}>
                      Próximo
                    </Button>
                  ) : (
                    <Button type="submit" disabled={loading || saving}>
                      {saving ? "Salvando..." : "Concluir"}
                    </Button>
                  )}
                </div>
              </CardFooter>
            </Card>
          </form>
        </div>
      </div>
    </div>
  );
}
