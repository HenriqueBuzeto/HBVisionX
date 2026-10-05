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

const ENTITY_PERMISSIONS: Record<
  string,
  {
    view: string;
    create?: string;
    edit?: string;
    delete?: string;
  }
> = {
  clientes: {
    view: "customers.view",
    create: "customers.create",
    edit: "customers.edit",
    delete: "customers.delete",
  },
  produtos: {
    view: "products.view",
    create: "products.create",
    edit: "products.edit",
    delete: "products.delete",
  },
  fornecedores: {
    view: "suppliers.view",
    create: "suppliers.manage",
    edit: "suppliers.manage",
    delete: "suppliers.manage",
  },
  medicos: {
    view: "doctors.view",
    create: "doctors.manage",
    edit: "doctors.manage",
    delete: "doctors.manage",
  },
  laboratorios: {
    view: "laboratories.view",
    create: "laboratories.manage",
    edit: "laboratories.manage",
    delete: "laboratories.manage",
  },
  convenios: {
    view: "customers.agreements.view",
    create: "customers.edit",
    edit: "customers.edit",
    delete: "customers.edit",
  },
  tags: {
    view: "customers.view",
    create: "customers.tags.manage",
    edit: "customers.tags.manage",
    delete: "customers.tags.manage",
  },
  bloqueios: {
    view: "customers.view",
    create: "customers.block",
    edit: "customers.block",
    delete: "customers.block",
  },
  profissoes: {
    view: "customers.view",
    create: "customers.edit",
    edit: "customers.edit",
    delete: "customers.edit",
  },
  origens: {
    view: "customers.view",
    create: "customers.edit",
    edit: "customers.edit",
    delete: "customers.edit",
  },
  "grupos-clientes": {
    view: "customers.groups.view",
    create: "customers.edit",
    edit: "customers.edit",
    delete: "customers.edit",
  },
  "condicoes-pagamento": {
    view: "customers.view",
    create: "customers.edit",
    edit: "customers.edit",
    delete: "customers.edit",
  },
  "tabelas-desconto": {
    view: "pricing.tables.view",
    create: "pricing.tables.manage",
    edit: "pricing.tables.manage",
    delete: "pricing.tables.manage",
  },
  "tabelas-preco": {
    view: "pricing.tables.view",
    create: "pricing.tables.manage",
    edit: "pricing.tables.manage",
    delete: "pricing.tables.manage",
  },
  categorias: {
    view: "products.view",
    create: "products.categories.manage",
    edit: "products.categories.manage",
    delete: "products.categories.manage",
  },
  marcas: {
    view: "products.view",
    create: "products.categories.manage",
    edit: "products.categories.manage",
    delete: "products.categories.manage",
  },
  colecoes: {
    view: "products.view",
    create: "products.categories.manage",
    edit: "products.categories.manage",
    delete: "products.categories.manage",
  },
  armacoes: {
    view: "products.frames.view",
    create: "products.create",
    edit: "products.edit",
    delete: "products.delete",
  },
  lentes: {
    view: "products.lenses.view",
    create: "products.create",
    edit: "products.edit",
    delete: "products.delete",
  },
  usuarios: {
    view: "admin.users.view",
    create: "admin.users.manage",
    edit: "admin.users.manage",
    delete: "admin.users.disable",
  },
  cargos: {
    view: "admin.groups.view",
    create: "admin.groups.manage",
    edit: "admin.groups.manage",
    delete: "admin.groups.manage",
  },
  empresas: {
    view: "admin.access",
    create: "admin.company.manage",
    edit: "admin.company.manage",
    delete: "admin.company.manage",
  },
  filiais: {
    view: "admin.access",
    create: "admin.branches.manage",
    edit: "admin.branches.manage",
    delete: "admin.branches.manage",
  }
};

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
  const { can } = usePermissions();

  const entityPermConfig = ENTITY_PERMISSIONS[entity];
  const canDelete = entityPermConfig?.delete ? can(entityPermConfig.delete) : false;
  const canEdit = entityPermConfig?.edit ? can(entityPermConfig.edit) : false;

  const [record, setRecord] = useState<RegistryRecord<any> | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);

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
                record && canDelete
                  ? () => setShowDeleteConfirm(true)
                  : undefined
              }
              isDeleting={isDeleting}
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
        record && canEdit ? (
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

      {/* Modal de Confirmação de Exclusão */}
      <Dialog
        open={showDeleteConfirm}
        onOpenChange={(open) => {
          if (!open && !isDeleting) setShowDeleteConfirm(false);
        }}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-destructive font-semibold">Excluir {title}</DialogTitle>
            <DialogDescription className="text-sm text-muted-foreground pt-2">
              Tem certeza de que deseja excluir este registro de <strong>{title}</strong>? Esta ação
              removerá o cadastro do sistema.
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
                  toast.success("Registro excluído com sucesso");
                  router.push(`/cadastros/${entity}`);
                } catch (err: any) {
                  toast.error("Falha ao excluir registro", {
                    description: err?.message ?? "Você não possui permissão ou ocorreu um erro."
                  });
                  setIsDeleting(false);
                  setShowDeleteConfirm(false);
                }
              }}
            >
              {isDeleting ? "Excluindo..." : "Sim, excluir"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </RegistryPageLayout>
  );
}

