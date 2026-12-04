"use client";

import { useEffect, useMemo, useState } from "react";
import type { ReactNode } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";

import { createRegistryAdapter, type RegistryRecord } from "@/features/registry/adapters";
import { getMockClienteRecordById } from "@/features/registry/entities/clientes/mocks";
import type { ClienteData } from "@/features/registry/entities/clientes/types";
import { usePermissions } from "@/hooks/usePermissions";

import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import { RegistryAttachmentsPanel } from "@/components/registry/RegistryAttachmentsPanel";
import { RegistryNotesPanel } from "@/components/registry/RegistryNotesPanel";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "@/components/ui/sheet";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle
} from "@/components/ui/dialog";
import { KpiCard } from "@/features/dashboard/components/KpiCard";
import type { KpiItem } from "@/features/dashboard/types";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { PermissionBadge } from "@/components/registry/security/PermissionBadge";
import { ArrowLeft, Calendar, MapPin, MessageCircle, Pencil, Phone, ShoppingBag, Wrench } from "lucide-react";

type CustomerAgreementDto = {
  id: string;
  name: string;
  code?: string | null;
  active: boolean;
};

type CustomerAgreementLinkDto = {
  id: string;
  customerId: string;
  agreementId: string;
  agreementName: string;
  agreementCode?: string | null;
  cardNumber?: string | null;
  validUntil?: string | null;
  isPrimary: boolean;
  active: boolean;
  createdAt?: string;
  updatedAt?: string;
};

function CustomerAgreementLinksPanel({ customerId }: { customerId: string }) {
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [links, setLinks] = useState<CustomerAgreementLinkDto[]>([]);
  const [agreements, setAgreements] = useState<CustomerAgreementDto[]>([]);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [editing, setEditing] = useState<CustomerAgreementLinkDto | null>(null);

  const [formAgreementId, setFormAgreementId] = useState<string>("");
  const [formCardNumber, setFormCardNumber] = useState<string>("");
  const [formValidUntil, setFormValidUntil] = useState<string>("");
  const [formIsPrimary, setFormIsPrimary] = useState<boolean>(false);
  const [formActive, setFormActive] = useState<boolean>(true);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const [linksRes, agreementsRes] = await Promise.all([
        fetch(`/api/cadastros/clientes/${encodeURIComponent(customerId)}/convenios`, { method: "GET" }),
        fetch(
          `/api/cadastros/clientes/convenios?active=true&page=1&pageSize=200`,
          { method: "GET" }
        )
      ]);

      const linksPayload = await linksRes.json().catch(() => null);
      if (!linksRes.ok) throw new Error(linksPayload?.message ?? linksPayload?.error?.message ?? "Falha ao carregar vínculos");

      const agreementsPayload = await agreementsRes.json().catch(() => null);
      if (!agreementsRes.ok) throw new Error(agreementsPayload?.message ?? agreementsPayload?.error?.message ?? "Falha ao carregar convênios");

      const agreementsItems = (agreementsPayload?.items ?? agreementsPayload?.Items ?? []) as any[];
      const parsedAgreements: CustomerAgreementDto[] = Array.isArray(agreementsItems)
        ? agreementsItems.map((x) => ({
            id: String(x.id),
            name: String(x.name ?? ""),
            code: x.code ?? null,
            active: Boolean(x.active)
          }))
        : [];

      const parsedLinks = (Array.isArray(linksPayload) ? linksPayload : []) as CustomerAgreementLinkDto[];

      setAgreements(parsedAgreements);
      setLinks(parsedLinks);
    } catch (e: any) {
      setError(e?.message ?? "Falha ao carregar");
      setLinks([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [customerId]);

  const openCreate = () => {
    setEditing(null);
    setFormAgreementId(agreements[0]?.id ?? "");
    setFormCardNumber("");
    setFormValidUntil("");
    setFormIsPrimary(false);
    setFormActive(true);
    setDrawerOpen(true);
  };

  const openEdit = (row: CustomerAgreementLinkDto) => {
    setEditing(row);
    setFormAgreementId(row.agreementId);
    setFormCardNumber(row.cardNumber ?? "");
    setFormValidUntil(row.validUntil ?? "");
    setFormIsPrimary(Boolean(row.isPrimary));
    setFormActive(Boolean(row.active));
    setDrawerOpen(true);
  };

  const save = async () => {
    if (saving) return;
    if (!formAgreementId) {
      toast.error("Selecione um convênio");
      return;
    }

    setSaving(true);
    try {
      const body = {
        agreementId: formAgreementId,
        cardNumber: formCardNumber.trim() || null,
        validUntil: formValidUntil.trim() || null,
        isPrimary: formIsPrimary,
        active: formActive
      };

      const isEdit = Boolean(editing?.id);
      const url = isEdit
        ? `/api/cadastros/clientes/${encodeURIComponent(customerId)}/convenios/${encodeURIComponent(editing!.id)}`
        : `/api/cadastros/clientes/${encodeURIComponent(customerId)}/convenios`;
      const method = isEdit ? "PUT" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar");

      toast.success(isEdit ? "Vínculo atualizado" : "Vínculo criado");
      setDrawerOpen(false);
      await load();
    } catch (e: any) {
      toast.error("Falha ao salvar", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  };

  const remove = async () => {
    if (!editing?.id || deleting) return;
    setDeleting(true);
    try {
      const res = await fetch(
        `/api/cadastros/clientes/${encodeURIComponent(customerId)}/convenios/${encodeURIComponent(editing.id)}`,
        { method: "DELETE" }
      );
      if (res.status !== 204) {
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir");
      }

      toast.success("Vínculo removido");
      setDrawerOpen(false);
      await load();
    } catch (e: any) {
      toast.error("Falha ao excluir", { description: e?.message ?? "Erro" });
    } finally {
      setDeleting(false);
    }
  };

  const setPrimary = async (row: CustomerAgreementLinkDto) => {
    if (saving) return;
    setSaving(true);
    try {
      const body = {
        agreementId: row.agreementId,
        cardNumber: row.cardNumber ?? null,
        validUntil: row.validUntil ?? null,
        isPrimary: true,
        active: row.active
      };

      const res = await fetch(
        `/api/cadastros/clientes/${encodeURIComponent(customerId)}/convenios/${encodeURIComponent(row.id)}`,
        {
          method: "PUT",
          headers: { "content-type": "application/json" },
          body: JSON.stringify(body)
        }
      );
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao definir primário");

      toast.success("Convênio definido como primário");
      await load();
    } catch (e: any) {
      toast.error("Falha ao definir primário", { description: e?.message ?? "Erro" });
    } finally {
      setSaving(false);
    }
  };

  return (
    <SecondScreenCard title="Comercial · Convênios" description="Vínculos do cliente com convênios. Apenas 1 vínculo pode ser primário/efetivo por venda.">
      <div className="mb-4 flex items-center justify-end">
        <Button onClick={openCreate} disabled={loading}>
          Novo vínculo
        </Button>
      </div>
      {error ? (
        <div className="mb-4 rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {error}
        </div>
      ) : null}

      <div className="overflow-hidden rounded-[14px] border border-black/[0.06] dark:border-white/[0.08]">
        <div className="grid grid-cols-12 gap-2 bg-muted/30 px-4 py-2 text-xs font-semibold text-muted-foreground">
          <div className="col-span-4">Convênio</div>
          <div className="col-span-2">Carteirinha</div>
          <div className="col-span-2">Validade</div>
          <div className="col-span-1">Primário</div>
          <div className="col-span-1">Ativo</div>
          <div className="col-span-2 text-right">Ações</div>
        </div>

        {loading ? (
          <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
        ) : links.length ? (
          <div className="divide-y divide-black/[0.06] dark:divide-white/[0.06]">
            {links.map((row) => (
              <div key={row.id} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                <div className="col-span-4">
                  <div className="font-semibold text-foreground">{row.agreementName || "—"}</div>
                  <div className="text-xs text-muted-foreground">{row.agreementCode ? `Código: ${row.agreementCode}` : "—"}</div>
                </div>
                <div className="col-span-2 text-muted-foreground">{row.cardNumber || "—"}</div>
                <div className="col-span-2 text-muted-foreground">{row.validUntil || "—"}</div>
                <div className="col-span-1">{row.isPrimary ? "Sim" : "Não"}</div>
                <div className="col-span-1">{row.active ? "Sim" : "Não"}</div>
                <div className="col-span-2 flex justify-end gap-2">
                  {!row.isPrimary ? (
                    <Button variant="outline" size="sm" onClick={() => void setPrimary(row)} disabled={saving}>
                      Tornar primário
                    </Button>
                  ) : null}
                  <Button variant="outline" size="sm" onClick={() => openEdit(row)}>
                    Editar
                  </Button>
                </div>
              </div>
            ))}
          </div>
        ) : (
          <div className="p-6 text-sm text-muted-foreground">Nenhum vínculo cadastrado.</div>
        )}
      </div>

      <Sheet open={drawerOpen} onOpenChange={setDrawerOpen}>
        <SheetContent className="sm:max-w-[680px]">
          <SheetHeader>
            <SheetTitle>{editing ? "Editar vínculo" : "Novo vínculo"}</SheetTitle>
            <SheetDescription>Vincule este cliente a um convênio. Se marcar como primário, o primário anterior será desmarcado automaticamente.</SheetDescription>
          </SheetHeader>

          <div className="px-4 pb-2 space-y-4">
            <div className="space-y-2">
              <label className="text-xs font-semibold text-muted-foreground">Convênio</label>
              <Select value={formAgreementId} onValueChange={setFormAgreementId}>
                <SelectTrigger className="h-10 w-full rounded-xl">
                  <SelectValue placeholder="Selecione" />
                </SelectTrigger>
                <SelectContent>
                  {agreements.map((a) => (
                    <SelectItem key={a.id} value={a.id}>
                      {a.name}{a.code ? ` (${a.code})` : ""}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Nº carteirinha</label>
                <Input value={formCardNumber} onChange={(e) => setFormCardNumber(e.target.value)} />
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Validade</label>
                <Input type="date" value={formValidUntil} onChange={(e) => setFormValidUntil(e.target.value)} />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Primário</label>
                <select
                  value={formIsPrimary ? "yes" : "no"}
                  onChange={(e) => setFormIsPrimary(e.target.value === "yes")}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="no">Não</option>
                  <option value="yes">Sim</option>
                </select>
              </div>
              <div className="space-y-2">
                <label className="text-xs font-semibold text-muted-foreground">Ativo</label>
                <select
                  value={formActive ? "yes" : "no"}
                  onChange={(e) => setFormActive(e.target.value === "yes")}
                  className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] hover:border-black/[0.12] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
                >
                  <option value="yes">Sim</option>
                  <option value="no">Não</option>
                </select>
              </div>
            </div>
          </div>

          <SheetFooter>
            <div className="flex items-center justify-between gap-2">
              <div>
                {editing ? (
                  <Button variant="destructive" onClick={() => void remove()} disabled={deleting}>
                    {deleting ? "Excluindo..." : "Excluir"}
                  </Button>
                ) : null}
              </div>
              <div className="flex items-center gap-2">
                <Button variant="outline" onClick={() => setDrawerOpen(false)}>
                  Cancelar
                </Button>
                <Button onClick={() => void save()} disabled={saving}>
                  {saving ? "Salvando..." : "Salvar"}
                </Button>
              </div>
            </div>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </SecondScreenCard>
  );
}

function titleFromEntity() {
  return "Clientes";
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

function onlyDigits(v: string) {
  return v.replace(/\D/g, "");
}

function formatCpf(raw: string) {
  const d = onlyDigits(raw).slice(0, 11);
  return d
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d{1,2})$/, "$1-$2");
}

function formatCnpj(raw: string) {
  const d = onlyDigits(raw).slice(0, 14);
  return d
    .replace(/^(\d{2})(\d)/, "$1.$2")
    .replace(/^(\d{2})\.(\d{3})(\d)/, "$1.$2.$3")
    .replace(/\.(\d{3})(\d)/, ".$1/$2")
    .replace(/(\d{4})(\d)/, "$1-$2");
}

function formatRg(raw: string) {
  const d = onlyDigits(raw).slice(0, 9);
  return d
    .replace(/(\d{2})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d)/, "$1.$2")
    .replace(/(\d{3})(\d{1})$/, "$1-$2");
}

function formatDocumentoByTipo(tipo: string | undefined, raw: string) {
  if (tipo === "pj") return formatCnpj(raw);
  return formatCpf(raw);
}

function daysBetween(fromIso?: string | null, to = new Date()) {
  if (!fromIso) return null;
  const from = new Date(fromIso);
  if (Number.isNaN(from.getTime())) return null;
  const diff = to.getTime() - from.getTime();
  return Math.max(0, Math.floor(diff / (1000 * 60 * 60 * 24)));
}

function stableSeed(input: string) {
  let hash = 0;
  for (let i = 0; i < input.length; i += 1) {
    hash = (hash * 31 + input.charCodeAt(i)) | 0;
  }
  return Math.abs(hash);
}

function formatBRL(value: number) {
  return value.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export default function ClientesDetailPage() {
  const router = useRouter();
  const params = useParams<{ id: string }>();
  const id = params?.id ?? "";
  const { can } = usePermissions();

  const [activeTab, setActiveTab] = useState<string>("general");
  const [showDeleteConfirm, setShowDeleteConfirm] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);

  const adapter = useMemo(
    () => createRegistryAdapter<ClienteData>("clientes"),
    []
  );

  const [record, setRecord] = useState<RegistryRecord<ClienteData> | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [isEditing, setIsEditing] = useState(false);
  const [draft, setDraft] = useState<ClienteData | null>(null);
  const [isSaving, setIsSaving] = useState(false);

  const [sales, setSales] = useState<any[]>([]);
  const [loadingSales, setLoadingSales] = useState(false);

  useEffect(() => {
    if (!id) return;
    setLoadingSales(true);
    fetch(`/api/sales?customerId=${encodeURIComponent(id)}`)
      .then(res => res.json())
      .then(data => {
        const list = data?.items ?? data ?? [];
        setSales(list);
      })
      .catch(() => {})
      .finally(() => setLoadingSales(false));
  }, [id]);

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
      })
      .catch(() => {
        const mock = getMockClienteRecordById(id);
        if (!alive) return;
        setRecord(mock);
      })
      .finally(() => {
        if (!alive) return;
        setLoading(false);
      });

    return () => {
      alive = false;
    };
  }, [adapter, id]);

  const title = titleFromEntity();
  const customerCtx = useMemo(
    () => ({
      customerId: record?.id,
      customerBranchId: record?.branchName,
      customerStatus: record?.status
    }),
    [record]
  );
  const canDelete = can("customers.delete");
  const canUploadAttachment = can("customers.edit");

  const uiTabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "general", label: "Geral" },
      { id: "commercial", label: "Comercial" },
      { id: "purchases", label: "Compras" },
      { id: "prescriptions", label: "Receitas" },
      { id: "serviceOrders", label: "OS / Serviços" },
      { id: "attachments", label: "Anexos" },
      { id: "history", label: "Histórico" }
    ],
    []
  );

  const panels = useMemo(() => {
    const data = record?.data;
    const editingData = (isEditing ? draft : data) ?? data;
    const lastPurchaseLabel = data?.lastPurchase ? new Date(data.lastPurchase).toLocaleDateString("pt-BR") : "—";
    const daysWithoutBuying = daysBetween(data?.lastPurchase);
    const createdLabel = record?.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—";

    const osInProgress = (record as any)?.osInProgress ?? 0;
    const totalSpentValue = (record as any)?.totalSpent ?? 0;
    const frequencyLabel =
      daysWithoutBuying == null
        ? "—"
        : daysWithoutBuying <= 15
          ? "Alta"
          : daysWithoutBuying <= 45
            ? "Média"
            : "Baixa";

    const kpis: KpiItem[] = [
      {
        id: "customer-total-spent",
        label: "Total gastos",
        value: formatBRL(totalSpentValue),
        trend: "neutral"
      },
      {
        id: "customer-last-purchase",
        label: "Última compra",
        value: lastPurchaseLabel,
        trend: "neutral"
      },
      {
        id: "customer-frequency",
        label: "Frequência",
        value: frequencyLabel,
        trend: "neutral"
      },
      {
        id: "customer-days-without-buying",
        label: "Dias sem comprar",
        value: daysWithoutBuying != null ? String(daysWithoutBuying) : "—",
        trend: daysWithoutBuying != null && daysWithoutBuying > 45 ? "down" : "neutral",
        tone: daysWithoutBuying != null && daysWithoutBuying > 60 ? "warning" : undefined
      },
      {
        id: "customer-os-open",
        label: "OS em andamento",
        value: String(osInProgress),
        trend: osInProgress > 0 ? "neutral" : "up"
      }
    ];

    const historyTimeline = (
      <SecondScreenCard title="Histórico">
        <div className="space-y-4">
          {data?.lastPurchase ? (
            <div className="relative pl-6">
              <div className="absolute left-[7px] top-[6px] h-full w-px bg-border/60" />
              <div className="absolute left-0 top-[2px] h-3.5 w-3.5 rounded-full bg-[rgba(249,115,22,0.18)] ring-2 ring-[rgba(249,115,22,0.22)]" />
              <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.7] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <div className="text-sm font-semibold text-foreground">Última compra registrada</div>
                  <div className="text-xs font-medium text-muted-foreground">{lastPurchaseLabel}</div>
                </div>
                <div className="mt-1 text-sm text-muted-foreground">
                  {daysWithoutBuying != null ? `${daysWithoutBuying} dias sem comprar` : "—"}
                </div>
              </div>
            </div>
          ) : null}

          {(record?.audit ?? []).length ? (
            <div className="relative pl-6">
              <div className="absolute left-[7px] top-[6px] h-full w-px bg-border/60" />
              {(record?.audit ?? []).slice(0, 12).map((entry, idx) => {
                const label = entry.date ? new Date(entry.date).toLocaleDateString("pt-BR") : "—";
                return (
                  <div key={entry.id ?? idx} className="relative pb-4">
                    <div className="absolute left-0 top-[2px] h-3.5 w-3.5 rounded-full bg-muted ring-2 ring-muted/60" />
                    <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.7] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="text-sm font-semibold text-foreground">{entry.action}</div>
                        <div className="text-xs font-medium text-muted-foreground">{label}</div>
                      </div>
                      <div className="mt-1 text-sm text-muted-foreground">{entry.userName ?? "Sistema"}</div>
                    </div>
                  </div>
                );
              })}
            </div>
          ) : (
            <div className="rounded-[14px] border border-dashed border-border/60 bg-white/[0.45] dark:bg-white/[0.03] p-8 text-center text-sm text-muted-foreground">
              Nenhuma interação registrada ainda.
            </div>
          )}
        </div>
      </SecondScreenCard>
    );

    return {
      general: (
        <SecondScreenCard title="Dados do cliente" description="Visão geral do perfil, comportamento e observações.">
          {record && editingData ? (
            <div className="space-y-4">
              <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-5">
                {kpis.map((item, index) => (
                  <KpiCard key={item.id} item={item} index={index} compact />
                ))}
              </div>
              <div className="grid gap-3 lg:grid-cols-3">
                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Código</div>
                  <div className="mt-2 font-semibold text-foreground">{editingData.code ?? "—"}</div>
                  <div className="mt-1 text-xs text-muted-foreground">Cliente desde {createdLabel}</div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Perfil</div>
                  <div className="mt-2">
                    {isEditing ? (
                      <Select
                        value={editingData.tipo ?? "pf"}
                        onValueChange={(v) => {
                          if (!draft) return;
                          const nextTipo = v as any;
                          if (nextTipo === "pj") {
                            setDraft({ ...draft, tipo: nextTipo, rg: "", ieIsento: draft.ieIsento ?? false, ie: draft.ie ?? "" });
                          } else {
                            setDraft({ ...draft, tipo: nextTipo, ie: "", ieIsento: false });
                          }
                        }}
                      >
                        <SelectTrigger className="h-9 w-full rounded-xl">
                          <SelectValue placeholder="Tipo" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="pf">PF</SelectItem>
                          <SelectItem value="pj">PJ</SelectItem>
                          <SelectItem value="vip">VIP</SelectItem>
                        </SelectContent>
                      </Select>
                    ) : (
                      <div className="font-semibold text-foreground">{editingData.tipo?.toUpperCase() ?? "—"}</div>
                    )}
                  </div>
                  <div className="mt-2 text-xs text-muted-foreground">
                    Tags: {(editingData.tags ?? []).length ? editingData.tags.join(", ") : "—"}
                  </div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 text-sm shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Observações</div>
                  <div className="mt-2">
                    {isEditing ? (
                      <textarea
                        value={draft?.notes ?? ""}
                        onChange={(e) => draft && setDraft({ ...draft, notes: e.target.value })}
                        className="min-h-[84px] w-full resize-none rounded-xl border border-input bg-background px-3 py-2 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
                      />
                    ) : (
                      <div className="text-sm font-medium text-foreground">
                        {record.notes?.trim() ? record.notes : editingData.notes?.trim() ? editingData.notes : "—"}
                      </div>
                    )}
                  </div>
                </div>
              </div>

              <div className="grid gap-3 lg:grid-cols-2">
                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Identificação</div>
                  <div className="mt-3 grid gap-3 sm:grid-cols-2">
                    <div>
                      <div className="text-xs text-muted-foreground">Nome</div>
                      {isEditing ? (
                        <Input
                          value={draft?.name ?? ""}
                          onChange={(e) => draft && setDraft({ ...draft, name: e.target.value })}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.name ?? "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">
                        {(editingData.tipo ?? "pf") === "pj" ? "CNPJ" : "CPF"}
                      </div>
                      {isEditing ? (
                        <Input
                          value={formatDocumentoByTipo(draft?.tipo ?? editingData.tipo, draft?.document ?? "")}
                          onChange={(e) => draft && setDraft({ ...draft, document: onlyDigits(e.target.value) })}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">
                          {editingData.document?.trim()
                            ? formatDocumentoByTipo(editingData.tipo, editingData.document)
                            : "—"}
                        </div>
                      )}
                    </div>

                    {(editingData.tipo ?? "pf") !== "pj" ? (
                      <div>
                        <div className="text-xs text-muted-foreground">RG</div>
                        {isEditing ? (
                          <Input
                            value={formatRg(draft?.rg ?? "")}
                            onChange={(e) => {
                              if (!draft) return;
                              setDraft({ ...draft, rg: onlyDigits(e.target.value) });
                            }}
                            className="mt-1"
                          />
                        ) : (
                          <div className="mt-1 text-sm font-semibold text-foreground">
                            {editingData.rg?.trim() ? formatRg(editingData.rg) : "—"}
                          </div>
                        )}
                      </div>
                    ) : (
                      <>
                        <div>
                          <div className="text-xs text-muted-foreground">Inscrição Estadual (IE)</div>
                          {isEditing ? (
                            <Input
                              value={draft?.ie ?? ""}
                              disabled={!!draft?.ieIsento}
                              onChange={(e) => {
                                if (!draft) return;
                                setDraft({ ...draft, ie: onlyDigits(e.target.value) });
                              }}
                              className="mt-1"
                            />
                          ) : (
                            <div className="mt-1 text-sm font-semibold text-foreground">
                              {editingData.ieIsento ? "ISENTO" : editingData.ie?.trim() ? onlyDigits(editingData.ie) : "—"}
                            </div>
                          )}
                        </div>
                        <div>
                          <div className="text-xs text-muted-foreground">IE</div>
                          {isEditing ? (
                            <Select
                              value={draft?.ieIsento ? "isento" : "informar"}
                              onValueChange={(v) => {
                                if (!draft) return;
                                const nextIsento = v === "isento";
                                setDraft({
                                  ...draft,
                                  ieIsento: nextIsento,
                                  ie: nextIsento ? "" : draft.ie ?? ""
                                });
                              }}
                            >
                              <SelectTrigger className="mt-1 h-9 w-full rounded-xl">
                                <SelectValue placeholder="Selecione" />
                              </SelectTrigger>
                              <SelectContent>
                                <SelectItem value="informar">Informar</SelectItem>
                                <SelectItem value="isento">ISENTO</SelectItem>
                              </SelectContent>
                            </Select>
                          ) : (
                            <div className="mt-1 text-sm font-semibold text-foreground">
                              {editingData.ieIsento ? "ISENTO" : "Informar"}
                            </div>
                          )}
                        </div>
                      </>
                    )}
                  </div>
                </div>

                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Contato</div>
                  <div className="mt-3 grid gap-3 sm:grid-cols-2">
                    <div>
                      <div className="text-xs text-muted-foreground">Telefone</div>
                      {isEditing ? (
                        <Input
                          value={draft?.contact?.phone ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, contact: { ...draft.contact, phone: e.target.value.replace(/\D/g, "") } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{formatPhoneBR(editingData.contact?.phone)}</div>
                      )}
                    </div>
                    <div>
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
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.contact?.email ?? "—"}</div>
                      )}
                    </div>
                    <div className="sm:col-span-2">
                      <div className="text-xs text-muted-foreground">Contato</div>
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
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.contact?.name ?? "—"}</div>
                      )}
                    </div>
                  </div>
                </div>
              </div>

              <div className="grid gap-3 lg:grid-cols-2">
                <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                  <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Endereço</div>
                  <div className="mt-3 grid gap-3 sm:grid-cols-2">
                    <div>
                      <div className="text-xs text-muted-foreground">CEP</div>
                      {isEditing ? (
                        <Input
                          value={draft?.address?.cep ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, address: { ...draft.address, cep: e.target.value.replace(/\D/g, "") } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.cep ?? "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">Número</div>
                      {isEditing ? (
                        <Input
                          value={draft?.address?.number ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, address: { ...draft.address, number: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.number ?? "—"}</div>
                      )}
                    </div>
                    <div className="sm:col-span-2">
                      <div className="text-xs text-muted-foreground">Rua</div>
                      {isEditing ? (
                        <Input
                          value={draft?.address?.street ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, address: { ...draft.address, street: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.street ?? "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">Bairro</div>
                      {isEditing ? (
                        <Input
                          value={draft?.address?.neighborhood ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, address: { ...draft.address, neighborhood: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.neighborhood ?? "—"}</div>
                      )}
                    </div>
                    <div>
                      <div className="text-xs text-muted-foreground">Complemento</div>
                      {isEditing ? (
                        <Input
                          value={draft?.address?.complement ?? ""}
                          onChange={(e) => {
                            if (!draft) return;
                            setDraft({ ...draft, address: { ...draft.address, complement: e.target.value } });
                          }}
                          className="mt-1"
                        />
                      ) : (
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.complement ?? "—"}</div>
                      )}
                    </div>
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
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.city ?? "—"}</div>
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
                        <div className="mt-1 text-sm font-semibold text-foreground">{editingData.address?.state ?? "—"}</div>
                      )}
                    </div>
                  </div>
                </div>

                <div className="space-y-3">
                  <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                    <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Financeiro</div>
                    <div className="mt-3 grid gap-3 sm:grid-cols-2">
                      <div>
                        <div className="text-xs text-muted-foreground">Convênio</div>
                        {isEditing ? (
                          <Input
                            value={draft?.convenio ?? ""}
                            onChange={(e) => draft && setDraft({ ...draft, convenio: e.target.value })}
                            className="mt-1"
                          />
                        ) : (
                          <div className="mt-1 text-sm font-semibold text-foreground">{editingData.convenio ?? "—"}</div>
                        )}
                      </div>
                      <div>
                        <div className="text-xs text-muted-foreground">Tags</div>
                        {isEditing ? (
                          <Input
                            value={(draft?.tags ?? []).join(", ")}
                            onChange={(e) => {
                              if (!draft) return;
                              const tags = e.target.value
                                .split(",")
                                .map((t) => t.trim())
                                .filter(Boolean);
                              setDraft({ ...draft, tags });
                            }}
                            className="mt-1"
                          />
                        ) : (
                          <div className="mt-1 text-sm font-semibold text-foreground">
                            {(editingData.tags ?? []).length ? editingData.tags.join(", ") : "—"}
                          </div>
                        )}
                      </div>
                    </div>
                  </div>

                  <div className="rounded-[14px] border border-black/[0.06] dark:border-white/[0.08] bg-white/[0.55] dark:bg-white/[0.03] p-4 shadow-[0_1px_2px_rgba(15,23,42,0.04)]">
                    <div className="text-[10.5px] font-semibold uppercase tracking-[0.12em] text-muted-foreground/75">Comportamento</div>
                    <div className="mt-2 grid gap-2 sm:grid-cols-2">
                      <div>
                        <div className="text-xs text-muted-foreground">Última compra</div>
                        <div className="mt-1 text-sm font-semibold text-foreground">{lastPurchaseLabel}</div>
                      </div>
                      <div>
                        <div className="text-xs text-muted-foreground">Dias sem comprar</div>
                        <div className="mt-1 text-sm font-semibold text-foreground">{daysWithoutBuying != null ? daysWithoutBuying : "—"}</div>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          ) : (
            <div className="text-sm text-muted-foreground">{loading ? "Carregando..." : "—"}</div>
          )}
        </SecondScreenCard>
      ),
      commercial: record ? <CustomerAgreementLinksPanel customerId={record.id} /> : null,
      purchases: (
        <SecondScreenCard title="Compras" description="Resumo de compras e comportamento de recorrência.">
          {loadingSales ? (
            <div className="py-8 text-center text-sm text-muted-foreground flex flex-col items-center gap-2">
              <div className="animate-spin rounded-full h-6 w-6 border-b-2 border-orange-500"></div>
              <span>Carregando histórico...</span>
            </div>
          ) : sales.length === 0 ? (
            <div className="rounded-2xl border border-dashed border-slate-200 bg-slate-50 p-8 text-center text-sm text-slate-500">
              Nenhuma compra vinculada para exibir.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm text-slate-600">
                <thead className="bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500 border-b border-slate-100">
                  <tr>
                    <th className="p-4">Nº Venda</th>
                    <th className="p-4">Data</th>
                    <th className="p-4">Forma Pagto</th>
                    <th className="p-4 text-right">Total</th>
                    <th className="p-4 text-center">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {sales.map((sale) => (
                    <tr key={sale.id} className="hover:bg-slate-50/50 transition-colors">
                      <td className="p-4 font-mono font-bold text-slate-900">
                        #{sale.saleNumber ?? sale.id.substring(0, 8)}
                      </td>
                      <td className="p-4">
                        {new Date(sale.soldAt ?? sale.createdAt).toLocaleDateString("pt-BR")}
                      </td>
                      <td className="p-4 text-xs font-semibold text-slate-500">
                        {sale.notes && sale.notes.includes("Pagamento:") 
                          ? sale.notes.split("Pagamento:")[1].split("|")[0].trim() 
                          : "Dinheiro"}
                      </td>
                      <td className="p-4 text-right font-bold text-slate-900">
                        {formatBRL(sale.totalAmount ?? 0)}
                      </td>
                      <td className="p-4 text-center">
                        <span className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-semibold ${
                          sale.status?.toLowerCase() === "completed" 
                            ? "bg-emerald-50 text-emerald-700 border border-emerald-100" 
                            : "bg-slate-50 text-slate-700 border border-slate-100"
                        }`}>
                          {sale.status?.toLowerCase() === "completed" ? "Concluída" : "Pendente"}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </SecondScreenCard>
      ),
      prescriptions: (
        <SecondScreenCard title="Receitas" description="Receitas oftalmológicas vinculadas ao cliente.">
          <div className="rounded-2xl border border-dashed border-slate-200 bg-slate-50 p-8 text-center text-sm text-slate-500">
            Nenhuma receita vinculada para exibir.
          </div>
        </SecondScreenCard>
      ),
      serviceOrders: (
        <SecondScreenCard title="OS / Serviços" description="Ordens de serviço e status de acompanhamento.">
          <div className="rounded-2xl border border-dashed border-slate-200 bg-slate-50 p-8 text-center text-sm text-slate-500">
            Nenhuma OS vinculada para exibir.
          </div>
        </SecondScreenCard>
      ),
      attachments: (
        <RegistryAttachmentsPanel
          attachments={record?.attachments ?? []}
          onUpload={canUploadAttachment ? async (file) => {
            if (!record) return;
            const updated = await adapter.uploadAttachment({ id: record.id, file, auditNote: "Upload de anexo (clientes)" });
            setRecord(updated);
          } : undefined}
        />
      ),
      history: historyTimeline
    } as Record<string, ReactNode>;
  }, [adapter, canUploadAttachment, draft, isEditing, loading, record]);

  return (
    <SecondScreenLayout
      title="Detalhes do cliente"
      description={loading ? "Carregando..." : undefined}
      backHref="/cadastros/clientes"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros/clientes" },
        { label: "Clientes", href: "/cadastros/clientes" },
        { label: title },
      ]}
      footer={
        record ? (
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2">
              <PermissionBadge kind="sensitive">Acesso Controlado</PermissionBadge>
              {!canUploadAttachment ? <PermissionBadge kind="readonly">Anexos somente leitura</PermissionBadge> : null}
            </div>
          </div>
        ) : null
      }
    >
      {error ? (
        <div className="mb-5 rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
          {error}
        </div>
      ) : null}

      {record ? (
        <SecondScreenCard>
          <div className="p-1">
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0">
                <div className="flex flex-wrap items-center gap-2">
                  <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                    {record.data.code}
                  </div>
                  <div className="h-1 w-1 rounded-full bg-muted-foreground/40" />
                  <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-muted-foreground/75">
                    {record.branchName ?? "—"}
                  </div>
                </div>

                <h2 className="mt-2 text-[1.55rem] font-bold tracking-tight text-foreground leading-tight truncate">
                  {record.data.name}
                </h2>

                <div className="mt-3 flex flex-wrap items-center gap-2">
                  <span className="inline-flex items-center rounded-full border border-slate-200 bg-white px-2.5 py-1 text-xs font-semibold text-foreground">
                    {record.status === "active" ? "Ativo" : record.status === "inactive" ? "Inativo" : "Bloqueado"}
                  </span>
                  <span className="inline-flex items-center rounded-full border border-slate-200 bg-white px-2.5 py-1 text-xs font-semibold text-foreground">
                    {record.data.tipo ? record.data.tipo.toUpperCase() : "—"}
                  </span>
                  {record.data.convenio ? (
                    <span className="inline-flex items-center rounded-full border border-slate-200 bg-white px-2.5 py-1 text-xs font-semibold text-foreground">
                      {record.data.convenio}
                    </span>
                  ) : null}
                </div>

                <div className="mt-4 flex flex-wrap items-center gap-x-4 gap-y-2 text-sm text-muted-foreground">
                  <span className="inline-flex items-center gap-2">
                    <Phone className="h-4 w-4" />
                    {formatPhoneBR(record.data.contact?.phone)}
                  </span>
                  <span className="inline-flex items-center gap-2">
                    <MapPin className="h-4 w-4" />
                    {record.data.address?.city ?? "—"}
                  </span>
                  <span className="inline-flex items-center gap-2">
                    <Calendar className="h-4 w-4" />
                    Cliente desde {record.createdAt ? new Date(record.createdAt).toLocaleDateString("pt-BR") : "—"}
                  </span>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-end gap-2">
                <Button
                  variant="outline"
                  size="icon"
                  onClick={() => router.push("/cadastros/clientes")}
                  className="h-10 w-10 rounded-full"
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
                      return;
                    }
                  }}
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
                    >
                      Cancelar
                    </Button>
                    <Button
                      disabled={isSaving}
                      onClick={async () => {
                        if (!record || !draft) return;
                        if (!draft.name?.trim()) {
                          toast.error("Preencha o nome do cliente");
                          return;
                        }

                        const tipo = (draft.tipo ?? "pf") as string;
                        const docDigits = onlyDigits(draft.document ?? "");
                        if (tipo === "pj") {
                          if (docDigits.length !== 14) {
                            toast.error("Informe um CNPJ válido (14 dígitos)");
                            return;
                          }
                        } else {
                          if (docDigits.length !== 11) {
                            toast.error("Informe um CPF válido (11 dígitos)");
                            return;
                          }
                        }

                        const normalizedDraft: ClienteData = {
                          ...draft,
                          document: docDigits,
                          rg: tipo === "pj" ? "" : onlyDigits(draft.rg ?? ""),
                          ieIsento: tipo === "pj" ? !!draft.ieIsento : false,
                          ie: tipo === "pj" ? (draft.ieIsento ? "" : onlyDigits(draft.ie ?? "")) : ""
                        };

                        setIsSaving(true);
                        try {
                          const updated = await adapter.update({
                            id: record.id,
                            version: record.version,
                            data: normalizedDraft,
                            auditNote: "Edição rápida (clientes)",
                            changedFields: ["data"]
                          });
                          setRecord(updated);
                          setIsEditing(false);
                          setDraft(null);
                          toast.success("Cliente atualizado");
                        } catch (err: any) {
                          toast.error("Não foi possível salvar", {
                            description: err?.message ?? "Erro inesperado"
                          });
                        } finally {
                          setIsSaving(false);
                        }
                      }}
                      className="bg-orange-500 text-white hover:bg-orange-600"
                    >
                      Salvar
                    </Button>
                  </>
                ) : null}

                <Button
                  variant="outline"
                  onClick={() => {
                    if (!record) return;
                    router.push(`/cadastros/clientes/bloqueios?customerId=${encodeURIComponent(record.id)}`);
                  }}
                >
                  Bloqueios
                </Button>
                <Button
                  variant="outline"
                  onClick={() => {
                    if (!record) return;
                    router.push(`/cadastros/clientes/limites-credito?customerId=${encodeURIComponent(record.id)}`);
                  }}
                >
                  Limites de crédito
                </Button>
                <Button onClick={() => router.push("/pdv/balcao")} className="bg-orange-500 text-white hover:bg-orange-600">
                  <ShoppingBag className="mr-2 h-4 w-4" />
                  Nova venda
                </Button>
                <Button variant="outline" onClick={() => router.push("/ordens-servico")}>
                  <Wrench className="mr-2 h-4 w-4" />
                  Nova OS
                </Button>
                <Button
                  variant="outline"
                  onClick={() => {
                    const digits = record.data.contact?.phone?.replace(/\D/g, "");
                    if (!digits) return;
                    window.open(`https://wa.me/55${digits}`, "_blank", "noopener,noreferrer");
                  }}
                >
                  <MessageCircle className="mr-2 h-4 w-4" />
                  WhatsApp
                </Button>

                {canDelete ? (
                  <Button
                    variant="destructive"
                    onClick={() => setShowDeleteConfirm(true)}
                    className="gap-2"
                  >
                    Excluir
                  </Button>
                ) : null}
              </div>
            </div>


          </div>
        </SecondScreenCard>
      ) : null}

      <div className="mt-6">
        <SecondScreenTabs
          items={uiTabs as any}
          value={activeTab}
          onValueChange={setActiveTab}
          panels={panels as any}
        />
      </div>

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
              Tem certeza de que deseja excluir o cadastro de{" "}
              <strong className="text-foreground">{record?.data?.name}</strong>? Esta ação
              removerá o cliente do sistema e não poderá ser desfeita.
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
                    description: err?.message ?? "Você não possui permissão para excluir este cliente ou ocorreu um erro."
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
    </SecondScreenLayout>
  );
}

