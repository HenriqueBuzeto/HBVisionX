"use client";

import { useQuery } from "@tanstack/react-query";
import { apiFetch } from "@/lib/apiFetch";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Clock,
  Tv,
  RefreshCcw,
  Glasses,
  AlertTriangle,
  ArrowLeft,
  Building2
} from "lucide-react";
import Link from "next/link";
import type { OpticalServiceOrderDetail } from "@/features/optical-service-orders/types";

export default function OpticalAssemblyTvPage() {
  const branchId = "00000000-0000-0000-0000-000000000000";

  const { data: orders = [], refetch } = useQuery<OpticalServiceOrderDetail[]>({
    queryKey: ["optical-tv-orders", branchId],
    queryFn: async () => {
      return await apiFetch<OpticalServiceOrderDetail[]>(`/api/v1/branches/${branchId}/optical-service-orders`, {
        query: { pageSize: "100" }
      });
    },
    refetchInterval: 30000 // Refresh automático a cada 30 segundos
  });

  const readyOrders = orders.filter(o => o.status === "READY_FOR_DELIVERY");
  const inProductionOrders = orders.filter(o => o.status === "SENT_TO_LAB" || o.status === "IN_INSPECTION");
  const overdueOrders = orders.filter(o => o.isOverdue);

  return (
    <div className="min-h-screen bg-slate-950 text-white p-8 flex flex-col justify-between select-none">
      {/* Header Modo TV */}
      <div className="flex items-center justify-between border-b border-slate-800 pb-6">
        <div className="flex items-center gap-4">
          <Link href="/comercial/montagem">
            <Button variant="ghost" size="icon" className="text-slate-400 hover:text-white">
              <ArrowLeft className="h-6 w-6" />
            </Button>
          </Link>
          <div>
            <h1 className="text-3xl font-extrabold tracking-tight flex items-center gap-3 text-white">
              <Tv className="h-8 w-8 text-indigo-400" /> OFICINA & MONTAGEM ÓPTICA
            </h1>
            <p className="text-slate-400 text-sm mt-1">Painel Operacional em Tempo Real (Sem Dados Financeiros)</p>
          </div>
        </div>

        <div className="flex items-center gap-6">
          <div className="text-right">
            <p className="text-2xl font-mono font-bold text-indigo-400">
              {new Date().toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" })}
            </p>
            <p className="text-xs text-slate-400">{new Date().toLocaleDateString("pt-BR")}</p>
          </div>
          <Button variant="outline" size="sm" onClick={() => void refetch()} className="border-slate-800 text-slate-300">
            <RefreshCcw className="h-4 w-4 mr-2" /> Atualizar
          </Button>
        </div>
      </div>

      {/* Summary Operational Counters */}
      <div className="grid grid-cols-4 gap-6 my-6">
        <div className="rounded-2xl bg-slate-900/80 p-6 border border-slate-800">
          <p className="text-sm font-semibold uppercase tracking-wider text-slate-400">Total na Esteira</p>
          <p className="text-5xl font-black text-white mt-2">{orders.length}</p>
        </div>
        <div className="rounded-2xl bg-indigo-950/40 p-6 border border-indigo-900/50">
          <p className="text-sm font-semibold uppercase tracking-wider text-indigo-300">Em Produção / Lab</p>
          <p className="text-5xl font-black text-indigo-400 mt-2">{inProductionOrders.length}</p>
        </div>
        <div className="rounded-2xl bg-emerald-950/40 p-6 border border-emerald-900/50">
          <p className="text-sm font-semibold uppercase tracking-wider text-emerald-300">Prontas para Retirada</p>
          <p className="text-5xl font-black text-emerald-400 mt-2">{readyOrders.length}</p>
        </div>
        <div className="rounded-2xl bg-red-950/40 p-6 border border-red-900/50">
          <p className="text-sm font-semibold uppercase tracking-wider text-red-300">Ordens Atrasadas</p>
          <p className="text-5xl font-black text-red-400 mt-2">{overdueOrders.length}</p>
        </div>
      </div>

      {/* Main Grid View */}
      <div className="grid grid-cols-2 gap-8 flex-1">
        {/* Coluna 1: Prontas para Retirada */}
        <div className="rounded-2xl bg-slate-900/40 p-6 border border-slate-800/80 flex flex-col space-y-4">
          <h2 className="text-xl font-bold text-emerald-400 flex items-center gap-2">
            <Glasses className="h-6 w-6" /> PRONTAS PARA RETIRADA ({readyOrders.length})
          </h2>
          <div className="space-y-3 overflow-y-auto max-h-[500px] pr-2">
            {readyOrders.length === 0 ? (
              <p className="text-slate-500 text-sm">Nenhuma ordem nesta fila no momento.</p>
            ) : (
              readyOrders.map((os) => (
                <div key={os.id} className="rounded-xl bg-slate-900 p-4 border border-emerald-900/40 flex items-center justify-between">
                  <div>
                    <span className="font-mono text-lg font-bold text-emerald-300">#{os.orderNumber}</span>
                    <p className="text-white font-semibold">{os.customer.name}</p>
                    <p className="text-xs text-slate-400">Armação: {os.frame?.brand || "Própria"}</p>
                  </div>
                  <Badge className="bg-emerald-600 text-white text-xs px-3 py-1">PRONTA</Badge>
                </div>
              ))
            )}
          </div>
        </div>

        {/* Coluna 2: Em Produção / Laboratório */}
        <div className="rounded-2xl bg-slate-900/40 p-6 border border-slate-800/80 flex flex-col space-y-4">
          <h2 className="text-xl font-bold text-indigo-400 flex items-center gap-2">
            <Clock className="h-6 w-6" /> EM PRODUÇÃO / INSPEÇÃO ({inProductionOrders.length})
          </h2>
          <div className="space-y-3 overflow-y-auto max-h-[500px] pr-2">
            {inProductionOrders.length === 0 ? (
              <p className="text-slate-500 text-sm">Nenhuma ordem nesta fila no momento.</p>
            ) : (
              inProductionOrders.map((os) => (
                <div key={os.id} className="rounded-xl bg-slate-900 p-4 border border-indigo-900/40 flex items-center justify-between">
                  <div>
                    <span className="font-mono text-lg font-bold text-indigo-300">#{os.orderNumber}</span>
                    <p className="text-white font-semibold">{os.customer.name}</p>
                    <p className="text-xs text-slate-400">Lab: {os.labTracking?.externalOrderNumber || "Interno"}</p>
                  </div>
                  <Badge variant="outline" className="border-indigo-500/50 text-indigo-300 text-xs px-3 py-1">
                    {os.status}
                  </Badge>
                </div>
              ))
            )}
          </div>
        </div>
      </div>

      {/* TV Footer Notification */}
      <div className="mt-6 border-t border-slate-800 pt-4 text-center text-xs text-slate-500">
        ERP Ótica SaaS · Modo TV Oficina · Atualização automática a cada 30 segundos · RBAC estrito sem exposição financeira.
      </div>
    </div>
  );
}
