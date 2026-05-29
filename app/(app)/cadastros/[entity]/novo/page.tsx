"use client";

import { useMemo, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";

import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryActionsBar } from "@/components/registry/RegistryActionsBar";
import { RegistryTabs } from "@/components/registry/RegistryTabs";
import { RegistrySectionCard } from "@/components/registry/RegistrySectionCard";
import { RegistryFormGrid } from "@/components/registry/RegistryFormGrid";
import type { RegistryEntityStatus } from "@/features/registry/adapters";
import { createRegistryAdapter } from "@/features/registry/adapters";
import { Button } from "@/components/ui/button";
import type { RegistryTabItem } from "@/components/registry/registryTypes";

function titleFromEntity(entity: string) {
  return entity
    .split(/[-_]/g)
    .filter(Boolean)
    .map((s) => s.charAt(0).toUpperCase() + s.slice(1))
    .join(" ");
}

const schema = z.object({});
type FormValues = z.infer<typeof schema>;

export default function CadastrosCreatePage() {
  const router = useRouter();
  const params = useParams<{ entity: string }>();
  const entity = params?.entity ?? "";
  const adapter = useMemo(() => createRegistryAdapter(entity), [entity]);

  const [isSaving, setIsSaving] = useState(false);

  const { handleSubmit } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: {}
  });

  const title = titleFromEntity(entity);

  const tabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "general", label: "Geral" },
      { id: "contact", label: "Contato" },
      { id: "addresses", label: "Endereços" },
      { id: "history", label: "Histórico" }
    ],
    []
  );

  const panels = useMemo(() => {
    return {
      general: (
        <RegistrySectionCard title="Cadastro (mock)" description="Estrutura premium pronta para campos reais.">
          <div className="text-sm text-muted-foreground">
            {`Nesta etapa, o formulário completo por entidade ainda será implementado nos próximos to-dos. Agora o core e a estrutura visual já estão prontos.`}
          </div>
          <div className="mt-4">
            <RegistryFormGrid>
              <div className="rounded-lg border border-border/60 bg-background/30 p-4 text-xs text-muted-foreground">
                Campos do cadastro da entidade aparecerão aqui.
              </div>
            </RegistryFormGrid>
          </div>
        </RegistrySectionCard>
      ),
      contact: (
        <RegistrySectionCard title="Contato (mock)">
          <div className="text-sm text-muted-foreground">Campos de contato serão vinculados ao schema da entidade.</div>
        </RegistrySectionCard>
      ),
      addresses: (
        <RegistrySectionCard title="Endereços (mock)">
          <div className="text-sm text-muted-foreground">Campos de endereços com CEP/auto-preenchimento serão adicionados depois.</div>
        </RegistrySectionCard>
      ),
      history: (
        <RegistrySectionCard title="Histórico (mock)">
          <div className="text-sm text-muted-foreground">Auditoria e anexos serão renderizados quando o adapter UI estiver plugado.</div>
        </RegistrySectionCard>
      )
    };
  }, []);

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title={`Novo ${title}`}
          subtitle="Criação rápida com validação e microinterações (mock)."
          actions={
            <RegistryActionsBar
              onBack={() => router.push(`/cadastros/${entity}`)}
              onSave={undefined}
            />
          }
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "#" },
            { label: title }
          ]}
        />
      }
      statusCard={undefined}
      footer={
        <div className="flex flex-wrap items-center justify-between gap-3">
          <Button variant="outline" onClick={() => router.push(`/cadastros/${entity}`)}>
            Cancelar
          </Button>
          <Button
            className="bg-primary text-primary-foreground hover:bg-primary/90"
            disabled={isSaving}
            onClick={handleSubmit(async () => {
              setIsSaving(true);
              try {
                const created = await adapter.create({ data: {}, status: "active" as RegistryEntityStatus });
                router.push(`/cadastros/${entity}/${created.id}`);
              } finally {
                setIsSaving(false);
              }
            })}
          >
            {isSaving ? "Salvando..." : "Salvar"}
          </Button>
        </div>
      }
    >
      <form
        onSubmit={handleSubmit(async () => {
          setIsSaving(true);
          try {
            const created = await adapter.create({ data: {}, status: "active" as RegistryEntityStatus });
            router.push(`/cadastros/${entity}/${created.id}`);
          } finally {
            setIsSaving(false);
          }
        })}
      >
        <RegistryTabs
          items={tabs}
          value={tabs[0]?.id ?? "general"}
          onValueChange={() => {
            // mock no create: valor fixo para manter o core simples por enquanto
          }}
          panels={panels}
        />
      </form>
    </RegistryPageLayout>
  );
}

