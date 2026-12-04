"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { createRegistryAdapter, type RegistryEntityStatus } from "@/features/registry/adapters";
import { toast } from "sonner";
import { clienteDataSchema, type ClienteDataValues } from "@/features/registry/entities/clientes/schemas";
import { getFieldAccess, type FieldAccessMode } from "@/features/registry/security/policyEngine";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { TextField } from "@/components/registry/fields/TextField";
import { DocumentField } from "@/components/registry/fields/DocumentField";
import { DateField } from "@/components/registry/fields/DateField";
import { SelectField } from "@/components/registry/fields/SelectField";
import { AddressBlock } from "@/components/registry/fields/AddressBlock";
import { ContactBlock } from "@/components/registry/fields/ContactBlock";
import { TagInput } from "@/components/registry/fields/TagInput";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { Button } from "@/components/ui/button";
import { usePermissions } from "@/hooks/usePermissions";
import { PermissionBadge } from "@/components/registry/security/PermissionBadge";
import { RestrictedHint } from "@/components/registry/security/RestrictedHint";

const genderOptions = [
  { value: "feminino", label: "Feminino" },
  { value: "masculino", label: "Masculino" },
  { value: "outro", label: "Outro" }
];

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

export default function ClientesCreatePage() {
  const router = useRouter();
  const adapter = useMemo(
    () => createRegistryAdapter<ClienteDataValues>("clientes"),
    []
  );

  const [saving, setSaving] = useState(false);
  const [codeLoading, setCodeLoading] = useState(false);

  const form = useForm<ClienteDataValues>({
    resolver: zodResolver(clienteDataSchema),
    defaultValues: {
      code: "",
      name: "",
      document: "",
      rg: "",
      contact: {
        name: "",
        phone: "",
        email: ""
      },
      address: {
        cep: "",
        street: "",
        number: "",
        complement: "",
        neighborhood: "",
        city: "",
        state: ""
      },
      gender: undefined,
      birthDate: undefined,
      tags: [],
      notes: ""
    }
  });

  const { register, control, handleSubmit, formState, setValue, watch } = form;
  const notesValue = watch("notes");
  const birthDateValue = watch("birthDate");

  const { can } = usePermissions();
  const canCreate = can("customers.create");
  const nameAccess: { mode: FieldAccessMode; reason?: string } = { mode: "edit" };
  const documentAccess: { mode: FieldAccessMode; reason?: string } = { mode: "edit" };

  useEffect(() => {
    let alive = true;
    setCodeLoading(true);
    (async () => {
      try {
        const res = await adapter.list({ page: 1, pageSize: 200 });
        const existing = (res.items ?? []).map((it) => it.data?.code ?? "");
        const next = nextSequentialCode(existing);
        if (!alive) return;
        setValue("code", next, { shouldValidate: true, shouldDirty: false });
      } catch {
        const next = "1";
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

  const onSubmit = async (values: ClienteDataValues) => {
    if (!canCreate) return;
    setSaving(true);
    try {
      const created = await adapter.create({
        data: values,
        status: "active" as RegistryEntityStatus,
        notes: values.notes ?? ""
      });
      toast.success("Cliente cadastrado com sucesso!");
      router.push(`/cadastros/clientes/${created.id}`);
    } catch (err: any) {
      if (err?.status === 409 || err?.message?.includes("CPF") || err?.message?.includes("já cadastrado")) {
        toast.error("Conflito de Cadastro (409)", {
          description: "Já existe um cliente cadastrado com este CPF/CNPJ."
        });
      } else {
        toast.error("Erro ao cadastrar cliente", {
          description: err?.message || "Verifique os dados e tente novamente."
        });
      }
    } finally {
      setSaving(false);
    }
  };

  const onInvalid = (errors: any) => {
    console.warn("Validação do formulário de cliente falhou:", errors);
    const errorMessages = Object.entries(errors)
      .map(([k, v]: [string, any]) => v?.message || `${k} inválido`)
      .filter(Boolean);
    
    toast.error("Verifique os campos do formulário", {
      description: errorMessages[0] || "Existem campos obrigatórios não preenchidos ou inválidos."
    });
  };

  const codeValue = watch("code");

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Novo cliente"
          subtitle="Cadastre um novo cliente para começar atendimentos, vendas e ordens de serviço."
          actions={
            <RegistryActionsBar
              onBack={() => router.push("/cadastros/clientes")}
              onSave={canCreate ? () => handleSubmit(onSubmit, onInvalid)() : undefined}
              isSaving={saving}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros/clientes" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Novo" }
          ]}
        />
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push("/cadastros/clientes")}>
            Cancelar
          </Button>
          <span className="text-xs text-muted-foreground">Use “Salvar” no topo.</span>
        </div>
      }
    >
      <div className="mb-3 flex flex-wrap items-center gap-2">
        {!canCreate ? <PermissionBadge kind="readonly">Sem permissão para criar</PermissionBadge> : null}
      </div>

      <form onSubmit={handleSubmit(onSubmit)}>
        <div className="space-y-4">
          <RegistrySectionCard title="Dados do cliente" description="Preencha tudo em uma única etapa.">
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

              <div>
                <TextField
                  name="name"
                  label="Nome"
                  register={register}
                  errors={formState.errors}
                  placeholder="Nome completo"
                  disabled={false}
                  required={true}
                />
              </div>

              <div>
                <DocumentField
                  name="document"
                  label="CPF / CNPJ"
                  control={control}
                  errors={formState.errors}
                  placeholder="000.000.000-00"
                  required={true}
                />
                {documentAccess.mode === "approval_required" ? (
                  <PermissionBadge kind="approval">Documento sensível</PermissionBadge>
                ) : null}
              </div>

              <div>
                <TextField
                  name="rg"
                  label="RG"
                  register={register}
                  errors={formState.errors}
                  placeholder="Registro Geral (somente números)"
                />
              </div>

              <SelectField
                name="gender"
                label="Gênero"
                register={register}
                errors={formState.errors}
                placeholder="Selecione"
                options={genderOptions}
              />
              <DateField
                name="birthDate"
                label="Data de nascimento"
                register={register}
                errors={formState.errors}
                value={birthDateValue}
                showAge={true}
              />

              <TagInput
                name="tags"
                label="Tags"
                control={control}
                errors={formState.errors}
              />
            </RegistryFormGrid>
          </RegistrySectionCard>

          <RegistrySectionCard title="Contato">
            <ContactBlock prefix="contact" register={register} control={control} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistrySectionCard title="Endereço">
            <AddressBlock prefix="address" register={register} setValue={setValue} errors={formState.errors} />
          </RegistrySectionCard>

          <RegistryNotesPanel
            title="Notas"
            value={notesValue ?? ""}
            onChange={(next) => setValue("notes", next, { shouldValidate: true })}
            placeholder="Escreva observações internas..."
          />

          <RegistryAttachmentsPanel attachments={[]} title="Anexos (somente após salvar)" />
        </div>
      </form>
    </RegistryPageLayout>
  );
}

