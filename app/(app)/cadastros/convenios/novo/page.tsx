"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";

import { createRegistryAdapter, type RegistryEntityStatus, type RegistryListResponse } from "@/features/registry/adapters";
import { convenioDataSchema, type ConvenioDataValues } from "@/features/registry/entities/convenios/schemas";
import type { ConvenioData } from "@/features/registry/entities/convenios/types";
import { mockConvenios } from "@/features/registry/entities/convenios/mocks";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { TextField } from "@/components/registry/fields/TextField";
import { PhoneField } from "@/components/registry/fields/PhoneField";
import { AddressBlock } from "@/components/registry/fields/AddressBlock";
import { ContactBlock } from "@/components/registry/fields/ContactBlock";
import { TagInput } from "@/components/registry/fields/TagInput";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { Button } from "@/components/ui/button";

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

export default function ConveniosCreatePage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<ConvenioData>("convenios"), []);

  const [saving, setSaving] = useState(false);
  const [codeLoading, setCodeLoading] = useState(false);

  const form = useForm<ConvenioDataValues>({
    resolver: zodResolver(convenioDataSchema),
    defaultValues: {
      code: "",
      name: "",
      phone: "",
      email: "",
      contact: { name: "", phone: "", email: "" },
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
        const res = (await adapter.list({ page: 1, pageSize: 200 })) as RegistryListResponse<ConvenioData>;
        const existing = (res.items ?? []).map((it) => it.data?.code ?? "");
        const next = nextSequentialCode(existing);
        if (!alive) return;
        setValue("code", next, { shouldValidate: true, shouldDirty: false });
      } catch {
        const existing = (mockConvenios ?? []).map((it) => it.data?.code ?? "");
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

  const onSubmit = async (values: ConvenioDataValues) => {
    setSaving(true);
    try {
      const created = await adapter.create({
        data: values as any,
        status: "active" as RegistryEntityStatus,
        notes: values.notes ?? ""
      });
      router.push(`/cadastros/convenios/${created.id}`);
    } finally {
      setSaving(false);
    }
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Novo convênio"
          subtitle="Cadastre convênios com dados de contato e regras." 
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/cadastros/convenios")}
              onSave={() => handleSubmit(onSubmit)()}
              isSaving={saving}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Convênios", href: "/cadastros/convenios" },
            { label: "Novo" }
          ]}
        />
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push("/cadastros/convenios")}>
            Cancelar
          </Button>
          <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
        </div>
      }
    >
      <form onSubmit={handleSubmit(onSubmit)}>
        <div className="space-y-4">
          <RegistrySectionCard title="Dados do convênio" description="Identificação e canais principais.">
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

              <TextField<ConvenioDataValues>
                name="name"
                label="Nome"
                register={register}
                errors={formState.errors}
                placeholder="Nome do convênio"
              />

              <PhoneField<ConvenioDataValues>
                name="phone"
                label="Telefone"
                control={control}
                errors={formState.errors}
              />

              <TextField<ConvenioDataValues>
                name="email"
                label="E-mail (opcional)"
                register={register}
                errors={formState.errors}
                placeholder="contato@convenio.com"
                autoComplete="email"
              />

              <TagInput name={"tags" as any} label="Tags" control={control as any} errors={formState.errors as any} />
            </RegistryFormGrid>
          </RegistrySectionCard>

          <RegistrySectionCard title="Contato (opcional)">
            <ContactBlock prefix="contact" register={register} control={control} errors={formState.errors} title="Contato" />
          </RegistrySectionCard>

          <RegistrySectionCard title="Endereço (opcional)">
            <AddressBlock prefix="address" register={register} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistryNotesPanel
            title="Observações"
            value={watch("notes") ?? ""}
            onChange={(next) => setValue("notes", next, { shouldValidate: true })}
            placeholder="Regras internas, autorizações, prazos, etc."
          />

          <RegistryAttachmentsPanel attachments={[]} title="Anexos (somente após salvar)" />
        </div>
      </form>
    </RegistryPageLayout>
  );
}
