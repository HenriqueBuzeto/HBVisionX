"use client";

import { useCallback, useEffect, useMemo, useState } from "react";
import { useParams } from "next/navigation";
import { toast } from "sonner";

import { SecondScreenCard, SecondScreenLayout, SecondScreenTabs } from "@/components/second-screen";
import type { RegistryTabItem } from "@/components/registry/registryTypes";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Sheet, SheetContent, SheetDescription, SheetFooter, SheetHeader, SheetTitle } from "@/components/ui/sheet";

type DiscountTableDto = {
  id: string;
  name: string;
  description?: string | null;
  scope: string;
  discountType: string;
  discountValue?: number | null;
  validFrom?: string | null;
  validUntil?: string | null;
  isCumulative: boolean;
  requiresApproval: boolean;
  active: boolean;
  createdAt?: string;
  updatedAt?: string;
};

type DiscountTableRuleDto = {
  id: string;
  discountTableId: string;
  productCategoryId?: string | null;
  productBrandId?: string | null;
  productId?: string | null;
  discountType: string;
  discountValue?: number | null;
  requiresApproval: boolean;
  validFrom?: string | null;
  validUntil?: string | null;
  active: boolean;
  createdAt?: string;
  updatedAt?: string;
};

type DiscountTableLinkedCustomerDto = {
  customerId: string;
  name: string;
  cpf?: string | null;
  phone?: string | null;
  originBranchName?: string | null;
  active: boolean;
};

type DiscountTableLinkedGroupDto = {
  groupId: string;
  name: string;
  active: boolean;
};

type DiscountTableLinkedAgreementDto = {
  agreementId: string;
  name: string;
  code?: string | null;
  active: boolean;
};

type GroupDto = {
  id: string;
  name: string;
  active: boolean;
};

type AgreementDto = {
  id: string;
  name: string;
  code?: string | null;
  active: boolean;
};

type RegistryCustomerRecord = {
  id: string;
  status: "active" | "inactive" | "blocked";
  data: {
    name?: string;
    document?: string;
    contact?: {
      phone?: string;
    };
  };
};

type RuleFormState = {
  productCategoryId: string;
  productBrandId: string;
  productId: string;
  discountType: "percentage" | "fixed_value";
  discountValue: string;
  requiresApproval: boolean;
  validFrom: string;
  validUntil: string;
  active: boolean;
};

function emptyRuleForm(): RuleFormState {
  return {
    productCategoryId: "",
    productBrandId: "",
    productId: "",
    discountType: "percentage",
    discountValue: "",
    requiresApproval: false,
    validFrom: "",
    validUntil: "",
    active: true
  };
}

function toOptionalDecimal(value: string) {
  const v = value.trim();
  if (!v) return null;
  const normalized = v.replace(",", ".");
  const n = Number(normalized);
  if (!Number.isFinite(n)) return null;
  return n;
}

function normalizeUuidOrNull(value: string) {
  const v = value.trim();
  return v ? v : null;
}

export default function DiscountTableDetailPage() {
  const params = useParams<{ id: string }>();
  const id = String(params?.id ?? "");

  const [loading, setLoading] = useState(true);
  const [record, setRecord] = useState<DiscountTableDto | null>(null);
  const [activeTab, setActiveTab] = useState("general");

  const [rulesLoading, setRulesLoading] = useState(false);
  const [rules, setRules] = useState<DiscountTableRuleDto[]>([]);
  const [rulesError, setRulesError] = useState<string | null>(null);

  const [ruleDrawerOpen, setRuleDrawerOpen] = useState(false);
  const [ruleEditing, setRuleEditing] = useState<DiscountTableRuleDto | null>(null);
  const [ruleForm, setRuleForm] = useState<RuleFormState>(emptyRuleForm);
  const [ruleSaving, setRuleSaving] = useState(false);
  const [ruleDeleting, setRuleDeleting] = useState(false);

  const [linkedCustomersLoading, setLinkedCustomersLoading] = useState(false);
  const [linkedCustomers, setLinkedCustomers] = useState<DiscountTableLinkedCustomerDto[]>([]);
  const [linkedCustomersError, setLinkedCustomersError] = useState<string | null>(null);
  const [linkedCustomersPage, setLinkedCustomersPage] = useState(1);
  const linkedCustomersPageSize = 20;
  const [linkedCustomersTotal, setLinkedCustomersTotal] = useState(0);

  const [customerSearchQ, setCustomerSearchQ] = useState("");
  const [customerSearchLoading, setCustomerSearchLoading] = useState(false);
  const [customerSearchResults, setCustomerSearchResults] = useState<RegistryCustomerRecord[]>([]);
  const [selectedCustomerId, setSelectedCustomerId] = useState<string>("");

  const [linkedGroupsLoading, setLinkedGroupsLoading] = useState(false);
  const [linkedGroups, setLinkedGroups] = useState<DiscountTableLinkedGroupDto[]>([]);
  const [linkedGroupsError, setLinkedGroupsError] = useState<string | null>(null);
  const [linkedGroupsPage, setLinkedGroupsPage] = useState(1);
  const linkedGroupsPageSize = 20;
  const [linkedGroupsTotal, setLinkedGroupsTotal] = useState(0);
  const [groupSearchQ, setGroupSearchQ] = useState("");
  const [groupSearchLoading, setGroupSearchLoading] = useState(false);
  const [groupSearchResults, setGroupSearchResults] = useState<GroupDto[]>([]);
  const [selectedGroupId, setSelectedGroupId] = useState<string>("");

  const [linkedAgreementsLoading, setLinkedAgreementsLoading] = useState(false);
  const [linkedAgreements, setLinkedAgreements] = useState<DiscountTableLinkedAgreementDto[]>([]);
  const [linkedAgreementsError, setLinkedAgreementsError] = useState<string | null>(null);
  const [linkedAgreementsPage, setLinkedAgreementsPage] = useState(1);
  const linkedAgreementsPageSize = 20;
  const [linkedAgreementsTotal, setLinkedAgreementsTotal] = useState(0);
  const [agreementSearchQ, setAgreementSearchQ] = useState("");
  const [agreementSearchLoading, setAgreementSearchLoading] = useState(false);
  const [agreementSearchResults, setAgreementSearchResults] = useState<AgreementDto[]>([]);
  const [selectedAgreementId, setSelectedAgreementId] = useState<string>("");

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      try {
        const res = await fetch(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}`, { method: "GET" });
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar tabela");

        if (!cancelled) setRecord(payload as DiscountTableDto);
      } catch (e: any) {
        if (!cancelled) {
          setRecord(null);
          toast.error("Falha ao carregar", { description: e?.message ?? "Erro" });
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    if (id) void load();
    return () => {
      cancelled = true;
    };
  }, [id]);

  const loadLinkedGroups = useCallback(async () => {
    setLinkedGroupsLoading(true);
    setLinkedGroupsError(null);
    try {
      const url = new URL(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/grupos`, window.location.origin);
      url.searchParams.set("page", String(linkedGroupsPage));
      url.searchParams.set("pageSize", String(linkedGroupsPageSize));
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar grupos vinculados");
      const items = Array.isArray(payload?.items) ? (payload.items as DiscountTableLinkedGroupDto[]) : [];
      const total = typeof payload?.total === "number" ? payload.total : items.length;
      setLinkedGroups(items);
      setLinkedGroupsTotal(total);
    } catch (e: any) {
      setLinkedGroups([]);
      setLinkedGroupsTotal(0);
      setLinkedGroupsError(e?.message ?? "Falha ao carregar grupos vinculados");
    } finally {
      setLinkedGroupsLoading(false);
    }
  }, [id, linkedGroupsPage, linkedGroupsPageSize]);

  const loadLinkedAgreements = useCallback(async () => {
    setLinkedAgreementsLoading(true);
    setLinkedAgreementsError(null);
    try {
      const url = new URL(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/convenios`, window.location.origin);
      url.searchParams.set("page", String(linkedAgreementsPage));
      url.searchParams.set("pageSize", String(linkedAgreementsPageSize));
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar convênios vinculados");
      const items = Array.isArray(payload?.items) ? (payload.items as DiscountTableLinkedAgreementDto[]) : [];
      const total = typeof payload?.total === "number" ? payload.total : items.length;
      setLinkedAgreements(items);
      setLinkedAgreementsTotal(total);
    } catch (e: any) {
      setLinkedAgreements([]);
      setLinkedAgreementsTotal(0);
      setLinkedAgreementsError(e?.message ?? "Falha ao carregar convênios vinculados");
    } finally {
      setLinkedAgreementsLoading(false);
    }
  }, [id, linkedAgreementsPage, linkedAgreementsPageSize]);

  const loadLinkedCustomers = useCallback(async () => {
    setLinkedCustomersLoading(true);
    setLinkedCustomersError(null);
    try {
      const url = new URL(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/clientes`, window.location.origin);
      url.searchParams.set("page", String(linkedCustomersPage));
      url.searchParams.set("pageSize", String(linkedCustomersPageSize));
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar clientes vinculados");
      const items = Array.isArray(payload?.items) ? (payload.items as DiscountTableLinkedCustomerDto[]) : [];
      const total = typeof payload?.total === "number" ? payload.total : items.length;
      setLinkedCustomers(items);
      setLinkedCustomersTotal(total);
    } catch (e: any) {
      setLinkedCustomers([]);
      setLinkedCustomersTotal(0);
      setLinkedCustomersError(e?.message ?? "Falha ao carregar clientes vinculados");
    } finally {
      setLinkedCustomersLoading(false);
    }
  }, [id, linkedCustomersPage, linkedCustomersPageSize]);

  const loadRules = useCallback(async () => {
    setRulesLoading(true);
    setRulesError(null);
    try {
      const res = await fetch(`/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/regras`, { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar regras");

      const list = Array.isArray(payload) ? (payload as DiscountTableRuleDto[]) : [];
      setRules(list);
    } catch (e: any) {
      setRules([]);
      setRulesError(e?.message ?? "Falha ao carregar regras");
    } finally {
      setRulesLoading(false);
    }
  }, [id]);

  useEffect(() => {
    if (!id) return;
    if (activeTab !== "rules") return;
    void loadRules();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeTab, id]);

  useEffect(() => {
    if (!id) return;
    if (activeTab !== "customers") return;
    void loadLinkedCustomers();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeTab, id, linkedCustomersPage]);

  useEffect(() => {
    if (!id) return;
    if (activeTab !== "groups") return;
    void loadLinkedGroups();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeTab, id, linkedGroupsPage]);

  useEffect(() => {
    if (!id) return;
    if (activeTab !== "agreements") return;
    void loadLinkedAgreements();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeTab, id, linkedAgreementsPage]);

  const openCreateRule = () => {
    setRuleEditing(null);
    setRuleForm(emptyRuleForm());
    setRuleDrawerOpen(true);
  };

  const openEditRule = (row: DiscountTableRuleDto) => {
    setRuleEditing(row);
    setRuleForm({
      productCategoryId: row.productCategoryId ?? "",
      productBrandId: row.productBrandId ?? "",
      productId: row.productId ?? "",
      discountType: (row.discountType as any) === "fixed_value" ? "fixed_value" : "percentage",
      discountValue: typeof row.discountValue === "number" ? String(row.discountValue) : "",
      requiresApproval: Boolean(row.requiresApproval),
      validFrom: row.validFrom ?? "",
      validUntil: row.validUntil ?? "",
      active: Boolean(row.active)
    });
    setRuleDrawerOpen(true);
  };

  const saveRule = useCallback(async () => {
    if (ruleSaving) return;

    setRuleSaving(true);
    try {
      const body = {
        productCategoryId: normalizeUuidOrNull(ruleForm.productCategoryId),
        productBrandId: normalizeUuidOrNull(ruleForm.productBrandId),
        productId: normalizeUuidOrNull(ruleForm.productId),
        discountType: ruleForm.discountType,
        discountValue: toOptionalDecimal(ruleForm.discountValue),
        requiresApproval: ruleForm.requiresApproval,
        validFrom: ruleForm.validFrom.trim() || null,
        validUntil: ruleForm.validUntil.trim() || null,
        active: ruleForm.active
      };

      const isEdit = Boolean(ruleEditing?.id);
      const url = isEdit
        ? `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/regras/${encodeURIComponent(ruleEditing!.id)}`
        : `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/regras`;
      const method = isEdit ? "PUT" : "POST";

      const res = await fetch(url, {
        method,
        headers: { "content-type": "application/json" },
        body: JSON.stringify(body)
      });

      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao salvar regra");

      toast.success(isEdit ? "Regra atualizada" : "Regra criada");
      setRuleDrawerOpen(false);
      await loadRules();
    } catch (e: any) {
      toast.error("Falha ao salvar", { description: e?.message ?? "Erro" });
    } finally {
      setRuleSaving(false);
    }
  }, [id, loadRules, ruleEditing, ruleForm, ruleSaving]);

  const deleteRule = useCallback(async () => {
    if (ruleDeleting) return;
    if (!ruleEditing?.id) return;

    setRuleDeleting(true);
    try {
      const res = await fetch(
        `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/regras/${encodeURIComponent(ruleEditing.id)}`,
        { method: "DELETE" }
      );
      if (res.status !== 204) {
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao excluir regra");
      }

      toast.success("Regra excluída");
      setRuleDrawerOpen(false);
      await loadRules();
    } catch (e: any) {
      toast.error("Falha ao excluir", { description: e?.message ?? "Erro" });
    } finally {
      setRuleDeleting(false);
    }
  }, [id, loadRules, ruleDeleting, ruleEditing]);

  const searchCustomers = useCallback(async () => {
    const q = customerSearchQ.trim();
    if (q.length < 2) {
      setCustomerSearchResults([]);
      setSelectedCustomerId("");
      return;
    }

    setCustomerSearchLoading(true);
    try {
      const url = new URL("/api/cadastros/clientes", window.location.origin);
      url.searchParams.set("q", q);
      url.searchParams.set("page", "1");
      url.searchParams.set("pageSize", "20");
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao buscar clientes");

      const items = Array.isArray(payload?.items) ? (payload.items as RegistryCustomerRecord[]) : [];
      setCustomerSearchResults(items);
      if (items.length === 1) {
        setSelectedCustomerId(String(items[0].id));
      }
    } catch (e: any) {
      setCustomerSearchResults([]);
      toast.error("Falha ao buscar", { description: e?.message ?? "Erro" });
    } finally {
      setCustomerSearchLoading(false);
    }
  }, [customerSearchQ]);

  useEffect(() => {
    if (activeTab !== "customers") return;
    const t = setTimeout(() => {
      void searchCustomers();
    }, 250);
    return () => clearTimeout(t);
  }, [activeTab, searchCustomers]);

  const linkCustomer = useCallback(async () => {
    const customerId = selectedCustomerId.trim();
    if (!customerId) return;
    try {
      const res = await fetch(
        `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/clientes/${encodeURIComponent(customerId)}`,
        { method: "POST" }
      );
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao vincular cliente");
      toast.success("Cliente vinculado");
      setCustomerSearchQ("");
      setCustomerSearchResults([]);
      setSelectedCustomerId("");
      await loadLinkedCustomers();
    } catch (e: any) {
      toast.error("Falha ao vincular", { description: e?.message ?? "Erro" });
    }
  }, [id, loadLinkedCustomers, selectedCustomerId]);

  const unlinkCustomer = useCallback(
    async (customerId: string) => {
      try {
        const res = await fetch(
          `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/clientes/${encodeURIComponent(customerId)}`,
          { method: "DELETE" }
        );
        if (res.status !== 204) {
          const payload = await res.json().catch(() => null);
          if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao remover vínculo");
        }
        toast.success("Vínculo removido");
        await loadLinkedCustomers();
      } catch (e: any) {
        toast.error("Falha ao remover", { description: e?.message ?? "Erro" });
      }
    },
    [id, loadLinkedCustomers]
  );

  const searchGroups = useCallback(async () => {
    const q = groupSearchQ.trim();
    if (q.length < 2) {
      setGroupSearchResults([]);
      setSelectedGroupId("");
      return;
    }

    setGroupSearchLoading(true);
    try {
      const url = new URL("/api/cadastros/clientes-grupos", window.location.origin);
      url.searchParams.set("q", q);
      url.searchParams.set("page", "1");
      url.searchParams.set("pageSize", "20");
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao buscar grupos");

      const rawItems = Array.isArray(payload?.items) ? payload.items : Array.isArray(payload?.Items) ? payload.Items : [];
      const items = (rawItems as any[]).map((g) => ({
        id: String(g.id ?? g.Id),
        name: String(g.name ?? g.Name ?? ""),
        active: Boolean(g.active ?? g.Active ?? true)
      })) as GroupDto[];

      setGroupSearchResults(items);
      if (items.length === 1) setSelectedGroupId(items[0].id);
    } catch (e: any) {
      setGroupSearchResults([]);
      toast.error("Falha ao buscar", { description: e?.message ?? "Erro" });
    } finally {
      setGroupSearchLoading(false);
    }
  }, [groupSearchQ]);

  useEffect(() => {
    if (activeTab !== "groups") return;
    const t = setTimeout(() => {
      void searchGroups();
    }, 250);
    return () => clearTimeout(t);
  }, [activeTab, searchGroups]);

  const linkGroup = useCallback(async () => {
    const groupId = selectedGroupId.trim();
    if (!groupId) return;
    try {
      const res = await fetch(
        `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/grupos/${encodeURIComponent(groupId)}`,
        { method: "POST" }
      );
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao vincular grupo");
      toast.success("Grupo vinculado");
      setGroupSearchQ("");
      setGroupSearchResults([]);
      setSelectedGroupId("");
      await loadLinkedGroups();
    } catch (e: any) {
      toast.error("Falha ao vincular", { description: e?.message ?? "Erro" });
    }
  }, [id, loadLinkedGroups, selectedGroupId]);

  const unlinkGroup = useCallback(
    async (groupId: string) => {
      try {
        const res = await fetch(
          `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/grupos/${encodeURIComponent(groupId)}`,
          { method: "DELETE" }
        );
        if (res.status !== 204) {
          const payload = await res.json().catch(() => null);
          if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao remover vínculo");
        }
        toast.success("Vínculo removido");
        await loadLinkedGroups();
      } catch (e: any) {
        toast.error("Falha ao remover", { description: e?.message ?? "Erro" });
      }
    },
    [id, loadLinkedGroups]
  );

  const searchAgreements = useCallback(async () => {
    const q = agreementSearchQ.trim();
    if (q.length < 2) {
      setAgreementSearchResults([]);
      setSelectedAgreementId("");
      return;
    }

    setAgreementSearchLoading(true);
    try {
      const url = new URL("/api/cadastros/clientes/convenios", window.location.origin);
      url.searchParams.set("query", q);
      url.searchParams.set("page", "1");
      url.searchParams.set("pageSize", "20");
      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao buscar convênios");

      const data = payload?.data ?? payload;
      const rawItems = Array.isArray(data?.items)
        ? data.items
        : Array.isArray(data?.Items)
          ? data.Items
          : Array.isArray(data?.items)
            ? data.items
            : Array.isArray(data)
              ? data
              : Array.isArray(payload?.Items)
                ? payload.Items
                : [];

      const items = (rawItems as any[]).map((a) => ({
        id: String(a.id ?? a.Id),
        name: String(a.name ?? a.Name ?? ""),
        code: (a.code ?? a.Code ?? null) as any,
        active: Boolean(a.active ?? a.Active ?? true)
      })) as AgreementDto[];

      setAgreementSearchResults(items);
      if (items.length === 1) setSelectedAgreementId(items[0].id);
    } catch (e: any) {
      setAgreementSearchResults([]);
      toast.error("Falha ao buscar", { description: e?.message ?? "Erro" });
    } finally {
      setAgreementSearchLoading(false);
    }
  }, [agreementSearchQ]);

  useEffect(() => {
    if (activeTab !== "agreements") return;
    const t = setTimeout(() => {
      void searchAgreements();
    }, 250);
    return () => clearTimeout(t);
  }, [activeTab, searchAgreements]);

  const linkAgreement = useCallback(async () => {
    const agreementId = selectedAgreementId.trim();
    if (!agreementId) return;
    try {
      const res = await fetch(
        `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/convenios/${encodeURIComponent(agreementId)}`,
        { method: "POST" }
      );
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao vincular convênio");
      toast.success("Convênio vinculado");
      setAgreementSearchQ("");
      setAgreementSearchResults([]);
      setSelectedAgreementId("");
      await loadLinkedAgreements();
    } catch (e: any) {
      toast.error("Falha ao vincular", { description: e?.message ?? "Erro" });
    }
  }, [id, loadLinkedAgreements, selectedAgreementId]);

  const unlinkAgreement = useCallback(
    async (agreementId: string) => {
      try {
        const res = await fetch(
          `/api/cadastros/clientes/tabelas-desconto/${encodeURIComponent(id)}/convenios/${encodeURIComponent(agreementId)}`,
          { method: "DELETE" }
        );
        if (res.status !== 204) {
          const payload = await res.json().catch(() => null);
          if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao remover vínculo");
        }
        toast.success("Vínculo removido");
        await loadLinkedAgreements();
      } catch (e: any) {
        toast.error("Falha ao remover", { description: e?.message ?? "Erro" });
      }
    },
    [id, loadLinkedAgreements]
  );

  const tabs: RegistryTabItem[] = useMemo(
    () => [
      { id: "general", label: "Dados gerais" },
      { id: "rules", label: "Regras" },
      { id: "customers", label: "Clientes" },
      { id: "groups", label: "Grupos" },
      { id: "agreements", label: "Convênios" },
      { id: "audit", label: "Auditoria" }
    ],
    []
  );

  const panels = useMemo(() => {
    return {
      general: (
        <SecondScreenCard title="Dados gerais" description="Informações principais da tabela.">
          <div className="grid grid-cols-2 gap-4 text-sm">
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Nome</div>
              <div className="mt-1 font-semibold text-foreground">{record?.name ?? "—"}</div>
            </div>
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Ativo</div>
              <div className="mt-1 font-semibold text-foreground">{record ? (record.active ? "Sim" : "Não") : loading ? "Carregando..." : "—"}</div>
            </div>
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Escopo</div>
              <div className="mt-1 font-semibold text-foreground">{record?.scope ?? "—"}</div>
            </div>
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Tipo</div>
              <div className="mt-1 font-semibold text-foreground">{record?.discountType ?? "—"}</div>
            </div>
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Valor</div>
              <div className="mt-1 font-semibold text-foreground">{typeof record?.discountValue === "number" ? String(record.discountValue) : "—"}</div>
            </div>
            <div>
              <div className="text-xs font-semibold text-muted-foreground">Vigência</div>
              <div className="mt-1 font-semibold text-foreground">{record ? `${record.validFrom ?? "—"} → ${record.validUntil ?? "—"}` : "—"}</div>
            </div>
          </div>
        </SecondScreenCard>
      ),
      rules: (
        <SecondScreenCard title="Regras" description="As regras refinam a tabela por categoria/marca/produto. Campos de categoria/marca/produto são opcionais.">
          <div className="mb-4 flex items-center justify-between gap-2">
            <div className="text-xs text-muted-foreground">
              {rulesLoading ? "Carregando..." : `${rules.length} regra(s)`}
            </div>
            <Button onClick={openCreateRule} disabled={rulesLoading}>
              Nova regra
            </Button>
          </div>

          {rulesError ? (
            <div className="mb-4 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              {rulesError}
            </div>
          ) : null}

          <div className="overflow-hidden rounded-[14px] border border-black/[0.06] dark:border-white/[0.08]">
            <div className="grid grid-cols-12 gap-2 bg-muted/30 px-4 py-2 text-xs font-semibold text-muted-foreground">
              <div className="col-span-3">Escopo</div>
              <div className="col-span-2">Tipo</div>
              <div className="col-span-2">Valor</div>
              <div className="col-span-2">Vigência</div>
              <div className="col-span-1">Aprovação</div>
              <div className="col-span-1">Ativo</div>
              <div className="col-span-1 text-right">Ações</div>
            </div>

            {rulesLoading ? (
              <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
            ) : rules.length ? (
              <div className="divide-y divide-black/[0.06] dark:divide-white/[0.06]">
                {rules.map((r) => {
                  const scope = [
                    r.productId ? `Produto: ${r.productId}` : null,
                    !r.productId && r.productBrandId ? `Marca: ${r.productBrandId}` : null,
                    !r.productId && !r.productBrandId && r.productCategoryId ? `Categoria: ${r.productCategoryId}` : null,
                    !r.productId && !r.productBrandId && !r.productCategoryId ? "Geral" : null
                  ].filter(Boolean)[0];

                  const valueLabel =
                    r.discountType === "fixed_value"
                      ? typeof r.discountValue === "number"
                        ? new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" }).format(r.discountValue)
                        : "—"
                      : typeof r.discountValue === "number"
                        ? `${r.discountValue}%`
                        : "—";

                  const validity = `${r.validFrom ?? "—"} → ${r.validUntil ?? "—"}`;

                  return (
                    <div key={r.id} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                      <div className="col-span-3">
                        <div className="font-semibold text-foreground">{scope}</div>
                      </div>
                      <div className="col-span-2 text-muted-foreground">{r.discountType === "fixed_value" ? "Valor fixo" : "Percentual"}</div>
                      <div className="col-span-2 text-muted-foreground">{valueLabel}</div>
                      <div className="col-span-2 text-muted-foreground">{validity}</div>
                      <div className="col-span-1">{r.requiresApproval ? "Sim" : "Não"}</div>
                      <div className="col-span-1">{r.active ? "Sim" : "Não"}</div>
                      <div className="col-span-1 flex justify-end">
                        <Button variant="outline" size="sm" onClick={() => openEditRule(r)}>
                          Editar
                        </Button>
                      </div>
                    </div>
                  );
                })}
              </div>
            ) : (
              <div className="p-6 text-sm text-muted-foreground">Nenhuma regra cadastrada.</div>
            )}
          </div>

          <Sheet open={ruleDrawerOpen} onOpenChange={setRuleDrawerOpen}>
            <SheetContent className="sm:max-w-[720px]">
              <SheetHeader>
                <SheetTitle>{ruleEditing ? "Editar regra" : "Nova regra"}</SheetTitle>
                <SheetDescription>Refine a tabela por categoria, marca ou produto (opcional). Se deixar vazio, a regra será geral.</SheetDescription>
              </SheetHeader>

              <div className="px-4 pb-2 space-y-4">
                <div className="grid grid-cols-3 gap-3">
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Categoria (UUID)</label>
                    <Input value={ruleForm.productCategoryId} onChange={(e) => setRuleForm((p) => ({ ...p, productCategoryId: e.target.value }))} placeholder="Opcional" />
                  </div>
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Marca (UUID)</label>
                    <Input value={ruleForm.productBrandId} onChange={(e) => setRuleForm((p) => ({ ...p, productBrandId: e.target.value }))} placeholder="Opcional" />
                  </div>
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Produto (UUID)</label>
                    <Input value={ruleForm.productId} onChange={(e) => setRuleForm((p) => ({ ...p, productId: e.target.value }))} placeholder="Opcional" />
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Tipo de desconto</label>
                    <select
                      value={ruleForm.discountType}
                      onChange={(e) => setRuleForm((p) => ({ ...p, discountType: e.target.value as any }))}
                      className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                    >
                      <option value="percentage">Percentual</option>
                      <option value="fixed_value">Valor fixo</option>
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Valor</label>
                    <Input value={ruleForm.discountValue} onChange={(e) => setRuleForm((p) => ({ ...p, discountValue: e.target.value }))} placeholder="Ex.: 10 ou 25,5" />
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Vigência inicial</label>
                    <Input type="date" value={ruleForm.validFrom} onChange={(e) => setRuleForm((p) => ({ ...p, validFrom: e.target.value }))} />
                  </div>
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Vigência final</label>
                    <Input type="date" value={ruleForm.validUntil} onChange={(e) => setRuleForm((p) => ({ ...p, validUntil: e.target.value }))} />
                  </div>
                </div>

                <div className="grid grid-cols-2 gap-3">
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Exige aprovação</label>
                    <select
                      value={ruleForm.requiresApproval ? "yes" : "no"}
                      onChange={(e) => setRuleForm((p) => ({ ...p, requiresApproval: e.target.value === "yes" }))}
                      className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
                    >
                      <option value="no">Não</option>
                      <option value="yes">Sim</option>
                    </select>
                  </div>
                  <div className="space-y-2">
                    <label className="text-xs font-semibold text-muted-foreground">Ativo</label>
                    <select
                      value={ruleForm.active ? "yes" : "no"}
                      onChange={(e) => setRuleForm((p) => ({ ...p, active: e.target.value === "yes" }))}
                      className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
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
                    {ruleEditing ? (
                      <Button variant="destructive" onClick={() => void deleteRule()} disabled={ruleDeleting}>
                        {ruleDeleting ? "Excluindo..." : "Excluir"}
                      </Button>
                    ) : null}
                  </div>
                  <div className="flex items-center gap-2">
                    <Button variant="outline" onClick={() => setRuleDrawerOpen(false)}>
                      Cancelar
                    </Button>
                    <Button onClick={() => void saveRule()} disabled={ruleSaving}>
                      {ruleSaving ? "Salvando..." : "Salvar"}
                    </Button>
                  </div>
                </div>
              </SheetFooter>
            </SheetContent>
          </Sheet>
        </SecondScreenCard>
      ),
      customers: (
        <SecondScreenCard title="Clientes" description="Tabela vinculada a estes clientes.">
          <div className="mb-4 grid grid-cols-12 gap-2 items-end">
            <div className="col-span-9">
              <label className="text-xs font-semibold text-muted-foreground">Buscar cliente</label>
              <Input
                value={customerSearchQ}
                onChange={(e) => setCustomerSearchQ(e.target.value)}
                placeholder="Digite nome ou CPF/CNPJ..."
              />
            </div>
            <div className="col-span-3">
              <label className="text-xs font-semibold text-muted-foreground">Selecionar</label>
              <select
                value={selectedCustomerId}
                onChange={(e) => setSelectedCustomerId(e.target.value)}
                className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
              >
                <option value="">{customerSearchLoading ? "Buscando..." : "Selecione"}</option>
                {customerSearchResults.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.data?.name ?? "—"}
                    {c.data?.document ? ` (${c.data.document})` : ""}
                    {c.data?.contact?.phone ? ` - ${c.data?.contact?.phone}` : ""}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="mb-6 flex justify-end">
            <Button onClick={() => void linkCustomer()} disabled={!selectedCustomerId}>
              Vincular
            </Button>
          </div>

          {linkedCustomersError ? (
            <div className="mb-4 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              {linkedCustomersError}
            </div>
          ) : null}

          <div className="overflow-hidden rounded-[14px] border border-black/[0.06] dark:border-white/[0.08]">
            <div className="grid grid-cols-12 gap-2 bg-muted/30 px-4 py-2 text-xs font-semibold text-muted-foreground">
              <div className="col-span-4">Cliente</div>
              <div className="col-span-3">CPF/CNPJ</div>
              <div className="col-span-2">Telefone</div>
              <div className="col-span-2">Status</div>
              <div className="col-span-1">Origem</div>
              <div className="col-span-1 text-right">Ações</div>
            </div>

            {linkedCustomersLoading ? (
              <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
            ) : linkedCustomers.length ? (
              <div className="divide-y divide-black/[0.06] dark:divide-white/[0.06]">
                {linkedCustomers.map((c) => (
                  <div key={c.customerId} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                    <div className="col-span-4 font-semibold text-foreground">{c.name}</div>
                    <div className="col-span-3 text-muted-foreground">{c.cpf ?? "—"}</div>
                    <div className="col-span-2 text-muted-foreground">{c.phone ?? "—"}</div>
                    <div className="col-span-2">{c.active ? "Ativo" : "Inativo"}</div>
                    <div className="col-span-1 text-muted-foreground">{c.originBranchName ?? "—"}</div>
                    <div className="col-span-1 flex justify-end">
                      <Button variant="outline" size="sm" onClick={() => void unlinkCustomer(c.customerId)}>
                        Remover
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="p-6 text-sm text-muted-foreground">Nenhum cliente vinculado.</div>
            )}
          </div>

          <div className="mt-4">
            <RegistryPagination
              page={linkedCustomersPage}
              pageSize={linkedCustomersPageSize}
              total={linkedCustomersTotal}
              onPageChange={(p) => setLinkedCustomersPage(p)}
            />
          </div>
        </SecondScreenCard>
      ),
      groups: (
        <SecondScreenCard title="Grupos" description="Tabela vinculada a estes grupos.">
          <div className="mb-4 grid grid-cols-12 gap-2 items-end">
            <div className="col-span-9">
              <label className="text-xs font-semibold text-muted-foreground">Buscar grupo</label>
              <Input
                value={groupSearchQ}
                onChange={(e) => setGroupSearchQ(e.target.value)}
                placeholder="Digite o nome do grupo..."
              />
            </div>
            <div className="col-span-3">
              <label className="text-xs font-semibold text-muted-foreground">Selecionar</label>
              <select
                value={selectedGroupId}
                onChange={(e) => setSelectedGroupId(e.target.value)}
                className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
              >
                <option value="">{groupSearchLoading ? "Buscando..." : "Selecione"}</option>
                {groupSearchResults.map((g) => (
                  <option key={g.id} value={g.id}>
                    {g.name}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="mb-6 flex justify-end">
            <Button onClick={() => void linkGroup()} disabled={!selectedGroupId}>
              Vincular
            </Button>
          </div>

          {linkedGroupsError ? (
            <div className="mb-4 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              {linkedGroupsError}
            </div>
          ) : null}

          <div className="overflow-hidden rounded-[14px] border border-black/[0.06] dark:border-white/[0.08]">
            <div className="grid grid-cols-12 gap-2 bg-muted/30 px-4 py-2 text-xs font-semibold text-muted-foreground">
              <div className="col-span-9">Grupo</div>
              <div className="col-span-2">Status</div>
              <div className="col-span-1 text-right">Ações</div>
            </div>

            {linkedGroupsLoading ? (
              <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
            ) : linkedGroups.length ? (
              <div className="divide-y divide-black/[0.06] dark:divide-white/[0.06]">
                {linkedGroups.map((g) => (
                  <div key={g.groupId} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                    <div className="col-span-9 font-semibold text-foreground">{g.name}</div>
                    <div className="col-span-2">{g.active ? "Ativo" : "Inativo"}</div>
                    <div className="col-span-1 flex justify-end">
                      <Button variant="outline" size="sm" onClick={() => void unlinkGroup(g.groupId)}>
                        Remover
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="p-6 text-sm text-muted-foreground">Nenhum grupo vinculado.</div>
            )}
          </div>

          <div className="mt-4">
            <RegistryPagination
              page={linkedGroupsPage}
              pageSize={linkedGroupsPageSize}
              total={linkedGroupsTotal}
              onPageChange={(p) => setLinkedGroupsPage(p)}
            />
          </div>
        </SecondScreenCard>
      ),
      agreements: (
        <SecondScreenCard title="Convênios" description="Tabela vinculada a estes convênios.">
          <div className="mb-4 grid grid-cols-12 gap-2 items-end">
            <div className="col-span-9">
              <label className="text-xs font-semibold text-muted-foreground">Buscar convênio</label>
              <Input
                value={agreementSearchQ}
                onChange={(e) => setAgreementSearchQ(e.target.value)}
                placeholder="Digite nome ou código..."
              />
            </div>
            <div className="col-span-3">
              <label className="text-xs font-semibold text-muted-foreground">Selecionar</label>
              <select
                value={selectedAgreementId}
                onChange={(e) => setSelectedAgreementId(e.target.value)}
                className="h-10 w-full rounded-xl border border-black/[0.08] bg-white px-3 text-sm shadow-sm dark:border-white/[0.10] dark:bg-white/[0.05]"
              >
                <option value="">{agreementSearchLoading ? "Buscando..." : "Selecione"}</option>
                {agreementSearchResults.map((a) => (
                  <option key={a.id} value={a.id}>
                    {a.name}{a.code ? ` (${a.code})` : ""}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="mb-6 flex justify-end">
            <Button onClick={() => void linkAgreement()} disabled={!selectedAgreementId}>
              Vincular
            </Button>
          </div>

          {linkedAgreementsError ? (
            <div className="mb-4 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              {linkedAgreementsError}
            </div>
          ) : null}

          <div className="overflow-hidden rounded-[14px] border border-black/[0.06] dark:border-white/[0.08]">
            <div className="grid grid-cols-12 gap-2 bg-muted/30 px-4 py-2 text-xs font-semibold text-muted-foreground">
              <div className="col-span-7">Convênio</div>
              <div className="col-span-2">Código</div>
              <div className="col-span-2">Status</div>
              <div className="col-span-1 text-right">Ações</div>
            </div>

            {linkedAgreementsLoading ? (
              <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
            ) : linkedAgreements.length ? (
              <div className="divide-y divide-black/[0.06] dark:divide-white/[0.06]">
                {linkedAgreements.map((a) => (
                  <div key={a.agreementId} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                    <div className="col-span-7 font-semibold text-foreground">{a.name}</div>
                    <div className="col-span-2 text-muted-foreground">{a.code ?? "—"}</div>
                    <div className="col-span-2">{a.active ? "Ativo" : "Inativo"}</div>
                    <div className="col-span-1 flex justify-end">
                      <Button variant="outline" size="sm" onClick={() => void unlinkAgreement(a.agreementId)}>
                        Remover
                      </Button>
                    </div>
                  </div>
                ))}
              </div>
            ) : (
              <div className="p-6 text-sm text-muted-foreground">Nenhum convênio vinculado.</div>
            )}
          </div>

          <div className="mt-4">
            <RegistryPagination
              page={linkedAgreementsPage}
              pageSize={linkedAgreementsPageSize}
              total={linkedAgreementsTotal}
              onPageChange={(p) => setLinkedAgreementsPage(p)}
            />
          </div>
        </SecondScreenCard>
      ),
      audit: (
        <SecondScreenCard title="Auditoria" description="Histórico de alterações (a implementar).">
          <div className="rounded-2xl border border-dashed border-slate-200 bg-slate-50 p-8 text-center text-sm text-slate-500">
            Em breve
          </div>
        </SecondScreenCard>
      )
    };
  }, [
    agreementSearchLoading,
    agreementSearchQ,
    agreementSearchResults,
    customerSearchLoading,
    customerSearchQ,
    customerSearchResults,
    deleteRule,
    groupSearchLoading,
    groupSearchQ,
    groupSearchResults,
    linkAgreement,
    linkCustomer,
    linkGroup,
    linkedAgreements,
    linkedAgreementsError,
    linkedAgreementsLoading,
    linkedAgreementsPage,
    linkedAgreementsPageSize,
    linkedAgreementsTotal,
    linkedCustomers,
    linkedCustomersError,
    linkedCustomersLoading,
    linkedCustomersPage,
    linkedCustomersPageSize,
    linkedCustomersTotal,
    linkedGroups,
    linkedGroupsError,
    linkedGroupsLoading,
    linkedGroupsPage,
    linkedGroupsPageSize,
    linkedGroupsTotal,
    loading,
    record,
    ruleDeleting,
    ruleDrawerOpen,
    ruleEditing,
    ruleForm,
    ruleSaving,
    rules,
    rulesError,
    rulesLoading,
    saveRule,
    selectedAgreementId,
    selectedCustomerId,
    selectedGroupId,
    unlinkAgreement,
    unlinkCustomer,
    unlinkGroup
  ]);

  return (
    <SecondScreenLayout
      title={record?.name ?? "Tabela de desconto"}
      description={record?.description ?? ""}
      backHref="/cadastros/clientes/tabelas-desconto"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros" },
        { label: "Clientes", href: "/cadastros/clientes" },
        { label: "Tabelas de desconto", href: "/cadastros/clientes/tabelas-desconto" },
        { label: id || "Detalhes" }
      ]}
    >
      <SecondScreenTabs
        items={[
          { id: "general", label: "Dados gerais" },
          { id: "rules", label: "Regras" },
          { id: "customers", label: "Clientes" },
          { id: "groups", label: "Grupos" },
          { id: "agreements", label: "Convênios" },
          { id: "audit", label: "Auditoria" }
        ]}
        value={activeTab}
        onValueChange={setActiveTab}
        panels={panels as any}
      />
    </SecondScreenLayout>
  );
}
