"use client";

import { useEffect, useMemo, useState } from "react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { can } from "@/features/registry/security/policyEngine";
import { useMockAuthContext } from "@/features/registry/security/mockAuth";
import { toast } from "sonner";
import { apiFetch, apiFetchAction } from "@/lib/apiFetch";

type SecurityPolicy = {
  tenantId: string;
  passwordMinLength: number;
  passwordRequireUpper: boolean;
  passwordRequireLower: boolean;
  passwordRequireDigit: boolean;
  passwordRequireSpecial: boolean;
  passwordExpiryDays: number | null;
  lockoutAttempts: number;
  sessionIdleMinutes: number | null;
  mfaRequired: boolean;
  createdAt?: string;
  updatedAt?: string;
};

function parseNullableInt(value: string): number | null {
  const trimmed = value.trim();
  if (!trimmed) return null;
  const n = Number(trimmed);
  return Number.isFinite(n) ? Math.trunc(n) : null;
}

export default function AdminPoliticasSegurancaPage() {
  const auth = useMockAuthContext();

  const access = useMemo(() => {
    return can(auth, "admin.security.policies.manage");
  }, [auth]);

  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);

  const [policy, setPolicy] = useState<SecurityPolicy | null>(null);
  const [reason, setReason] = useState("");

  const [passwordMinLength, setPasswordMinLength] = useState("8");
  const [passwordRequireUpper, setPasswordRequireUpper] = useState(false);
  const [passwordRequireLower, setPasswordRequireLower] = useState(false);
  const [passwordRequireDigit, setPasswordRequireDigit] = useState(false);
  const [passwordRequireSpecial, setPasswordRequireSpecial] = useState(false);
  const [passwordExpiryDays, setPasswordExpiryDays] = useState("");
  const [lockoutAttempts, setLockoutAttempts] = useState("10");
  const [sessionIdleMinutes, setSessionIdleMinutes] = useState("");
  const [mfaRequired, setMfaRequired] = useState(false);

  useEffect(() => {
    if (!access.allowed) return;

    let cancelled = false;
    async function load() {
      setLoading(true);
      try {
        const data = await apiFetch<SecurityPolicy>("/api/admin/security-policies");
        if (cancelled) return;

        setPolicy(data);
        setPasswordMinLength(String(data.passwordMinLength ?? 8));
        setPasswordRequireUpper(Boolean(data.passwordRequireUpper));
        setPasswordRequireLower(Boolean(data.passwordRequireLower));
        setPasswordRequireDigit(Boolean(data.passwordRequireDigit));
        setPasswordRequireSpecial(Boolean(data.passwordRequireSpecial));
        setPasswordExpiryDays(data.passwordExpiryDays === null ? "" : String(data.passwordExpiryDays));
        setLockoutAttempts(String(data.lockoutAttempts ?? 10));
        setSessionIdleMinutes(data.sessionIdleMinutes === null ? "" : String(data.sessionIdleMinutes));
        setMfaRequired(Boolean(data.mfaRequired));
      } catch (e: any) {
        if (!cancelled) {
          setPolicy(null);
          toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();
    return () => {
      cancelled = true;
    };
  }, [access.allowed]);

  async function save() {
    setSaving(true);
    try {
      const payload = {
        passwordMinLength: Number(passwordMinLength),
        passwordRequireUpper,
        passwordRequireLower,
        passwordRequireDigit,
        passwordRequireSpecial,
        passwordExpiryDays: parseNullableInt(passwordExpiryDays),
        lockoutAttempts: Number(lockoutAttempts),
        sessionIdleMinutes: parseNullableInt(sessionIdleMinutes),
        mfaRequired,
        reason: reason.trim() ? reason.trim() : undefined
      };

      const result = await apiFetchAction<SecurityPolicy>("/api/admin/security-policies", {
        method: "PUT",
        body: payload
      });

      const data = result.data;
      setPolicy(data);
      toast.success("Política atualizada");
      setReason("");
    } catch (e: any) {
      toast.error("Falha ao salvar", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  }

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Administração · Políticas de Segurança"
          subtitle="Regras de senha, bloqueio, sessão e MFA. Alterações são auditadas."
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Administração" },
            { label: "Políticas de Segurança" }
          ]}
        />
      }
    >
      {!access.allowed ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">
          Acesso restrito: {access.reason ?? "sem permissão"}.
        </div>
      ) : loading ? (
        <div className="card-premium rounded-[18px] p-6 space-y-3">
          {Array.from({ length: 8 }).map((_, i) => (
            <Skeleton key={i} className="h-10 w-full rounded-xl" />
          ))}
        </div>
      ) : !policy ? (
        <div className="card-premium rounded-[18px] p-6 text-sm text-muted-foreground">Não foi possível carregar a política.</div>
      ) : (
        <div className="space-y-4">
          <div className="card-premium rounded-[18px] p-5">
            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Senha</div>
            <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <div className="text-sm font-medium">Tamanho mínimo</div>
                <Input className="mt-2 h-9 rounded-xl" value={passwordMinLength} onChange={(e) => setPasswordMinLength(e.target.value)} />
              </div>
              <div>
                <div className="text-sm font-medium">Expiração (dias)</div>
                <Input
                  className="mt-2 h-9 rounded-xl"
                  value={passwordExpiryDays}
                  onChange={(e) => setPasswordExpiryDays(e.target.value)}
                  placeholder="(vazio = sem expiração)"
                />
              </div>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-3">
                <input type="checkbox" checked={passwordRequireUpper} onChange={(e) => setPasswordRequireUpper(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Exigir letra maiúscula</div>
                  <div className="text-[12px] text-muted-foreground">Aumenta a força da senha.</div>
                </div>
              </label>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-3">
                <input type="checkbox" checked={passwordRequireLower} onChange={(e) => setPasswordRequireLower(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Exigir letra minúscula</div>
                  <div className="text-[12px] text-muted-foreground">Melhora variedade de caracteres.</div>
                </div>
              </label>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-3">
                <input type="checkbox" checked={passwordRequireDigit} onChange={(e) => setPasswordRequireDigit(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Exigir número</div>
                  <div className="text-[12px] text-muted-foreground">Recomendado para contas admin.</div>
                </div>
              </label>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-3">
                <input type="checkbox" checked={passwordRequireSpecial} onChange={(e) => setPasswordRequireSpecial(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Exigir caractere especial</div>
                  <div className="text-[12px] text-muted-foreground">Ex.: @ # $ %</div>
                </div>
              </label>
            </div>
          </div>

          <div className="card-premium rounded-[18px] p-5">
            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Sessão e Bloqueio</div>
            <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-4">
              <div>
                <div className="text-sm font-medium">Tentativas de bloqueio</div>
                <Input className="mt-2 h-9 rounded-xl" value={lockoutAttempts} onChange={(e) => setLockoutAttempts(e.target.value)} />
              </div>
              <div>
                <div className="text-sm font-medium">Idle timeout (min)</div>
                <Input
                  className="mt-2 h-9 rounded-xl"
                  value={sessionIdleMinutes}
                  onChange={(e) => setSessionIdleMinutes(e.target.value)}
                  placeholder="(vazio = sem idle timeout)"
                />
              </div>
              <label className="flex items-center gap-3 rounded-xl border border-border/60 bg-card/40 px-4 py-3 md:col-span-2">
                <input type="checkbox" checked={mfaRequired} onChange={(e) => setMfaRequired(e.target.checked)} />
                <div>
                  <div className="text-sm font-medium">Exigir MFA (2FA)</div>
                  <div className="text-[12px] text-muted-foreground">Quando ativado, exige segundo fator para login.</div>
                </div>
              </label>
            </div>
          </div>

          <div className="card-premium rounded-[18px] p-5">
            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Auditoria</div>
            <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="md:col-span-2">
                <div className="text-sm font-medium">Motivo da mudança (opcional)</div>
                <Input className="mt-2 h-9 rounded-xl" value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Ex.: Ajuste de política interna" />
              </div>
              <div className="text-[12px] text-muted-foreground md:col-span-2">
                Última atualização: {policy.updatedAt ? new Date(policy.updatedAt).toLocaleString("pt-BR") : "—"}
              </div>
            </div>
          </div>

          <div className="flex items-center justify-end gap-2">
            <Button variant="outline" className="rounded-full" onClick={() => location.reload()} disabled={saving}>
              Recarregar
            </Button>
            <Button className="rounded-full" onClick={save} disabled={saving}>
              {saving ? "Salvando..." : "Salvar alterações"}
            </Button>
          </div>
        </div>
      )}
    </RegistryPageLayout>
  );
}
