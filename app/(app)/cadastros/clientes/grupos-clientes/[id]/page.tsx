"use client";

import { useCallback, useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { toast } from "sonner";

import { SecondScreenCard, SecondScreenLayout } from "@/components/second-screen";
import { RegistryPagination } from "@/components/registry/RegistryPagination";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

type RegistryCustomerRecord = {
  id: string;
  data?: {
    name?: string;
    document?: string;
    contact?: {
      phone?: string;
    };
  };
};

type GroupMemberDto = {
  customerId: string;
  name: string;
  cpf?: string | null;
  phone?: string | null;
  active: boolean;
  createdAt: string;
  updatedAt: string;
};

type MembersResponse = {
  items: GroupMemberDto[];
  total: number;
  page: number;
  pageSize: number;
};

export default function CustomerGroupDetailPage() {
  const router = useRouter();
  const params = useParams();
  const id = String((params as any)?.id ?? "");

  const [membersLoading, setMembersLoading] = useState(false);
  const [membersError, setMembersError] = useState<string | null>(null);
  const [members, setMembers] = useState<GroupMemberDto[]>([]);
  const [membersTotal, setMembersTotal] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 20;

  const [customerSearchQ, setCustomerSearchQ] = useState("");
  const [customerSearchLoading, setCustomerSearchLoading] = useState(false);
  const [customerSearchResults, setCustomerSearchResults] = useState<RegistryCustomerRecord[]>([]);
  const [selectedCustomerId, setSelectedCustomerId] = useState<string>("");

  const loadMembers = useCallback(async () => {
    if (!id) return;
    setMembersLoading(true);
    setMembersError(null);
    try {
      const url = new URL(`/api/cadastros/clientes-grupos/${encodeURIComponent(id)}/membros`, window.location.origin);
      url.searchParams.set("page", String(page));
      url.searchParams.set("pageSize", String(pageSize));

      const res = await fetch(url.toString(), { method: "GET" });
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao carregar membros");

      const data = payload?.data ?? payload;
      const items = Array.isArray(data?.items) ? (data.items as GroupMemberDto[]) : Array.isArray(data?.Items) ? (data.Items as GroupMemberDto[]) : [];
      const total = typeof data?.total === "number" ? data.total : typeof data?.Total === "number" ? data.Total : items.length;
      const resPage = typeof data?.page === "number" ? data.page : typeof data?.Page === "number" ? data.Page : page;
      const resPageSize = typeof data?.pageSize === "number" ? data.pageSize : typeof data?.PageSize === "number" ? data.PageSize : pageSize;

      setMembers(items);
      setMembersTotal(total);
      setPage(resPage);
      void resPageSize;
    } catch (e: any) {
      setMembers([]);
      setMembersTotal(0);
      setMembersError(e?.message ?? "Falha ao carregar");
    } finally {
      setMembersLoading(false);
    }
  }, [id, page, pageSize]);

  useEffect(() => {
    void loadMembers();
  }, [loadMembers]);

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
    const t = setTimeout(() => {
      void searchCustomers();
    }, 250);
    return () => clearTimeout(t);
  }, [searchCustomers]);

  const linkMember = useCallback(async () => {
    const customerId = selectedCustomerId.trim();
    if (!customerId) return;
    try {
      const res = await fetch(
        `/api/cadastros/clientes-grupos/${encodeURIComponent(id)}/membros/${encodeURIComponent(customerId)}`,
        { method: "POST" }
      );
      const payload = await res.json().catch(() => null);
      if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao adicionar membro");

      toast.success("Membro adicionado");
      setCustomerSearchQ("");
      setCustomerSearchResults([]);
      setSelectedCustomerId("");
      setPage(1);
      await loadMembers();
    } catch (e: any) {
      toast.error("Falha ao adicionar", { description: e?.message ?? "Erro" });
    }
  }, [id, loadMembers, selectedCustomerId]);

  const unlinkMember = useCallback(
    async (customerId: string) => {
      try {
        const res = await fetch(
          `/api/cadastros/clientes-grupos/${encodeURIComponent(id)}/membros/${encodeURIComponent(customerId)}`,
          { method: "DELETE" }
        );
        const payload = await res.json().catch(() => null);
        if (!res.ok) throw new Error(payload?.message ?? payload?.error?.message ?? "Falha ao remover membro");

        toast.success("Membro removido");
        await loadMembers();
      } catch (e: any) {
        toast.error("Falha ao remover", { description: e?.message ?? "Erro" });
      }
    },
    [id, loadMembers]
  );

  return (
    <SecondScreenLayout
      title="Grupo de clientes"
      description="Gerencie os membros do grupo (membership real)."
      backHref="/cadastros/clientes/grupos-clientes"
      breadcrumbs={[
        { label: "Dashboard", href: "/dashboard" },
        { label: "Cadastros", href: "/cadastros" },
        { label: "Clientes", href: "/cadastros/clientes" },
        { label: "Grupos de clientes", href: "/cadastros/clientes/grupos-clientes" },
        { label: id || "Detalhes" },
      ]}
      secondaryActions={
        <Button variant="outline" type="button" onClick={() => router.push("/cadastros/clientes/grupos-clientes")}>
          Voltar
        </Button>
      }
    >
      <SecondScreenCard title="Membros" description="Clientes que fazem parte deste grupo.">
        <div className="mb-4 grid grid-cols-12 gap-2 items-end">
          <div className="col-span-9">
            <label className="text-xs font-semibold text-muted-foreground">Buscar cliente</label>
            <Input
              value={customerSearchQ}
              onChange={(e) => setCustomerSearchQ(e.target.value)}
              placeholder="Digite nome, CPF/CNPJ ou telefone..."
            />
          </div>
          <div className="col-span-3">
            <label className="text-xs font-semibold text-muted-foreground">Selecionar</label>
            <select
              value={selectedCustomerId}
              onChange={(e) => setSelectedCustomerId(e.target.value)}
              className="h-10 w-full rounded-xl border border-slate-200 bg-white px-3 text-sm shadow-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500/30"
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
          <Button onClick={() => void linkMember()} disabled={!selectedCustomerId}>
            Adicionar
          </Button>
        </div>

        {membersError ? (
          <div className="mb-4 rounded-xl border border-destructive/40 bg-destructive/10 px-4 py-3 text-sm text-destructive">
            {membersError}
          </div>
        ) : null}

        <div className="overflow-hidden rounded-2xl border border-slate-200/70">
          <div className="grid grid-cols-12 gap-2 bg-slate-50 px-4 py-2 text-xs font-semibold text-slate-600">
            <div className="col-span-4">Cliente</div>
            <div className="col-span-3">CPF/CNPJ</div>
            <div className="col-span-2">Telefone</div>
            <div className="col-span-2">Status</div>
            <div className="col-span-1 text-right">Ações</div>
          </div>

          {membersLoading ? (
            <div className="p-6 text-sm text-muted-foreground">Carregando...</div>
          ) : members.length ? (
            <div className="divide-y divide-slate-200/70">
              {members.map((m) => (
                <div key={m.customerId} className="grid grid-cols-12 gap-2 px-4 py-3 text-sm">
                  <div className="col-span-4 font-semibold text-foreground">{m.name}</div>
                  <div className="col-span-3 text-muted-foreground">{m.cpf ?? "—"}</div>
                  <div className="col-span-2 text-muted-foreground">{m.phone ?? "—"}</div>
                  <div className="col-span-2">{m.active ? "Ativo" : "Inativo"}</div>
                  <div className="col-span-1 flex justify-end">
                    <Button variant="outline" size="sm" onClick={() => void unlinkMember(m.customerId)}>
                      Remover
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          ) : (
            <div className="p-6 text-sm text-muted-foreground">Nenhum membro vinculado.</div>
          )}
        </div>

        <RegistryPagination
          page={page}
          pageSize={pageSize}
          total={membersTotal}
          onPageChange={(nextPage) => setPage(nextPage)}
        />
      </SecondScreenCard>
    </SecondScreenLayout>
  );
}
