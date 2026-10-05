"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import { getMockClienteRecordById } from "@/features/registry/entities/clientes/mocks";
import { clienteDataSchema, type ClienteDataValues } from "@/features/registry/entities/clientes/schemas";
import { clientesTabs } from "@/features/registry/entities/clientes/definitions";
import type { ClienteData } from "@/features/registry/entities/clientes/types";
import { getFieldAccess, requiresApprovalForChangedFields, type FieldAccessMode } from "@/features/registry/security/policyEngine";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryStatusCard } from "@/components/registry/RegistryStatusCard";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { TextField } from "@/components/registry/fields/TextField";
import { DocumentField } from "@/components/registry/fields/DocumentField";
import { PhoneField } from "@/components/registry/fields/PhoneField";
import { EmailField } from "@/components/registry/fields/EmailField";
import { DateField } from "@/components/registry/fields/DateField";
import { SelectField } from "@/components/registry/fields/SelectField";
import { TagInput } from "@/components/registry/fields/TagInput";
import { AddressBlock } from "@/components/registry/fields/AddressBlock";
import { ContactBlock } from "@/components/registry/fields/ContactBlock";
import { RegistryRelatedDataPanel } from "@/components/registry/RegistryRelatedDataPanel";
import { Button } from "@/components/ui/button";
import { usePermissions } from "@/hooks/usePermissions";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { toast } from "sonner";
import { PermissionBadge } from "@/components/registry/security/PermissionBadge";
import { RestrictedHint } from "@/components/registry/security/RestrictedHint";

function titleFromEntity() {
  return "Clientes";
}

const genderOptions = [
  { value: "feminino", label: "Feminino" },
  { value: "masculino", label: "Masculino" },
  { value: "outro", label: "Outro" }
];

export default function ClientesEditPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";
  const { can } = usePermissions();

  const adapter = useMemo(
    () => createRegistryAdapter<ClienteData>("clientes"),
    []
  );

  const [record, setRecord] = useState<RegistryRecord<ClienteData> | null>(null);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [infoMessage, setInfoMessage] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<string>(clientesTabs[0]?.id ?? "general");

  const form = useForm<ClienteDataValues>({
    resolver: zodResolver(clienteDataSchema),
    defaultValues: {
      code: "",
      name: "",
      document: "",
      contact: { name: "", phone: "", email: "" },
      address: { cep: "", street: "", number: "", complement: "", neighborhood: "", city: "", state: "" },
      gender: undefined,
      birthDate: undefined,
      tags: [],
      notes: ""
    }
  });

  const { register, control, handleSubmit, formState, setValue, reset, watch } = form;
  const notesValue = watch("notes");
  const allValues = watch();

  const customerCtx = useMemo(
    () => ({
      customerId: record?.id,
      customerBranchId: record?.branchName,
      customerStatus: record?.status
    }),
    [record]
  );

  const canDelete = can("customers.delete");
  const canSave = can("customers.edit");
  const canApproveSensitive = can("customers.approve_sensitive_changes");

  const nameAccess: { mode: FieldAccessMode; reason?: string } = { mode: "edit" };
  const documentAccess: { mode: FieldAccessMode; reason?: string } = { mode: "edit" };
  const codeAccess: { mode: FieldAccessMode; reason?: string } = { mode: "edit" };

  const visibleTabs = useMemo(() => {
    return clientesTabs;
  }, []);

  useEffect(() => {
    if (!id) return;
    let alive = true;
    setLoading(true);
    setError(null);

    adapter
      .getById(id)
      .then((r) => {
        if (!alive) return;
        setRecord(r);
        reset(r.data);
        setActiveTab("general");
      })
      .catch(() => {
        const mock = getMockClienteRecordById(id);
        if (!alive) return;
        setRecord(mock);
        if (mock?.data) reset(mock.data);
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, id, reset]);

  const panels = useMemo(() => {
    return {
      general: (
        <RegistrySectionCard title="Dados do cliente">
          <RegistryFormGrid>
            {codeAccess.mode !== "hidden" ? (
              <div>
                <TextField
                  name="code"
                  label="Código"
                  register={register}
                  errors={formState.errors}
                  placeholder="CLI-0001"
                  disabled={codeAccess.mode !== "edit"}
                />
                {codeAccess.mode !== "edit" ? <RestrictedHint message={codeAccess.reason ?? "Campo protegido"} /> : null}
              </div>
            ) : null}
            {nameAccess.mode !== "hidden" ? (
              <div>
                <TextField
                  name="name"
                  label="Nome"
                  register={register}
                  errors={formState.errors}
                  placeholder="Nome completo"
                  disabled={nameAccess.mode !== "edit" && nameAccess.mode !== "edit_with_justification"}
                />
                {nameAccess.mode === "approval_required" ? (
                  <PermissionBadge kind="approval">Alteração exige aprovação</PermissionBadge>
                ) : null}
                {nameAccess.mode !== "edit" && nameAccess.mode !== "edit_with_justification" ? (
                  <RestrictedHint message={nameAccess.reason ?? "Campo protegido"} />
                ) : null}
              </div>
            ) : null}
            {documentAccess.mode !== "hidden" ? (
              <div>
                {documentAccess.mode === "masked" && record ? (
                  <div className="space-y-1">
                    <label className="block text-sm font-medium text-foreground">CPF / CNPJ</label>
                    <div className="h-10 rounded-lg border border-input bg-card px-3 py-2 text-sm text-muted-foreground">
                      ***.***.***-**
                    </div>
                  </div>
                ) : (
                  <DocumentField
                    name="document"
                    label="CPF / CNPJ"
                    control={control}
                    errors={formState.errors}
                  />
                )}
                {documentAccess.mode === "approval_required" ? (
                  <PermissionBadge kind="approval">Documento exige aprovação</PermissionBadge>
                ) : null}
              </div>
            ) : null}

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
            />
            <TagInput
              name="tags"
              label="Tags"
              control={control}
              errors={formState.errors}
            />
          </RegistryFormGrid>
        </RegistrySectionCard>
      ),

      contact: (
        <RegistrySectionCard title="Contato">
          <ContactBlock prefix="contact" register={register} control={control} errors={formState.errors} />
        </RegistrySectionCard>
      ),

      addresses: (
        <RegistrySectionCard title="Endereços">
          <AddressBlock prefix="address" register={register} errors={formState.errors} />
        </RegistrySectionCard>
      ),

      commercial: (
        <RegistrySectionCard title="Comercial (mock)">
          <div className="text-sm text-muted-foreground">Área comercial ainda será implementada.</div>
        </RegistrySectionCard>
      ),

      fiscal: (
        <RegistrySectionCard title="Fiscal (mock)">
          <div className="text-sm text-muted-foreground">Área fiscal ainda será implementada.</div>
        </RegistrySectionCard>
      ),

      technical: (
        <RegistrySectionCard title="Técnico (mock)">
          <div className="text-sm text-muted-foreground">Área técnica ainda será implementada.</div>
        </RegistrySectionCard>
      ),

      history: <RegistryAuditPanel entries={record?.audit ?? []} />,

      attachments: (
        <RegistryAttachmentsPanel
          attachments={record?.attachments ?? []}
          onUpload={async (file) => {
            if (!record) return;
            const updated = await adapter.uploadAttachment({
              id: record.id,
              file,
              auditNote: "Upload de anexo (clientes) - editar"
            });
            setRecord(updated);
          }}
        />
      ),

      notes: (
        <RegistryNotesPanel
          title="Notas"
          value={notesValue ?? ""}
          onChange={(next) => setValue("notes", next, { shouldValidate: true })}
          placeholder="Notas internas..."
        />
      ),

      related: (
        <RegistryRelatedDataPanel>
          <pre className="whitespace-pre-wrap rounded-lg border border-border/60 bg-background/30 p-3 text-xs text-muted-foreground">
            {JSON.stringify(record?.related ?? null, null, 2)}
          </pre>
        </RegistryRelatedDataPanel>
      )
    };
  }, [
    codeAccess.mode,
    codeAccess.reason,
    adapter,
    control,
    documentAccess.mode,
    formState.errors,
    nameAccess.mode,
    nameAccess.reason,
    notesValue,
    record,
    register,
    setValue
  ]);

  const onSubmit = async (values: ClienteDataValues) => {
    if (!record) return;
    setInfoMessage(null);
    setSaving(true);
    setError(null);
    try {
      const changedFields: string[] = [];
      if (values.name !== record.data.name) changedFields.push("name");
      if (values.document !== record.data.document) changedFields.push("document");
      if (values.code !== record.data.code) changedFields.push("code");
      if (values.notes !== record.data.notes) changedFields.push("notes");

      const hasSensitiveChanges = requiresApprovalForChangedFields(changedFields);
      if (hasSensitiveChanges && !canApproveSensitive) {
        const res = await fetch(`/api/cadastros/clientes/${record.id}/change-requests`, {
          method: "POST",
          headers: {
            "Content-Type": "application/json"
          },
          body: JSON.stringify({
            reason: "Solicitação de alteração sensível via tela de edição",
            changedFields,
            before: record.data,
            after: values
          })
        });
        if (!res.ok) {
          const body = await res.json().catch(() => ({}));
          throw new Error(body?.message ?? "Falha ao solicitar aprovação");
        }
        setInfoMessage("Alteração sensível enviada para aprovação. Nenhum dado crítico foi aplicado diretamente.");
        return;
      }

      const updated = await adapter.update({
        id: record.id,
        version: record.version,
        data: values,
        status: record.status,
        notes: values.notes ?? "",
        branchName: record.branchName,
        auditNote: "Save (clientes)",
        changedFields
      });
      setRecord(updated);
      router.push(`/cadastros/clientes/${record.id}`);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erro ao salvar");
    } finally {
      setSaving(false);
    }
  };

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title={`Editar cliente`}
          subtitle={loading ? "Carregando..." : "Formulário com concorrência otimista e painéis premium."}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros/clientes" },
            { label: "Clientes" },
            { label: "Editar" }
          ]}
        />
      }
      statusCard={
        record ? (
          <RegistryStatusCard
            code={record.data.code}
            status={record.status}
            createdAt={record.createdAt}
            updatedAt={record.updatedAt}
            branchName={record.branchName}
          />
        ) : undefined
      }
      actionsBar={
        <RegistryActionsBar
          onBack={() => router.push(`/cadastros/clientes/${id}`)}
          onSave={canSave ? () => handleSubmit(onSubmit)() : undefined}
          isSaving={saving}
          onDelete={
            record && canDelete
              ? () => setShowDeleteConfirm(true)
              : undefined
          }
          isDeleting={isDeleting}
        />
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push(`/cadastros/clientes/${id}`)}>
            Cancelar
          </Button>
          <span className="text-xs text-muted-foreground">Salvar usa `version` do registro.</span>
        </div>
      }
    >
      <div className="mb-3 flex flex-wrap items-center gap-2">
        {canSave ? null : <PermissionBadge kind="readonly">Somente leitura</PermissionBadge>}
        {!canApproveSensitive ? (
          <PermissionBadge kind="approval">Sem poder de aprovação sensível</PermissionBadge>
        ) : null}
      </div>

      {infoMessage ? (
        <div className="mb-4 rounded-xl border border-amber-400/50 bg-amber-500/10 p-4 text-sm text-amber-800 dark:text-amber-300">
          {infoMessage}
        </div>
      ) : null}

      {error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {error}
        </div>
      ) : null}

      <RegistryTabs items={visibleTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />

      {/* Modal de Confirmação de Exclusão */}
      <Dialog
        open={showDeleteConfirm}
        onOpenChange={(open) => {
          if (!open && !isDeleting) setShowDeleteConfirm(false);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-destructive font-semibold">Excluir Cliente</DialogTitle>
            <DialogDescription className="text-sm text-muted-foreground pt-2">
              Tem certeza de que deseja excluir o cliente{" "}
              <strong className="text-foreground">{record?.data?.name}</strong>? Esta ação
              removerá o cliente do sistema.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="mt-4 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              disabled={isDeleting}
              onClick={() => setShowDeleteConfirm(false)}
            >
              Cancelar
            </Button>
            <Button
              variant="destructive"
              disabled={isDeleting}
              onClick={async () => {
                if (!record || isDeleting) return;
                setIsDeleting(true);
                try {
                  await adapter.remove(record.id);
                  toast.success("Cliente excluído com sucesso");
                  router.push("/cadastros/clientes");
                } catch (err: any) {
                  toast.error("Falha ao excluir cliente", {
                    description: err?.message ?? "Você não possui permissão ou ocorreu um erro."
                  });
                  setIsDeleting(false);
                  setShowDeleteConfirm(false);
                }
              }}
            >
              {isDeleting ? "Excluindo..." : "Sim, excluir cliente"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}

