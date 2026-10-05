"use client";

import { useMemo } from "react";
import { useParams, useRouter } from "next/navigation";
import { SecondScreenCard, SecondScreenLayout } from "@/components/second-screen";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { useGroups, useUser, useUsers, useSellerProfile } from "@/features/admin/rbac/hooks";
import {
  User,
  Shield,
  Briefcase,
  Store,
  DollarSign,
  Sparkles,
  ExternalLink,
  Edit3,
  Calendar,
  CheckCircle2,
  Lock
} from "lucide-react";

function displayName(u: { firstName?: string | null; lastName?: string | null; email: string }) {
  const full = `${u.firstName ?? ""} ${u.lastName ?? ""}`.trim();
  return full || u.email;
}

function formatCpf(raw?: string | null) {
  if (!raw) return "—";
  const digits = raw.replace(/\D/g, "").slice(0, 11);
  if (!digits) return "—";
  return digits
    .replace(/^(\d{3})(\d)/, "$1.$2")
    .replace(/^(\d{3})\.(\d{3})(\d)/, "$1.$2.$3")
    .replace(/\.(\d{3})(\d{1,2})$/, ".$1-$2");
}

export default function UsuarioDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";

  const user = useUser(id);
  const allUsers = useUsers({ pageSize: 200 });
  const sellerProfile = useSellerProfile(id);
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

  const displaySequentialCode = useMemo(() => {
    if (user.data?.internalCode && /^\d+$/.test(String(user.data.internalCode))) {
      return String(user.data.internalCode);
    }
    const items = (allUsers.data?.items ?? []) as any[];
    const idx = items.findIndex((u) => String(u.id) === String(id));
    if (idx >= 0) return String(idx + 1);
    return "1";
  }, [allUsers.data?.items, id, user.data?.internalCode]);

  const title = user.data ? displayName(user.data) : "Usuário";

  return (
    <SecondScreenLayout
      title="Detalhes do usuário"
      description={user.loading ? "Carregando..." : "Visualize perfil, regras comerciais, grupos e status do colaborador."}
      backHref="/cadastros/usuarios"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "#" },
        { label: "Usuários", href: "/cadastros/usuarios" },
        { label: "Detalhe" }
      ]}
      secondaryActions={
        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            className="h-10 rounded-xl gap-1.5 text-xs font-medium"
            onClick={() => router.push("/administracao/usuarios-perfis")}
            type="button"
          >
            <Shield className="h-3.5 w-3.5 text-orange-500" />
            Governança de Acesso
          </Button>
          <Button
            className="h-10 rounded-xl bg-orange-600 hover:bg-orange-700 text-white shadow-md shadow-orange-600/20 gap-1.5 text-xs font-medium"
            onClick={() => router.push(`/cadastros/usuarios/${encodeURIComponent(id)}/editar`)}
            type="button"
          >
            <Edit3 className="h-3.5 w-3.5" />
            Editar Usuário
          </Button>
        </div>
      }
    >
      {user.error ? (
        <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {user.error?.message ?? "Erro ao carregar"}
        </div>
      ) : null}

      <div className="space-y-6">
        {/* Header Card com Avatar e Status */}
        <SecondScreenCard title={title} description={user.data?.email ?? ""}>
          <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 p-5 rounded-2xl bg-gradient-to-r from-zinc-50 to-orange-50/40 border border-black/[0.04] mb-6">
            <div className="flex items-center gap-4">
              <div className="h-16 w-16 rounded-2xl bg-gradient-to-br from-orange-500 to-amber-600 text-white font-bold text-2xl flex items-center justify-center shadow-lg shadow-orange-500/20">
                {user.data?.firstName ? user.data.firstName[0].toUpperCase() : user.data?.email ? user.data.email[0].toUpperCase() : "U"}
              </div>
              <div>
                <div className="flex items-center gap-2">
                  <h3 className="font-bold text-lg text-foreground">{title}</h3>
                  <Badge
                    className={`text-xs ${
                      user.data?.status === "active"
                        ? "bg-emerald-500/10 text-emerald-700 border-emerald-500/20"
                        : "bg-red-500/10 text-red-700 border-red-500/20"
                    }`}
                  >
                    {user.data?.status === "active" ? "Ativo" : user.data?.status === "blocked" ? "Bloqueado" : "Inativo"}
                  </Badge>
                  {user.data?.isTenantDirector && (
                    <Badge className="bg-amber-500/10 text-amber-600 border-amber-500/20 text-xs font-semibold">
                      Diretor
                    </Badge>
                  )}
                </div>
                <p className="text-xs text-muted-foreground mt-1">{user.data?.email}</p>
              </div>
            </div>

            <div className="flex items-center gap-2">
              <div className="text-right text-xs text-muted-foreground">
                <div>Código Interno: <span className="font-mono font-bold text-sm text-foreground">{displaySequentialCode}</span></div>
                <div className="mt-0.5">Criado em: {user.data?.createdAt ? new Date(user.data.createdAt).toLocaleDateString("pt-BR") : "—"}</div>
              </div>
            </div>
          </div>

          {/* Cards de Métricas e Regras Comerciais */}
          <div className="grid gap-4 md:grid-cols-3 mb-6">
            <div className="p-4 rounded-2xl bg-white border border-black/[0.06] shadow-sm">
              <div className="text-[11px] font-semibold text-muted-foreground uppercase tracking-wider flex items-center gap-1.5">
                <DollarSign className="h-4 w-4 text-emerald-600" /> Comissão de Vendas
              </div>
              <div className="text-2xl font-bold text-foreground mt-2">
                {sellerProfile.data?.commissionPercent ?? 0}%
              </div>
              <div className="text-xs text-muted-foreground mt-1">Percentual sobre vendas diretas</div>
            </div>

            <div className="p-4 rounded-2xl bg-white border border-black/[0.06] shadow-sm">
              <div className="text-[11px] font-semibold text-muted-foreground uppercase tracking-wider flex items-center gap-1.5">
                <Sparkles className="h-4 w-4 text-blue-600" /> Meta Mensal
              </div>
              <div className="text-2xl font-bold text-foreground mt-2">
                R$ {Number(sellerProfile.data?.monthlyGoalAmount ?? 0).toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
              </div>
              <div className="text-xs text-muted-foreground mt-1">Meta de faturamento individual</div>
            </div>

            <div className="p-4 rounded-2xl bg-white border border-black/[0.06] shadow-sm">
              <div className="text-[11px] font-semibold text-muted-foreground uppercase tracking-wider flex items-center gap-1.5">
                <Store className="h-4 w-4 text-orange-600" /> Escopo de Acesso
              </div>
              <div className="flex items-center gap-2 mt-2">
                {user.data?.isPdvUser ? (
                  <Badge variant="outline" className="bg-orange-50 text-orange-700 border-orange-200 text-xs">PDV Ativo</Badge>
                ) : null}
                {user.data?.isBackofficeUser ? (
                  <Badge variant="outline" className="bg-blue-50 text-blue-700 border-blue-200 text-xs">Backoffice</Badge>
                ) : null}
              </div>
              <div className="text-xs text-muted-foreground mt-1.5">Ambientes autorizados para login</div>
            </div>
          </div>

          {/* Dados Cadastrais em Grid */}
          <div className="grid gap-3 md:grid-cols-2 lg:grid-cols-3">
            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Nome de exibição</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{user.data?.displayName ?? "—"}</div>
            </div>

            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Usuário (Login PDV)</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{user.data?.username ?? "—"}</div>
            </div>

            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Telefone / WhatsApp</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{user.data?.phone ?? "—"}</div>
            </div>

            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">CPF</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{formatCpf(user.data?.cpf)}</div>
            </div>

            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Cargo</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{user.data?.jobTitle ?? "—"}</div>
            </div>

            <div className="rounded-[14px] border border-black/[0.06] bg-zinc-50/40 p-4">
              <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Departamento</div>
              <div className="mt-1.5 text-sm font-medium text-foreground">{user.data?.department ?? "—"}</div>
            </div>
          </div>

          {/* Grupos Vinculados */}
          <div className="mt-4 rounded-[14px] border border-black/[0.06] bg-white p-4 shadow-sm">
            <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75 mb-2 flex items-center gap-1.5">
              <Shield className="h-3.5 w-3.5 text-orange-500" />
              Grupos e Perfis de Acesso Vinculados
            </div>
            {profileLabels.length > 0 ? (
              <div className="flex flex-wrap gap-2">
                {profileLabels.map((lbl, idx) => (
                  <Badge key={idx} variant="secondary" className="px-3 py-1 text-xs font-medium bg-zinc-100 text-zinc-800 border border-zinc-200/60">
                    {lbl}
                  </Badge>
                ))}
              </div>
            ) : (
              <div className="text-sm text-muted-foreground">Nenhum grupo vinculado. O usuário utiliza permissões básicas do sistema.</div>
            )}
          </div>
        </SecondScreenCard>
      </div>
    </SecondScreenLayout>
  );
}
