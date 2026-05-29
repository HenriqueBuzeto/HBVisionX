"use client";

import { useMemo } from "react";
import { useParams, useRouter } from "next/navigation";
import { SecondScreenCard, SecondScreenLayout } from "@/components/second-screen";
import { Button } from "@/components/ui/button";
import { useGroups, useUser } from "@/features/admin/rbac/hooks";

function displayName(u: { firstName?: string | null; lastName?: string | null; email: string }) {
  const full = `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim();
  return full || u.email;
}

export default function UsuarioDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const user = useUser(id);
  const groups = useGroups({ pageSize: 200 });

  const groupMap = useMemo(() => {
    const map = new Map<string, string>();
    for (const g of (groups.data?.items ?? []) as any[]) {
      map.set(String(g.id), String(g.name ?? g.id));
    }
    return map;
  }, [groups.data?.items]);

  const profileLabels = useMemo(() => {
    const ids = (user.data?.profileIds ?? []) as string[];
    return ids.map((pid) => groupMap.get(String(pid)) ?? String(pid));
  }, [groupMap, user.data?.profileIds]);

  const title = user.data ? displayName(user.data) : "Usuário";

  return (
    <SecondScreenLayout
      title="Detalhes do usuário"
      description={user.loading ? "Carregando..." : "Perfil, grupos e status do usuário."}
      backHref="/cadastros/usuarios"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "#" },
        { label: "Usuários", href: "/cadastros/usuarios" },
        { label: "Detalhe" }
      ]}
      secondaryActions={
        <Button variant="outline" className="h-10 rounded-xl" onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}/editar`)} type="button">
          Editar
        </Button>
      }
    >
      {user.error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {user.error?.message ?? "Erro ao carregar"}
        </div>
      ) : null}

      <div className="space-y-4">
        <SecondScreenCard title={title} description={user.data?.email ?? ""}>
          <div className="grid gap-3 md:grid-cols-3">
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">ID</div>
              <div className="mt-2 text-sm font-semibold text-foreground">{user.data?.internalCode ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Status</div>
              <div className="mt-2 text-sm font-semibold text-foreground">{user.data?.status ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Criado</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.createdAt ? new Date(user.data.createdAt).toLocaleString("pt-BR") : "—"}</div>
            </div>
          </div>

          <div className="mt-3 rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Atualizado</div>
            <div className="mt-2 text-sm text-muted-foreground">{user.data?.updatedAt ? new Date(user.data.updatedAt).toLocaleString("pt-BR") : "—"}</div>
          </div>

          <div className="mt-4 rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Grupos</div>
            <div className="mt-2 text-sm text-muted-foreground">
              {profileLabels.length ? profileLabels.join(", ") : "—"}
            </div>
          </div>

          <div className="mt-4 grid gap-3 md:grid-cols-2">
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Nome de exibição</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.displayName ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Usuário (login)</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.username ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Telefone</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.phone ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">CPF</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.cpf ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Cargo</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.jobTitle ?? "—"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Departamento</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.department ?? "—"}</div>
            </div>
          </div>

          <div className="mt-4 grid gap-3 md:grid-cols-2">
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Acesso ao PDV</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.isPdvUser ? "Sim" : "Não"}</div>
            </div>
            <div className="rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Acesso ao Backoffice</div>
              <div className="mt-2 text-sm text-muted-foreground">{user.data?.isBackofficeUser ? "Sim" : "Não"}</div>
            </div>
          </div>

          {typeof user.data?.isLocked === "boolean" ? (
            <div className="mt-4 rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Bloqueio</div>
              <div className="mt-2 text-sm text-muted-foreground">
                {user.data.isLocked ? `Bloqueado${user.data.lockedReason ? ` · ${user.data.lockedReason}` : ""}` : "Não bloqueado"}
              </div>
            </div>
          ) : null}

          <div className="mt-4 rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">ID técnico</div>
            <div className="mt-2 font-mono text-xs text-muted-foreground break-all">{id}</div>
          </div>
        </SecondScreenCard>
      </div>
    </SecondScreenLayout>
  );
}
