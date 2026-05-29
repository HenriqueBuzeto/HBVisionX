"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";

import { createRegistryAdapter, type RegistryEntityStatus, type RegistryListResponse } from "@/features/registry/adapters";
import { medicoDataSchema, type MedicoDataValues } from "@/features/registry/entities/medicos/schemas";
import type { MedicoData } from "@/features/registry/entities/medicos/types";
import { mockMedicos } from "@/features/registry/entities/medicos/mocks";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { TextField } from "@/components/registry/fields/TextField";
import { PhoneField } from "@/components/registry/fields/PhoneField";
import { DocumentField } from "@/components/registry/fields/DocumentField";
import { SelectField } from "@/components/registry/fields/SelectField";
import { AddressBlock } from "@/components/registry/fields/AddressBlock";
import { TagInput } from "@/components/registry/fields/TagInput";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { Button } from "@/components/ui/button";

const ufOptions = [
  "AC",
  "AL",
  "AP",
  "AM",
  "BA",
  "CE",
  "DF",
  "ES",
  "GO",
  "MA",
  "MT",
  "MS",
  "MG",
  "PA",
  "PB",
  "PR",
  "PE",
  "PI",
  "RJ",
  "RN",
  "RS",
  "RO",
  "RR",
  "SC",
  "SP",
  "SE",
  "TO"
].map((uf) => ({ value: uf, label: uf }));

function extractNumericCode(code: string) {
  const digits = (code ?? "").toString().replace(/\D/g, "");
  if (!digits) return null;
  const n = Number.parseInt(digits, 10);
  return Number.isFinite(n) && n > 0 ? n : null;
}

function nextSequentialCode(existingCodes: string[]) {
  const set = new Set<number>();
  for (const c of existingCodes) {
    const n = extractNumericCode(c);
    if (n != null) set.add(n);
  }
  let candidate = 1;
  while (set.has(candidate)) candidate += 1;
  return String(candidate);
}

export default function MedicosCreatePage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<MedicoData>("medicos"), []);

  const [saving, setSaving] = useState(false);
  const [codeLoading, setCodeLoading] = useState(false);

  const form = useForm<MedicoDataValues>({
    resolver: zodResolver(medicoDataSchema),
    defaultValues: {
      code: "",
      name: "",
      crm: "",
      crmUf: "SP",
      specialty: "",
      phone: "",
      cpf: "",
      email: "",
      address: {
        cep: "",
        street: "",
        number: "",
        complement: "",
        neighborhood: "",
        city: "",
        state: ""
      },
      tags: [],
      notes: ""
    }
  });

  const { register, control, handleSubmit, formState, setValue, watch } = form;
  const codeValue = watch("code");

  useEffect(() => {
    let alive = true;
    setCodeLoading(true);

    (async () => {
      try {
        const res = (await adapter.list({ page: 1, pageSize: 200 })) as RegistryListResponse<MedicoData>;
        const existing = (res.items ?? []).map((it) => it.data?.code ?? "");
        const next = nextSequentialCode(existing);
        if (!alive) return;
        setValue("code", next, { shouldValidate: true, shouldDirty: false });
      } catch {
        const existing = (mockMedicos ?? []).map((it) => it.data?.code ?? "");
        const next = nextSequentialCode(existing);
        if (!alive) return;
        setValue("code", next, { shouldValidate: true, shouldDirty: false });
      } finally {
        if (!alive) return;
        setCodeLoading(false);
      }
    })();

    return () => {
      alive = false;
    };
  }, [adapter, setValue]);

  const onSubmit = async (values: MedicoDataValues) => {
    setSaving(true);
    try {
      const created = await adapter.create({
        data: values as any,
        status: "active" as RegistryEntityStatus,
        notes: values.notes ?? ""
      });
      router.push(`/cadastros/medicos/${created.id}`);
    } finally {
      setSaving(false);
    }
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Novo médico"
          subtitle="Cadastre médicos com CRM, UF e especialidade."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/cadastros/medicos")}
              onSave={() => handleSubmit(onSubmit)()}
              isSaving={saving}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Médicos", href: "/cadastros/medicos" },
            { label: "Novo" }
          ]}
        />
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push("/cadastros/medicos")}>
            Cancelar
          </Button>
          <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
        </div>
      }
    >
      <form onSubmit={handleSubmit(onSubmit)}>
        <div className="space-y-4">
          <RegistrySectionCard title="Dados do médico" description="Identificação, CRM e especialidade.">
            <RegistryFormGrid>
              <div className="space-y-1">
                <label className="block text-sm font-medium text-foreground">Código</label>
                <input
                  value={codeLoading ? "Gerando..." : codeValue ?? ""}
                  readOnly
                  className="h-10 w-full rounded-lg border border-input bg-card px-3 py-2 text-sm text-foreground shadow-sm opacity-90"
                />
                <input type="hidden" {...register("code")} />
              </div>

              <TextField<MedicoDataValues>
                name="name"
                label="Nome"
                register={register}
                errors={formState.errors}
                placeholder="Nome completo"
              />

              <TextField<MedicoDataValues>
                name="crm"
                label="CRM"
                register={register}
                errors={formState.errors}
                placeholder="Número do CRM"
              />

              <SelectField<MedicoDataValues>
                name="crmUf"
                label="UF do CRM"
                register={register}
                errors={formState.errors}
                placeholder="Selecione"
                options={ufOptions}
              />

              <TextField<MedicoDataValues>
                name="specialty"
                label="Especialidade"
                register={register}
                errors={formState.errors}
                placeholder="Ex.: Oftalmologia"
              />

              <PhoneField<MedicoDataValues>
                name="phone"
                label="Telefone"
                control={control}
                errors={formState.errors}
              />

              <DocumentField<MedicoDataValues>
                name="cpf"
                label="CPF (opcional)"
                control={control}
                errors={formState.errors}
                documentType="cpf"
              />

              <TextField<MedicoDataValues>
                name="email"
                label="E-mail (opcional)"
                register={register}
                errors={formState.errors}
                placeholder="nome@exemplo.com"
                autoComplete="email"
              />

              <TagInput name={"tags" as any} label="Tags" control={control as any} errors={formState.errors as any} />
            </RegistryFormGrid>
          </RegistrySectionCard>

          <RegistrySectionCard title="Endereço (opcional)">
            <AddressBlock prefix="address" register={register} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistryNotesPanel
            title="Observações"
            value={watch("notes") ?? ""}
            onChange={(next) => setValue("notes", next, { shouldValidate: true })}
            placeholder="Preferências de contato, indicações, etc."
          />

          <RegistryAttachmentsPanel attachments={[]} title="Anexos (somente após salvar)" />
        </div>
      </form>
    </RegistryPageLayout>
  );
}
