"use client";

import { useEffect, useMemo, useState } from "react";
import { useRouter } from "next/navigation";
import { toast } from "sonner";
import { Cake, Calendar, Gift, MessageCircle, Search, User } from "lucide-react";
import { RegistryPageLayout } from "@/components/registry/RegistryPageLayout";
import { RegistryHeader } from "@/components/registry/RegistryHeader";
import { RegistryFiltersBar } from "@/components/registry/RegistryFiltersBar";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

type ClienteContact = {
  name: string;
  phone: string;
  email?: string;
};

type ClienteData = {
  code: string;
  name: string;
  document: string;
  contact: ClienteContact;
  birthDate?: string;
  tags: string[];
};

type RegistryRecord = {
  id: string;
  status: "active" | "inactive" | "blocked";
  createdAt: string;
  data: ClienteData;
};

export default function AniversariantesPage() {
  const router = useRouter();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [clients, setClients] = useState<RegistryRecord[]>([]);
  const [searchTerm, setSearchTerm] = useState("");
  const [monthFilter, setMonthFilter] = useState<string>("all");

  useEffect(() => {
    async function loadClients() {
      setLoading(true);
      setError(null);
      try {
        // Fetch up to 1000 clients for birthday consolidation
        const res = await fetch("/api/cadastros/clientes?page=1&pageSize=1000");
        if (!res.ok) throw new Error("Falha ao carregar listagem de clientes");
        const payload = await res.json();
        setClients(payload?.items ?? []);
      } catch (err: any) {
        setError(err?.message ?? "Erro ao carregar aniversariantes");
      } finally {
        setLoading(false);
      }
    }
    loadClients();
  }, []);

  const parsedBirthdays = useMemo(() => {
    const today = new Date();
    const currentMonth = today.getMonth() + 1;
    const currentDay = today.getDate();

    return clients
      .map((c) => {
        if (!c.data.birthDate) return null;
        const [yearStr, monthStr, dayStr] = c.data.birthDate.split("-");
        const birthYear = parseInt(yearStr);
        const birthMonth = parseInt(monthStr);
        const birthDay = parseInt(dayStr);

        if (isNaN(birthMonth) || isNaN(birthDay)) return null;

        // Calculate age
        let age = today.getFullYear() - birthYear;
        if (
          currentMonth < birthMonth ||
          (currentMonth === birthMonth && currentDay < birthDay)
        ) {
          age--;
        }

        // Days until next birthday calculation
        const nextBday = new Date(today.getFullYear(), birthMonth - 1, birthDay);
        if (nextBday < today && nextBday.toDateString() !== today.toDateString()) {
          nextBday.setFullYear(today.getFullYear() + 1);
        }
        const diffTime = Math.abs(nextBday.getTime() - today.getTime());
        const daysRemaining = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

        return {
          id: c.id,
          name: c.data.name,
          phone: c.data.contact?.phone ?? "",
          birthDate: c.data.birthDate,
          day: birthDay,
          month: birthMonth,
          ageCompleted: age + 1,
          daysRemaining: nextBday.toDateString() === today.toDateString() ? 0 : daysRemaining,
          status: c.status
        };
      })
      .filter((x): x is NonNullable<typeof x> => x !== null);
  }, [clients]);

  // Statistics
  const stats = useMemo(() => {
    const today = new Date();
    const currentMonth = today.getMonth() + 1;
    const currentDay = today.getDate();

    const hoje = parsedBirthdays.filter((x) => x.month === currentMonth && x.day === currentDay);
    const mes = parsedBirthdays.filter((x) => x.month === currentMonth);
    const totalCadastrado = parsedBirthdays.length;
    const totalSemData = clients.length - totalCadastrado;

    return {
      hoje: hoje.length,
      mes: mes.length,
      totalCadastrado,
      totalSemData
    };
  }, [parsedBirthdays, clients]);

  // Filter list
  const filteredBirthdays = useMemo(() => {
    return parsedBirthdays
      .filter((c) => {
        if (monthFilter !== "all" && c.month !== parseInt(monthFilter)) return false;
        if (searchTerm.trim()) {
          const match = c.name.toLowerCase().includes(searchTerm.toLowerCase());
          if (!match) return false;
        }
        return true;
      })
      .sort((a, b) => {
        // Sort by next upcoming birthday (days remaining)
        return a.daysRemaining - b.daysRemaining;
      });
  }, [parsedBirthdays, monthFilter, searchTerm]);

  const monthNames = [
    "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
    "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
  ];

  return (
    <RegistryPageLayout
      header={
        <RegistryHeader
          title="Aniversariantes"
          subtitle="Acompanhe os aniversários de seus clientes e dispare mensagens de felicitações."
          actions={<Button variant="outline" onClick={() => router.push("/cadastros/clientes")}>Voltar para Clientes</Button>}
          breadcrumbs={[
            { label: "Dashboard", href: "/dashboard" },
            { label: "Cadastros", href: "/cadastros" },
            { label: "Clientes", href: "/cadastros/clientes" },
            { label: "Aniversariantes" }
          ]}
        />
      }
    >
      <div className="space-y-6">
        {/* KPI Dashboard Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4 relative overflow-hidden">
            <div className="p-3 bg-red-50 text-red-500 rounded-xl">
              <Cake className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.hoje}</div>
              <div className="text-xs text-muted-foreground font-semibold">Aniversariantes Hoje</div>
            </div>
            <div className="absolute right-2 bottom-2 opacity-5">
              <Cake className="w-20 h-20" />
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4 relative overflow-hidden">
            <div className="p-3 bg-amber-50 text-amber-500 rounded-xl">
              <Gift className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.mes}</div>
              <div className="text-xs text-muted-foreground font-semibold">Aniversariantes do Mês</div>
            </div>
            <div className="absolute right-2 bottom-2 opacity-5">
              <Gift className="w-20 h-20" />
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4 relative overflow-hidden">
            <div className="p-3 bg-emerald-50 text-emerald-500 rounded-xl">
              <Calendar className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.totalCadastrado}</div>
              <div className="text-xs text-muted-foreground font-semibold">Datas Cadastradas</div>
            </div>
            <div className="absolute right-2 bottom-2 opacity-5">
              <Calendar className="w-20 h-20" />
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-sm flex items-center gap-4 relative overflow-hidden">
            <div className="p-3 bg-slate-50 text-slate-500 rounded-xl">
              <User className="w-6 h-6" />
            </div>
            <div>
              <div className="text-2xl font-bold text-slate-800">{stats.totalSemData}</div>
              <div className="text-xs text-muted-foreground font-semibold">Clientes sem Data</div>
            </div>
            <div className="absolute right-2 bottom-2 opacity-5">
              <User className="w-20 h-20" />
            </div>
          </div>
        </div>

        {/* Filters Bar */}
        <RegistryFiltersBar>
          <div className="flex flex-wrap items-end gap-3">
            <div className="min-w-[260px] flex-1">
              <Input
                value={searchTerm}
                placeholder="Buscar cliente por nome..."
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>
            <div className="w-[220px]">
              <select
                value={monthFilter}
                onChange={(e) => setMonthFilter(e.target.value)}
                className="flex h-10 w-full items-center justify-between gap-2 rounded-[12px] border border-black/[0.08] bg-white py-2 pr-2.5 pl-3 text-sm font-medium text-zinc-900 shadow-[0_1px_2px_rgba(15,23,42,0.04)] outline-none hover:bg-[#f9fafb] focus-visible:border-primary/40 dark:border-white/[0.10] dark:bg-white/[0.05] dark:text-zinc-100"
              >
                <option value="all">Todos os Meses</option>
                {monthNames.map((m, idx) => (
                  <option key={idx} value={String(idx + 1)}>{m}</option>
                ))}
              </select>
            </div>
            <Button
              variant="outline"
              onClick={() => {
                setSearchTerm("");
                setMonthFilter("all");
                toast.success("Filtros limpos");
              }}
            >
              Limpar
            </Button>
          </div>
        </RegistryFiltersBar>

        {/* Loading / Error States */}
        {loading ? (
          <div className="py-12 text-center text-slate-500">
            <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-orange-500 mx-auto mb-3"></div>
            <span>Carregando aniversariantes...</span>
          </div>
        ) : error ? (
          <div className="rounded-xl border border-destructive/50 bg-destructive/10 p-4 text-sm text-destructive">
            {error}
          </div>
        ) : filteredBirthdays.length === 0 ? (
          <div className="rounded-2xl border border-dashed border-slate-200 bg-white p-12 text-center text-slate-500 shadow-sm">
            <Gift className="w-12 h-12 text-slate-300 mx-auto mb-3" />
            <h4 className="font-semibold text-slate-700">Nenhum aniversariante encontrado</h4>
            <p className="text-xs text-muted-foreground mt-1">Tente ajustar seus filtros ou verifique se seus clientes possuem datas de aniversário cadastradas.</p>
          </div>
        ) : (
          /* Table of Birthdays */
          <div className="bg-white border border-slate-200 rounded-2xl overflow-hidden shadow-sm">
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-sm">
                <thead>
                  <tr className="bg-slate-50/50 border-b border-slate-100 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                    <th className="p-4">Cliente</th>
                    <th className="p-4">Data Nasc.</th>
                    <th className="p-4">Dia/Mês</th>
                    <th className="p-4">Idade Completa</th>
                    <th className="p-4">Status no Próximo Niver</th>
                    <th className="p-4 text-right">Ação</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {filteredBirthdays.map((row) => {
                    const nextAge = row.ageCompleted;
                    const formatBday = row.birthDate ? new Date(row.birthDate).toLocaleDateString("pt-BR") : "";
                    const isToday = row.daysRemaining === 0;

                    return (
                      <tr key={row.id} className="hover:bg-slate-50/30 transition-colors">
                        <td className="p-4">
                          <button
                            onClick={() => router.push(`/cadastros/clientes/${row.id}`)}
                            className="font-semibold text-slate-900 hover:text-orange-500 text-left"
                          >
                            {row.name}
                          </button>
                        </td>
                        <td className="p-4 text-slate-600">{formatBday}</td>
                        <td className="p-4 font-semibold text-slate-700">
                          {String(row.day).padStart(2, "0")}/{String(row.month).padStart(2, "0")}
                        </td>
                        <td className="p-4 text-slate-700">{nextAge} anos</td>
                        <td className="p-4">
                          {isToday ? (
                            <span className="inline-flex items-center gap-1.5 rounded-full bg-red-50 px-2.5 py-1 text-xs font-bold text-red-600 border border-red-100">
                              <span className="w-1.5 h-1.5 rounded-full bg-red-500 animate-pulse" />
                              Hoje! 🎉
                            </span>
                          ) : (
                            <span className="text-xs text-muted-foreground font-semibold">
                              Em {row.daysRemaining} dias
                            </span>
                          )}
                        </td>
                        <td className="p-4 text-right">
                          <Button
                            size="sm"
                            onClick={() => {
                              const cleanPhone = row.phone.replace(/\D/g, "");
                              if (!cleanPhone) {
                                toast.error("Cliente não possui telefone cadastrado");
                                return;
                              }
                              const message = encodeURIComponent(
                                `Olá ${row.name}! Nós da Ótica desejamos a você um feliz aniversário repleto de paz, saúde e conquistas. Parabéns pelo seu dia! 🎉🎂`
                              );
                              window.open(`https://wa.me/55${cleanPhone}?text=${message}`, "_blank");
                            }}
                            className="bg-emerald-500 text-white hover:bg-emerald-600 text-xs font-semibold gap-1.5 py-1 px-3 rounded-xl h-8"
                          >
                            <MessageCircle className="w-3.5 h-3.5" />
                            Parabenizar
                          </Button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </RegistryPageLayout>
  );
}
