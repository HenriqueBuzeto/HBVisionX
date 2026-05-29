"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import type { RegistryRecord } from "@/features/registry/adapters";
import { createRegistryAdapter } from "@/features/registry/adapters";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryStatusCard } from "@/components/registry/RegistryStatusCard";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { Button } from "@/components/ui/button";

function titleFromEntity(entity: string) {
  return entity
    .split(/[-_]/g)
    .filter(Boolean)
    .map((s) => s.charAt(0).toUpperCase() + s.slice(1))
    .join(" ");
}

const schema = z.object({});
type FormValues = z.infer<typeof schema>;

export default function CadastrosEditPage() {
  const router = useRouter();
  const params = useParams<{ entity: string; id: string }>();
  const entity = params?.entity ?? "";
  const id = params?.id ?? "";

  const adapter = useMemo(() => createRegistryAdapter(entity), [entity]);

  const [record, setRecord] = useState<RegistryRecord<any> | null>(null);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const { handleSubmit } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {}
  });

  useEffect(() => {
    if (!entity || !id) return;
    let alive = true;

    setLoading(true);
    setError(null);

    adapter
      .getById(id)
      .then((r) => {
        if (!alive) return;
        setRecord(r);
      })
      .catch((e) => {
        if (!alive) return;
        setError(e instanceof Error ? e.message : "Erro ao carregar");
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, entity, id]);

  const title = titleFromEntity(entity);

  const tabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "general", label: "Geral" },
      { id: "history", label: "Histórico" }
    ],
    []
  );

  const panels = useMemo(() => {
    return {
      general: (
        <RegistrySectionCard title="Edição (mock)">
          <div className="text-sm text-muted-foreground">
            {loading ? "Carregando dados..." : "Formulário completo da entidade será implementado nos próximos to-dos."}
          </div>
          <div className="mt-4">
            <RegistryFormGrid>
              <div className="rounded-lg border border-border/60 bg-background/30 p-4 text-xs text-muted-foreground">
                Campos editáveis irão aparecer aqui.
              </div>
            </RegistryFormGrid>
          </div>
        </RegistrySectionCard>
      ),
      history: (
        <RegistrySectionCard title="Histórico/concorrência">
          <div className="text-sm text-muted-foreground">
            {record
              ? `Ao salvar, o adapter usa ` + `"version=${record.version}"` + ` para concorrência otimista (mock).`
              : "—"}
          </div>
        </RegistrySectionCard>
      )
    };
  }, [loading, record]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title={`Editar ${title}`}
          subtitle="Estrutura do formulário pronta para evolução."
          actions={
            <RegistryActionsBar
              onBack={() => router.push(`/cadastros/${entity}/${id}`)}
              onSave={undefined}
              isSaving={saving}
              onToggleActive={undefined}
              onDelete={undefined}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "#" },
            { label: title }
          ]}
        />
      }
      statusCard={
        record ? (
          <RegistryStatusCard
            code={record.id}
            status={record.status}
            createdAt={record.createdAt}
            updatedAt={record.updatedAt}
            branchName={record.branchName}
          />
        ) : undefined
      }
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push(`/cadastros/${entity}/${id}`)}>
            Voltar
          </Button>
          <Button
            className="bg-primary text-primary-foreground hover:bg-primary/90"
            disabled={saving || !record}
            onClick={handleSubmit(async () => {
              if (!record) return;
              setSaving(true);
              try {
                await adapter.update({
                  id: record.id,
                  version: record.version,
                  data: record.data,
                  status: record.status,
                  notes: record.notes ?? "",
                  branchName: record.branchName,
                  auditNote: "Save mock"
                });
                router.push(`/cadastros/${entity}/${id}`);
              } catch (e) {
                setError(e instanceof Error ? e.message : "Erro ao salvar");
              } finally {
                setSaving(false);
              }
            })}
          >
            {saving ? "Salvando..." : "Salvar"}
          </Button>
        </div>
      }
    >
      {error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {error}
        </div>
      ) : null}

      <RegistryTabs
        items={tabs}
        value={"general"}
        onValueChange={() => {
          // mock por simplicidade
        }}
        panels={panels}
      />
    </RegistryPageLayout>
  );
}

