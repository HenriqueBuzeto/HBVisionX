"use client";

import React, { useState } from "react";
import { useOpticalServiceOrders } from "@/hooks/useOpticalServiceOrders";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Skeleton } from "@/components/ui/skeleton";
import Link from "next/link";
import { Search, Plus } from "lucide-react";
import { format } from "date-fns";
import { useRouter } from "next/navigation";

export default function OpticalServiceOrdersPage() {
  const router = useRouter();
  const [search, setSearch] = useState("");
  const [quickView, setQuickView] = useState("Todas");

  // Mock URLSearchParams building
  const searchParams = new URLSearchParams();
  if (quickView === "Em preparação") searchParams.set("operationalGroup", "PREPARATION");
  if (quickView === "No laboratório") searchParams.set("operationalGroup", "IN_LAB");
  if (quickView === "Em conferência") searchParams.set("operationalGroup", "INSPECTION");
  if (quickView === "Prontas") searchParams.set("operationalGroup", "READY");
  if (quickView === "Em refação") searchParams.set("operationalGroup", "REMAKE");
  if (quickView === "Pausadas") searchParams.set("operationalGroup", "ON_HOLD");
  if (quickView === "Atrasadas") searchParams.set("overdue", "true");

  const { data: osList, isLoading, error } = useOpticalServiceOrders(searchParams);

  const quickViews = [
    "Todas",
    "Em preparação",
    "No laboratório",
    "Em conferência",
    "Em refação",
    "Prontas",
    "Atrasadas",
    "Pausadas",
  ];

  return (
    <div className="p-6 space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold tracking-tight">Ordens de Serviço</h1>
          <p className="text-muted-foreground">
            Acompanhamento da produção e entrega dos óculos
          </p>
        </div>
        <Button asChild>
          <Link href="/comercial/os/nova">
            <Plus className="w-4 h-4 mr-2" />
            Nova OS
          </Link>
        </Button>
      </div>

      <div className="flex items-center gap-4 border-b pb-4 overflow-x-auto">
        {quickViews.map((view) => (
          <Button
            key={view}
            variant={quickView === view ? "default" : "ghost"}
            className={quickView === view ? "" : "text-muted-foreground"}
            onClick={() => setQuickView(view)}
          >
            {view}
          </Button>
        ))}
      </div>

      <div className="flex items-center gap-4">
        <div className="relative flex-1 max-w-sm">
          <Search className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
          <Input
            placeholder="Buscar por Nº OS ou Cliente..."
            className="pl-8"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>
        {/* Futuro: Popover de Filtros Avançados */}
        <Button variant="outline">Filtros Avançados</Button>
      </div>

      <div className="border rounded-md">
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Nº OS</TableHead>
              <TableHead>Cliente</TableHead>
              <TableHead>Vendedor</TableHead>
              <TableHead>Status</TableHead>
              <TableHead>Laboratório</TableHead>
              <TableHead>Previsão</TableHead>
              <TableHead>Atualização</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {isLoading ? (
              Array.from({ length: 5 }).map((_, i) => (
                <TableRow key={i}>
                  <TableCell><Skeleton className="h-4 w-16" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-32" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-20" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                  <TableCell><Skeleton className="h-4 w-24" /></TableCell>
                </TableRow>
              ))
            ) : error ? (
              <TableRow>
                <TableCell colSpan={7} className="text-center text-red-500">
                  Erro ao carregar Ordens de Serviço.
                </TableCell>
              </TableRow>
            ) : osList?.length === 0 ? (
              <TableRow>
                <TableCell colSpan={7} className="text-center text-muted-foreground h-24">
                  Nenhuma ordem de serviço encontrada.
                </TableCell>
              </TableRow>
            ) : (
              osList?.filter(os => 
                os.orderNumber.includes(search) || os.customer.name.toLowerCase().includes(search.toLowerCase())
              ).map((os) => (
                <TableRow 
                  key={os.id} 
                  className="cursor-pointer hover:bg-muted/50" 
                  onClick={() => router.push(`/comercial/os/${os.id}`)}
                >
                  <TableCell className="font-medium text-primary hover:underline">{os.orderNumber}</TableCell>
                  <TableCell>{os.customer.name}</TableCell>
                  <TableCell>{os.seller.name}</TableCell>
                  <TableCell>
                    <Badge variant={os.isOverdue ? "destructive" : "secondary"}>
                      {os.status}
                    </Badge>
                  </TableCell>
                  <TableCell>
                    {os.labTracking?.labSupplierId ? "Lab Selecionado" : "-"}
                  </TableCell>
                  <TableCell className={os.isOverdue ? "text-destructive font-medium" : ""}>
                    {os.labTracking?.expectedAt ? format(new Date(os.labTracking.expectedAt), "dd/MM/yyyy") : "-"}
                    {os.isOverdue && <span className="ml-2 text-xs">(Atrasada)</span>}
                  </TableCell>
                  <TableCell>
                    {os.timeline?.length > 0 ? format(new Date(os.timeline[os.timeline.length - 1].occurredAt), "dd/MM HH:mm") : "-"}
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </div>
    </div>
  );
}
