"use client";

import { useEffect, useMemo, useState } from "react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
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

import { RouteGuard } from "@/components/security/RouteGuard";

export default function AdminPoliticasSegurancaPage() {
  return (
    <RouteGuard permission="admin.access">
      <AdminPoliticasSegurancaContent />
    </RouteGuard>
  );
}

function AdminPoliticasSegurancaContent() {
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
  }, []);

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
      {loading ? (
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
              <div className="space-y-1">
                <div className="text-xs text-muted-foreground">Tamanho mínimo</div>
                <Input value={passwordMinLength} onChange={(e) => setPasswordMinLength(e.target.value)} className="h-9 rounded-xl" />
              </div>
              <div className="space-y-1">
                <div className="text-xs text-muted-foreground">Expiração da senha (dias)</div>
                <Input value={passwordExpiryDays} onChange={(e) => setPasswordExpiryDays(e.target.value)} className="h-9 rounded-xl" placeholder="opcional" />
              </div>
            </div>

            <div className="mt-4 grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 text-xs">
              <label className="flex items-center gap-2">
                <input type="checkbox" checked={passwordRequireUpper} onChange={(e) => setPasswordRequireUpper(e.target.checked)} />
                Exigir maiúscula
              </label>
              <label className="flex items-center gap-2">
                <input type="checkbox" checked={passwordRequireLower} onChange={(e) => setPasswordRequireLower(e.target.checked)} />
                Exigir minúscula
              </label>
              <label className="flex items-center gap-2">
                <input type="checkbox" checked={passwordRequireDigit} onChange={(e) => setPasswordRequireDigit(e.target.checked)} />
                Exigir número
              </label>
              <label className="flex items-center gap-2">
                <input type="checkbox" checked={passwordRequireSpecial} onChange={(e) => setPasswordRequireSpecial(e.target.checked)} />
                Exigir caractere especial
              </label>
            </div>
          </div>

          <div className="card-premium rounded-[18px] p-5">
            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Bloqueio & Sessão</div>
            <div className="mt-4 grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="space-y-1">
                <div className="text-xs text-muted-foreground">Tentativas até bloqueio</div>
                <Input value={lockoutAttempts} onChange={(e) => setLockoutAttempts(e.target.value)} className="h-9 rounded-xl" />
              </div>
              <div className="space-y-1">
                <div className="text-xs text-muted-foreground">Tempo ocioso de sessão (minutos)</div>
                <Input value={sessionIdleMinutes} onChange={(e) => setSessionIdleMinutes(e.target.value)} className="h-9 rounded-xl" placeholder="opcional" />
              </div>
            </div>
            <div className="mt-4 text-xs">
              <label className="flex items-center gap-2">
                <input type="checkbox" checked={mfaRequired} onChange={(e) => setMfaRequired(e.target.checked)} />
                Exigir MFA para todos os usuários
              </label>
            </div>
          </div>

          <div className="card-premium rounded-[18px] p-5">
            <div className="text-[12px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/70">Motivo (Auditoria)</div>
            <div className="mt-3">
              <Input
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Ex: Atualização periódica da política de segurança da empresa"
                className="h-9 rounded-xl"
              />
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
