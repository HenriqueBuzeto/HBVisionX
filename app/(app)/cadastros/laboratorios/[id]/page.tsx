"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";

import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import type { LaboratorioData } from "@/features/registry/entities/laboratorios/types";
import { getMockLaboratorioRecordById } from "@/features/registry/entities/laboratorios/mocks";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ArrowLeft, Pencil } from "lucide-react";

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

function formatPhoneBR(value?: string) {
  if (!value) return "—";
  const digits = value.replace(/\D/g, "");
  if (digits.length === 11) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`;
  }
  if (digits.length === 10) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  }
  return value;
}

export default function LaboratoriosDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const adapter = useMemo(() => createRegistryAdapter<LaboratorioData>("laboratorios"), []);

  const [activeTab, setActiveTab] = useState<string>("general");
  const [record, setRecord] = useState<RegistryRecord<LaboratorioData> | null>(null);
  const [loading, setLoading] = useState(false);
  const [isEditing, setIsEditing] = useState(false);
  const [draft, setDraft] = useState<LaboratorioData | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    if (!id) return;
    let alive = true;
    setLoading(true);

    adapter
      .getById(id)
      .then((r) => {
        if (!alive) return;
        setRecord(r);
      })
      .catch(() => {
        if (!alive) return;
        setRecord(getMockLaboratorioRecordById(id));
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, id]);

  const uiTabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "general", label: "Geral" },
      { id: "attachments", label: "Anexos" },
      { id: "history", label: "Histórico" }
    ],
    []
  );

  const panels = useMemo(() => {
    const data = record?.data;
    const current = (isEditing ? draft : data) ?? data;

    return {
      general: (
        <RegistrySectionCard title="Dados do laboratório" description="Contato, e-mail e endereço.">
          {record && current ? (
            <div className="space-y-4">
              <div className="grid gap-3 lg:grid-cols-3">
                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Código</div>
                  <div className="mt-2 font-semibold text-foreground">{current.code ?? "—"}</div>
                  <div className="mt-1 text-xs text-muted-foreground">Cadastrado em {record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}</div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Laboratório</div>
                  <div className="mt-2 font-semibold text-foreground">{current.name ?? "—"}</div>
                  <div className="mt-1 text-xs text-muted-foreground">Telefone: {formatPhoneBR(current.phone)}</div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">E-mail</div>
                  <div className="mt-2 font-semibold text-foreground">{current.email?.trim() ? current.email : "—"}</div>
                  <div className="mt-1 text-xs text-muted-foreground">Contato: {current.contact?.name?.trim() ? current.contact.name : "—"}</div>
                </div>
              </div>

              <div className="grid gap-3 lg:grid-cols-2">
                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Identificação</div>
                  <div className="mt-3 grid gap-3 sm:grid-cols-2">
                    <div>
                      <div className="text-xs text-muted-foreground">Nome</div>
                      {isEditing ? (
                        <Input value={draft?.name ?? ""} onChange={(e) => draft && setDraft({ ...draft, name: e.target.value })} className="mt-1" />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{current.name ?? "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">Telefone</div>
                      {isEditing ? (
                        <Input
                          value={draft?.phone ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, phone: onlyDigits(e.target.value) });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{formatPhoneBR(current.phone)}</div>
                      )}
                    </div>
                    <div className="sm:col-span-2">
                      <div className="text-xs text-muted-foreground">E-mail</div>
                      {isEditing ? (
                        <Input
                          value={draft?.email ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, email: e.target.value });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{current.email?.trim() ? current.email : "—"}</div>
                      )}
                    </div>
                  </div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Contato (opcional)</div>
                  <div className="mt-3 grid gap-3 sm:grid-cols-2">
                    <div>
                      <div className="text-xs text-muted-foreground">Nome</div>
                      {isEditing ? (
                        <Input
                          value={draft?.contact?.name ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, contact: { ...draft.contact, name: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{current.contact?.name?.trim() ? current.contact.name : "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">Telefone</div>
                      {isEditing ? (
                        <Input
                          value={draft?.contact?.phone ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, contact: { ...draft.contact, phone: onlyDigits(e.target.value) } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">
                          {current.contact?.phone?.trim() ? formatPhoneBR(current.contact.phone) : "—"}
                        </div>
                      )}
                    </div>
                    <div className="sm:col-span-2">
                      <div className="text-xs text-muted-foreground">E-mail</div>
                      {isEditing ? (
                        <Input
                          value={draft?.contact?.email ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, contact: { ...draft.contact, email: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{current.contact?.email?.trim() ? current.contact.email : "—"}</div>
                      )}
                    </div>
                  </div>
                </div>
              </div>

              <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Endereço (opcional)</div>
                <div className="mt-3 grid gap-3 sm:grid-cols-2">
                  <div>
                    <div className="text-xs text-muted-foreground">Cidade</div>
                    {isEditing ? (
                      <Input
                        value={draft?.address?.city ?? ""}
                        onChange={(e) => {
                          if (!draft) return;
                          setDraft({ ...draft, address: { ...draft.address, city: e.target.value } });
                        }}
                        className="mt-1"
                      />
                    ) : (
                      <div className="mt-1 text-sm font-semibold text-foreground">{current.address?.city?.trim() ? current.address.city : "—"}</div>
                    )}
                  </div>
                  <div>
                    <div className="text-xs text-muted-foreground">UF</div>
                    {isEditing ? (
                      <Input
                        value={draft?.address?.state ?? ""}
                        onChange={(e) => {
                          if (!draft) return;
                          setDraft({ ...draft, address: { ...draft.address, state: e.target.value.toUpperCase().slice(0, 2) } });
                        }}
                        className="mt-1"
                      />
                    ) : (
                      <div className="mt-1 text-sm font-semibold text-foreground">{current.address?.state?.trim() ? current.address.state : "—"}</div>
                    )}
                  </div>
                </div>
              </div>
            </div>
          ) : (
            <div className="text-sm text-muted-foreground">{loading ? "Carregando..." : "—"}</div>
          )}
        </RegistrySectionCard>
      ),
      attachments: (
        <RegistryAttachmentsPanel
          attachments={record?.attachments ?? []}
          onUpload={async (file) => {
            if (!record) return;
            const updated = await adapter.uploadAttachment({ id: record.id, file, auditNote: "Upload de anexo (laboratórios)" });
            setRecord(updated);
          }}
        />
      ),
      history: <RegistryAuditPanel entries={record?.audit ?? []} />
    };
  }, [adapter, draft, isEditing, loading, record]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Detalhes do laboratório"
          subtitle={loading ? "Carregando..." : undefined}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Laboratórios", href: "/cadastros/laboratorios" }
          ]}
        />
      }
      statusCard={
        record ? (
          <div className="card-premium rounded-[20px] overflow-hidden">
            <div className="p-5">
              <div className="flex flex-wrap items-start justify-between gap-4">
                <div className="min-w-0">
                  <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                    {record.data.code}
                  </div>
                  <h2 className="mt-2 text-[1.55rem] font-bold tracking-tight text-foreground leading-tight truncate">
                    {record.data.name}
                  </h2>
                  <div className="mt-3 text-sm text-muted-foreground">Telefone: {formatPhoneBR(record.data.phone)}</div>
                </div>

                <div className="flex flex-wrap items-center justify-end gap-2">
                  <Button
                    variant="outline"
                    size="icon"
                    onClick={() => router.push("/cadastros/laboratorios")}
                    className="h-10 w-10 rounded-full border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
                    aria-label="Voltar"
                  >
                    <ArrowLeft className="h-4 w-4" />
                  </Button>

                  <Button
                    variant="outline"
                    disabled={isSaving}
                    onClick={() => {
                      if (!record) return;
                      if (!isEditing) {
                        setDraft(record.data);
                        setIsEditing(true);
                      }
                    }}
                    className="border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
                  >
                    <Pencil className="mr-2 h-4 w-4" />
                    Editar
                  </Button>

                  {isEditing ? (
                    <>
                      <Button
                        variant="outline"
                        disabled={isSaving}
                        onClick={() => {
                          setIsEditing(false);
                          setDraft(null);
                        }}
                        className="border border-black/[0.10] bg-white text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] hover:bg-zinc-50 hover:shadow-[0_2px_6px_rgba(15,23,42,0.06)] active:translate-y-[0.5px] active:scale-[0.998] dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100 dark:hover:bg-white/[0.08]"
                      >
                        Cancelar
                      </Button>
                      <Button
                        disabled={isSaving}
                        onClick={async () => {
                          if (!record || !draft) return;
                          if (!draft.name?.trim()) {
                            toast.error("Preencha o nome");
                            return;
                          }
                          const phoneDigits = onlyDigits(draft.phone ?? "");
                          if (!(phoneDigits.length === 10 || phoneDigits.length === 11)) {
                            toast.error("Informe um telefone válido");
                            return;
                          }

                          const normalized: LaboratorioData = {
                            ...draft,
                            phone: phoneDigits,
                            contact: draft.contact
                              ? {
                                  ...draft.contact,
                                  phone: onlyDigits(draft.contact.phone ?? "")
                                }
                              : draft.contact
                          };

                          setIsSaving(true);
                          try {
                            const updated = await adapter.update({
                              id: record.id,
                              version: record.version,
                              data: normalized,
                              auditNote: "Edição rápida (laboratórios)",
                              changedFields: ["data"]
                            });
                            setRecord(updated);
                            setIsEditing(false);
                            setDraft(null);
                            toast.success("Laboratório atualizado");
                          } catch (err: any) {
                            toast.error("Não foi possível salvar", { description: err?.message ?? "Erro inesperado" });
                          } finally {
                            setIsSaving(false);
                          }
                        }}
                        className="relative overflow-hidden bg-[#f97316] text-white shadow-[0_8px_24px_rgba(249,115,22,0.22)] hover:-translate-y-[1px] hover:shadow-[0_10px_28px_rgba(249,115,22,0.26)] active:translate-y-[0.5px] active:scale-[0.995]"
                      >
                        Salvar
                      </Button>
                    </>
                  ) : null}
                </div>
              </div>
            </div>
          </div>
        ) : undefined
      }
    >
      <RegistryTabs items={uiTabs} value={activeTab} onValueChange={setActiveTab} panels={panels} />
    </RegistryPageLayout>
  );
}
