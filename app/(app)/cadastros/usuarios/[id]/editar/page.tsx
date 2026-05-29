"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { FormField, FormGrid, StickyFooterActions } from "@/components/second-screen";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { useGroups, useSellerProfile, useUser, useUserActions } from "@/features/admin/rbac/hooks";
import { RoleSelectionTab } from "@/components/RoleSelectionTab";
import { UserPermissionsTab } from "@/components/UserPermissionsTab";

const schema = z.object({
  email: z.string().email("Email inválido"),
  firstName: z.string().optional(),
  lastName: z.string().optional(),
  displayName: z.string().optional(),
  username: z.string().optional(),
  phone: z.string().optional(),
  cpf: z.string().optional(),
  jobTitle: z.string().optional(),
  department: z.string().optional(),
  isPdvUser: z.boolean().default(true),
  isBackofficeUser: z.boolean().default(true),
  commissionPercent: z.coerce.number().min(0).max(100).default(0),
  monthlyGoalAmount: z.coerce.number().min(0).default(0),
  sellerNotes: z.string().optional(),
  status: z.string().optional(),
  profileIds: z.array(z.string()).default([])
});

type FormValues = z.infer<typeof schema>;

function displayName(u: { firstName?: string | null; lastName?: string | null; email: string }) {
  const full = `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim();
  return full || u.email;
}

export default function UsuarioEditPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const user = useUser(id);
  const sellerProfile = useSellerProfile(id);
  const groups = useGroups({ pageSize: 200 });
  const actions = useUserActions();

  const [saving, setSaving] = useState(false);
  const [activeTab, setActiveTab] = useState("dados-gerais");

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: "",
      firstName: "",
      lastName: "",
      displayName: "",
      username: "",
      phone: "",
      cpf: "",
      jobTitle: "",
      department: "",
      isPdvUser: true,
      isBackofficeUser: true,
      commissionPercent: 0,
      monthlyGoalAmount: 0,
      sellerNotes: "",
      status: "active",
      profileIds: []
    }
  });

  const { register, handleSubmit, setValue, watch, formState, reset } = form;

  useEffect(() => {
    if (!user.data) return;
    reset({
      email: user.data.email,
      firstName: user.data.firstName ?? "",
      lastName: user.data.lastName ?? "",
      displayName: user.data.displayName ?? "",
      username: user.data.username ?? "",
      phone: user.data.phone ?? "",
      cpf: user.data.cpf ?? "",
      jobTitle: user.data.jobTitle ?? "",
      department: user.data.department ?? "",
      isPdvUser: Boolean(user.data.isPdvUser ?? true),
      isBackofficeUser: Boolean(user.data.isBackofficeUser ?? true),
      commissionPercent: sellerProfile.data?.commissionPercent ?? 0,
      monthlyGoalAmount: sellerProfile.data?.monthlyGoalAmount ?? 0,
      sellerNotes: sellerProfile.data?.notes ?? "",
      status: user.data.status ?? "active",
      profileIds: (user.data.profileIds ?? []) as string[]
    });
  }, [reset, sellerProfile.data?.commissionPercent, sellerProfile.data?.monthlyGoalAmount, sellerProfile.data?.notes, user.data]);

  const selectedProfileIds = watch("profileIds");

  const profiles = useMemo(() => {
    return ((groups.data?.items ?? []) as any[])
      .filter((p) => String(p.status ?? "").toLowerCase() === "active")
      .map((p) => ({ id: String(p.id), name: String(p.name ?? p.id) }));
  }, [groups.data?.items]);

  const title = user.data ? displayName(user.data) : "Usuário";

  async function onSubmit(values: FormValues) {
    setSaving(true);
    try {
      await actions.saveSellerProfile({
        userId: id,
        patch: {
          commissionPercent: values.commissionPercent,
          monthlyGoalAmount: values.monthlyGoalAmount,
          notes: values.sellerNotes ?? null
        }
      });
      await actions.update({
        userId: id,
        patch: {
          email: values.email,
          firstName: values.firstName ?? null,
          lastName: values.lastName ?? null,
          displayName: values.displayName ?? null,
          username: values.username ?? null,
          phone: values.phone ?? null,
          cpf: values.cpf ?? null,
          jobTitle: values.jobTitle ?? null,
          department: values.department ?? null,
          isPdvUser: values.isPdvUser,
          isBackofficeUser: values.isBackofficeUser,
          status: values.status ?? null,
          profileIds: values.profileIds
        }
      });
      router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`);
    } finally {
      setSaving(false);
    }
  }

  return (
    <SecondScreenLayout
      title="Editar usuário"
      description={user.loading ? "Carregando..." : "Atualize dados do vendedor/usuário e grupos."}
      backHref={`/cadastros/usuarios/${encodeURIComponent(id)}`}
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "#" },
        { label: "Usuários", href: "/cadastros/usuarios" },
        { label: "Editar" }
      ]}
    >
      {user.error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {user.error?.message ?? "Erro ao carregar"}
        </div>
      ) : null}

      <SecondScreenTabs
        items={[
          { id: "dados-gerais", label: "Dados gerais" },
          { id: "perfil-tipo", label: "Perfil e tipo" },
          { id: "permissoes", label: "Permissões customizadas" },
        ]}
        value={activeTab}
        onValueChange={setActiveTab}
        panels={{
          "dados-gerais": (
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
              <SecondScreenCard title={title} description={user.data?.email ?? ""}>
                <FormGrid>
                  <FormField label="ID" hint="Identificador numérico (persistido)">
                    <Input value={user.data?.internalCode ?? ""} readOnly />
                  </FormField>
                  <FormField label="Email" required error={formState.errors.email?.message}>
                    <Input {...register("email")} />
                  </FormField>
                  <FormField label="Nome" error={formState.errors.firstName?.message as any}>
                    <Input {...register("firstName")} />
                  </FormField>
                  <FormField label="Sobrenome" error={formState.errors.lastName?.message as any}>
                    <Input {...register("lastName")} />
                  </FormField>
                  <FormField label="Nome de exibição" hint="Como aparece no PDV/Backoffice" error={formState.errors.displayName?.message as any}>
                    <Input {...register("displayName")} />
                  </FormField>
                  <FormField label="Usuário (login)" error={formState.errors.username?.message as any}>
                    <Input {...register("username")} />
                  </FormField>
                  <FormField label="Telefone" error={formState.errors.phone?.message as any}>
                    <Input {...register("phone")} />
                  </FormField>
                  <FormField label="CPF" error={formState.errors.cpf?.message as any}>
                    <Input {...register("cpf")} />
                  </FormField>
                  <FormField label="Cargo" error={formState.errors.jobTitle?.message as any}>
                    <Input {...register("jobTitle")} />
                  </FormField>
                  <FormField label="Departamento" error={formState.errors.department?.message as any}>
                    <Input {...register("department")} />
                  </FormField>
                  <FormField label="Status" error={formState.errors.status?.message as any}>
                    <select
                      {...register("status")}
                      className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none"
                    >
                      <option value="active">Ativo</option>
                      <option value="inactive">Inativo</option>
                      <option value="blocked">Bloqueado</option>
                    </select>
                  </FormField>
                </FormGrid>

                <div className="mt-4 grid gap-3 md:grid-cols-2">
                  <label className="flex items-center justify-between rounded-2xl border border-black/[0.06] bg-white p-4">
                    <div>
                      <div className="font-medium text-foreground">Acesso ao PDV</div>
                      <div className="text-xs text-muted-foreground">Permite operar caixa e vendas</div>
                    </div>
                    <input type="checkbox" className="h-4 w-4" {...register("isPdvUser")} />
                  </label>
                  <label className="flex items-center justify-between rounded-2xl border border-black/[0.06] bg-white p-4">
                    <div>
                      <div className="font-medium text-foreground">Acesso ao Backoffice</div>
                      <div className="text-xs text-muted-foreground">Permite acessar rotinas administrativas</div>
                    </div>
                    <input type="checkbox" className="h-4 w-4" {...register("isBackofficeUser")} />
                  </label>
                </div>
              </SecondScreenCard>

              <SecondScreenCard title="Vendedor" description="Regras comerciais usadas em vendas (comissão e metas).">
                <FormGrid>
                  <FormField label="Comissão (%)" hint="0 a 100" error={formState.errors.commissionPercent?.message as any}>
                    <Input type="number" step="0.0001" {...register("commissionPercent")} />
                  </FormField>
                  <FormField label="Meta mensal (R$)" error={formState.errors.monthlyGoalAmount?.message as any}>
                    <Input type="number" step="0.01" {...register("monthlyGoalAmount")} />
                  </FormField>
                  <FormField label="Observações" error={formState.errors.sellerNotes?.message as any}>
                    <Input {...register("sellerNotes")} />
                  </FormField>
                </FormGrid>
              </SecondScreenCard>

              <SecondScreenCard title="Grupos" description="Permissões são herdadas a partir dos grupos vinculados.">
                {groups.loading ? (
                  <div className="text-sm text-muted-foreground">Carregando grupos...</div>
                ) : profiles.length === 0 ? (
                  <div className="text-sm text-muted-foreground">Nenhum grupo ativo disponível.</div>
                ) : (
                  <div className="grid gap-2 md:grid-cols-2">
                    {profiles.map((p) => {
                      const checked = selectedProfileIds.includes(p.id);
                      return (
                        <button
                          key={p.id}
                          type="button"
                          onClick={() => {
                            const next = checked
                              ? selectedProfileIds.filter((x) => x !== p.id)
                              : selectedProfileIds.concat([p.id]);
                            setValue("profileIds", next, { shouldDirty: true });
                          }}
                          className={
                            checked
                              ? "rounded-2xl border border-primary/25 bg-primary/5 p-4 text-left"
                              : "rounded-2xl border border-black/[0.06] bg-white p-4 text-left"
                          }
                        >
                          <div className="flex items-center justify-between gap-3">
                            <div className="min-w-0">
                              <div className="font-medium text-foreground truncate">{p.name}</div>
                              <div className="text-xs text-muted-foreground truncate">{p.id}</div>
                            </div>
                            <div
                              className={
                                checked
                                  ? "h-7 px-3 rounded-full bg-primary/12 text-primary text-xs font-semibold grid place-items-center"
                                  : "h-7 px-3 rounded-full bg-muted text-muted-foreground text-xs font-medium grid place-items-center"
                              }
                            >
                              {checked ? "Vinculado" : "—"}
                            </div>
                          </div>
                        </button>
                      );
                    })}
                  </div>
                )}
              </SecondScreenCard>

              <StickyFooterActions>
                <Button variant="outline" type="button" onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}`)}>
                  Cancelar
                </Button>
                <Button className="h-10 rounded-xl" disabled={saving || user.loading} type="submit">
                  {saving ? "Salvando..." : "Salvar"}
                </Button>
              </StickyFooterActions>
            </form>
          ),
          "perfil-tipo": (
            <RoleSelectionTab userId={id} onRoleSelected={(roleId) => setActiveTab("permissoes")} />
          ),
          "permissoes": (
            <UserPermissionsTab userId={id} />
          ),
        }}
      />
    </SecondScreenLayout>
  );
}
