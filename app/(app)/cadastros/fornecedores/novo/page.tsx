"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";

import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";

import { createRegistryAdapter, type RegistryEntityStatus, type RegistryListResponse } from "@/features/registry/adapters";
import { fornecedorDataSchema, type FornecedorDataValues } from "@/features/registry/entities/fornecedores/schemas";
import type { FornecedorData } from "@/features/registry/entities/fornecedores/types";
import { mockFornecedores } from "@/features/registry/entities/fornecedores/mocks";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { TextField } from "@/components/registry/fields/TextField";
import { DocumentField } from "@/components/registry/fields/DocumentField";
import { ToggleField } from "@/components/registry/fields/ToggleField";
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

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

export default function FornecedoresCreatePage() {
  const router = useRouter();
  const adapter = useMemo(() => createRegistryAdapter<FornecedorData>("fornecedores"), []);

  const [saving, setSaving] = useState(false);
  const [codeLoading, setCodeLoading] = useState(false);

  const form = useForm<FornecedorDataValues>({
    resolver: zodResolver(fornecedorDataSchema),
    defaultValues: {
      code: "",
      name: "",
      tags: [],
      notes: "",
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
      fiscal: {
        razaoSocial: "",
        nomeFantasia: "",
        cnpj: "",
        ie: "",
        ieIsento: false,
        im: "",
        regimeTributario: ""
      },
      financeiro: {
        prazoPagamentoDias: undefined,
        banco: "",
        agencia: "",
        conta: "",
        pixChave: ""
      }
    }
  });

  const { register, control, handleSubmit, formState, setValue, watch } = form;
  const codeValue = watch("code");
  const ieIsento = watch("fiscal.ieIsento");

  useEffect(() => {
    let alive = true;
    setCodeLoading(true);

    (async () => {
      try {
        const res = (await adapter.list({ page: 1, pageSize: 200 })) as RegistryListResponse<FornecedorData>;
        const existing = (res.items ?? []).map((it) => it.data?.code ?? "");
        const next = nextSequentialCode(existing);
        if (!alive) return;
        setValue("code", next, { shouldValidate: true, shouldDirty: false });
      } catch {
        const existing = (mockFornecedores ?? []).map((it) => it.data?.code ?? "");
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

  const onSubmit = async (values: FornecedorDataValues) => {
    setSaving(true);
    try {
      const normalized: FornecedorDataValues = {
        ...values,
        fiscal: {
          ...values.fiscal,
          cnpj: onlyDigits(values.fiscal.cnpj ?? ""),
          ie: values.fiscal.ieIsento ? "" : onlyDigits(values.fiscal.ie ?? ""),
          im: onlyDigits(values.fiscal.im ?? "")
        }
      };

      const created = await adapter.create({
        data: normalized as any,
        status: "active" as RegistryEntityStatus,
        notes: normalized.notes ?? ""
      });
      router.push(`/cadastros/fornecedores/${created.id}`);
    } finally {
      setSaving(false);
    }
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Novo fornecedor"
          subtitle="Cadastre fornecedores com dados fiscais e condições comerciais."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/cadastros/fornecedores")}
              onSave={() => handleSubmit(onSubmit)()}
              isSaving={saving}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Fornecedores", href: "/cadastros/fornecedores" },
            { label: "Novo" }
          ]}
        />
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push("/cadastros/fornecedores")}>
            Cancelar
          </Button>
          <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
        </div>
      }
    >
      <form onSubmit={handleSubmit(onSubmit)}>
        <div className="space-y-4">
          <RegistrySectionCard title="Dados do fornecedor" description="Identificação e classificação." >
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

              <TextField<FornecedorDataValues>
                name="name"
                label="Nome (uso interno)"
                register={register}
                errors={formState.errors}
                placeholder="Ex.: Distribuidora XPTO"
              />

              <TagInput name={"tags" as any} label="Tags" control={control as any} errors={formState.errors as any} />
            </RegistryFormGrid>
          </RegistrySectionCard>

          <RegistrySectionCard title="Fiscal" description="Dados para NF-e/NFC-e e controle tributário." >
            <RegistryFormGrid>
              <TextField<FornecedorDataValues>
                name="fiscal.razaoSocial"
                label="Razão social"
                register={register}
                errors={formState.errors}
                placeholder="Razão social completa"
              />
              <TextField<FornecedorDataValues>
                name="fiscal.nomeFantasia"
                label="Nome fantasia"
                register={register}
                errors={formState.errors}
                placeholder="Nome fantasia"
              />

              <DocumentField<FornecedorDataValues>
                name={"fiscal.cnpj" as any}
                label="CNPJ"
                control={control as any}
                errors={formState.errors as any}
                documentType="cnpj"
                placeholder="00.000.000/0000-00"
              />

              <TextField<FornecedorDataValues>
                name={"fiscal.ie" as any}
                label="Inscrição estadual (IE)"
                register={register as any}
                errors={formState.errors as any}
                disabled={!!ieIsento}
                onChange={(e) => {
                  setValue("fiscal.ie" as any, onlyDigits((e.target as HTMLInputElement).value), { shouldValidate: true });
                }}
              />

              <ToggleField<FornecedorDataValues>
                name={"fiscal.ieIsento" as any}
                label="IE isento"
                register={register as any}
                errors={formState.errors as any}
                trueLabel="Isento"
                falseLabel="Informar IE"
              />

              <TextField<FornecedorDataValues>
                name={"fiscal.im" as any}
                label="Inscrição municipal (IM)"
                register={register as any}
                errors={formState.errors as any}
                onChange={(e) => {
                  setValue("fiscal.im" as any, onlyDigits((e.target as HTMLInputElement).value), { shouldValidate: true });
                }}
              />

              <TextField<FornecedorDataValues>
                name={"fiscal.regimeTributario" as any}
                label="Regime tributário"
                register={register as any}
                errors={formState.errors as any}
                placeholder="Simples Nacional / Presumido / Real"
              />
            </RegistryFormGrid>
          </RegistrySectionCard>

          <RegistrySectionCard title="Contato">
            <ContactBlock prefix="contact" register={register} control={control} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistrySectionCard title="Endereço">
            <AddressBlock prefix="address" register={register} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistryNotesPanel
            title="Observações"
            value={watch("notes") ?? ""}
            onChange={(next) => setValue("notes", next, { shouldValidate: true })}
            placeholder="Condições comerciais, lead time, política de devolução..."
          />

          <RegistryAttachmentsPanel attachments={[]} title="Anexos (somente após salvar)" />
        </div>
      </form>
    </RegistryPageLayout>
  );
}
