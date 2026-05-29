"use client";

import { useEffect, useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";

import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryStatusCard } from "@/components/registry/RegistryStatusCard";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryAuditPanel } from "@/components/registry/RegistryAuditPanel";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import { RegistryRelatedDataPanel } from "@/components/registry/RegistryRelatedDataPanel";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { Button } from "@/components/ui/button";

function titleFromEntity(entity: string) {
  return entity
    .split(/[-_]/g)
    .filter(Boolean)
    .map((s) => s.charAt(0).toUpperCase() + s.slice(1))
    .join(" ");
}

export default function CadastrosDetailPage() {
  const router = useRouter();
  const params = useParams<{ entity: string; id: string }>();
  const entity = params?.entity ?? "";
  const id = params?.id ?? "";

  const adapter = useMemo(() => createRegistryAdapter(entity), [entity]);

  const [record, setRecord] = useState<RegistryRecord<any> | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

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
      { id: "audit", label: "Histórico" },
      { id: "attachments", label: "Anexos" },
      { id: "notes", label: "Notas" },
      { id: "related", label: "Relacionados" }
    ],
    []
  );

  const panels = useMemo(() => {
    return {
      general: (
        <RegistrySectionCard title="Dados (mock)">
          {record ? (
            <pre className="whitespace-pre-wrap rounded-lg border border-border/60 bg-background/30 p-3 text-xs text-muted-foreground">
              {JSON.stringify(record.data, null, 2)}
            </pre>
          ) : (
            <div className="text-sm text-muted-foreground">Carregando...</div>
          )}
        </RegistrySectionCard>
      ),
      audit: (
        <RegistryAuditPanel entries={record?.audit ?? []} />
      ),
      attachments: (
        <RegistryAttachmentsPanel attachments={record?.attachments ?? []} />
      ),
      notes: (
        <RegistryNotesPanel value={record?.notes ?? ""} />
      ),
      related: (
        <RegistryRelatedDataPanel>
          <pre className="whitespace-pre-wrap rounded-lg border border-border/60 bg-background/30 p-3 text-xs text-muted-foreground">
            {JSON.stringify(record?.related ?? null, null, 2)}
          </pre>
        </RegistryRelatedDataPanel>
      )
    };
  }, [record]);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title={`Detalhe ${title}`}
          subtitle={loading ? "Carregando..." : "Visualização premium com painéis."}
          actions={
            <RegistryActionsBar
              onBack={() => router.push(`/cadastros/${entity}`)}
              onDuplicate={record ? () => router.push(`/cadastros/${entity}/novo`) : undefined}
              onDelete={
                record
                  ? async () => {
                      await adapter.remove(record.id);
                      router.push(`/cadastros/${entity}`);
                    }
                  : undefined
              }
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
        record ? (
          <div className="flex flex-wrap items-center justify-between gap-3">
            <Button variant="outline" onClick={() => router.push(`/cadastros/${entity}/${id}/editar`)}>
              Editar
            </Button>
          </div>
        ) : null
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
          // Estado fixo por simplicidade no mock inicial
        }}
        panels={panels}
      />
    </RegistryPageLayout>
  );
}

