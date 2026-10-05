"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Building2, Percent, Users, DollarSign, Plus, Search, ShieldCheck } from "lucide-react";
import { toast } from "sonner";

interface AgreementItem {
  id: string;
  companyName: string;
  cnpj: string;
  discountPercent: number;
  activeBeneficiariesCount: number;
  totalDiscountGrantedAmount: number;
  status: "ACTIVE" | "EXPIRED" | "SUSPENDED";
  validUntil: string;
}

const MOCK_AGREEMENTS: AgreementItem[] = [
  {
    id: "1",
    companyName: "Associação dos Servidores Públicos Municipais",
    cnpj: "12.345.678/0001-90",
    discountPercent: 15.0,
    activeBeneficiariesCount: 142,
    totalDiscountGrantedAmount: 8450.00,
    status: "ACTIVE",
    validUntil: "2026-12-31"
  },
  {
    id: "2",
    companyName: "Sindicato dos Metalúrgicos da Região",
    cnpj: "98.765.432/0001-10",
    discountPercent: 12.0,
    activeBeneficiariesCount: 89,
    totalDiscountGrantedAmount: 4320.00,
    status: "ACTIVE",
    validUntil: "2026-10-30"
  }
];

export default function ConventionsPage() {
  const [agreements, setAgreements] = useState<AgreementItem[]>(MOCK_AGREEMENTS);
  const [searchTerm, setSearchTerm] = useState("");

  const filteredAgreements = agreements.filter((a) =>
    a.companyName.toLowerCase().includes(searchTerm.toLowerCase()) ||
    a.cnpj.includes(searchTerm)
  );

  const totalBeneficiaries = agreements.reduce((acc, curr) => acc + curr.activeBeneficiariesCount, 0);
  const totalDiscounts = agreements.reduce((acc, curr) => acc + curr.totalDiscountGrantedAmount, 0);

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Convênios" }
            ]}
          />
          <PageTitle title="Gestão de Convênios Comerciais & Benefícios" />
          <p className="text-sm text-muted-foreground mt-1">
            Parcerias corporativas com tabelas de desconto automáticas validadas pelo Pricing
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button className="flex items-center gap-2" onClick={() => toast.info("Cadastro de novo convênio ativado.")}>
            <Plus className="h-4 w-4" /> Novo Convênio
          </Button>
        </div>
      </div>

      {/* KPIs */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Convênios Vigentes</CardTitle>
            <Building2 className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{agreements.length} Empresas</div>
            <p className="text-xs text-muted-foreground mt-1">Contratos ativos</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Beneficiários Ativos</CardTitle>
            <Users className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">{totalBeneficiaries} Clientes</div>
            <p className="text-xs text-muted-foreground mt-1">Titulares e dependentes</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Total de Descontos Concedidos</CardTitle>
            <DollarSign className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-500">
              R$ {totalDiscounts.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Benefício gerado aos parceiros</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Integração Pricing</CardTitle>
            <ShieldCheck className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">100% ATIVA</div>
            <p className="text-xs text-muted-foreground mt-1">Validação de piso de margem</p>
          </CardContent>
        </Card>
      </div>

      {/* Lista */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Empresas e Entidades Conveniadas</CardTitle>
              <CardDescription>
                Regras comerciais aplicadas na identificação do cliente no Balcão ou PDV.
              </CardDescription>
            </div>
            <div className="relative flex-1 max-w-sm">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por empresa ou CNPJ..."
                className="pl-9"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>
          </div>
        </CardHeader>

        <CardContent>
          <div className="rounded-md border border-border">
            <Table>
              <TableHeader>
                <TableRow className="bg-muted/40">
                  <TableHead>Empresa / Entidade</TableHead>
                  <TableHead>CNPJ</TableHead>
                  <TableHead className="text-right">Desconto (%)</TableHead>
                  <TableHead className="text-right">Beneficiários</TableHead>
                  <TableHead className="text-right">Vigência Ativa</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredAgreements.map((a) => (
                  <TableRow key={a.id}>
                    <TableCell className="font-medium">{a.companyName}</TableCell>
                    <TableCell className="font-mono text-muted-foreground">{a.cnpj}</TableCell>
                    <TableCell className="text-right font-semibold text-emerald-600">{a.discountPercent.toFixed(1)}%</TableCell>
                    <TableCell className="text-right font-mono">{a.activeBeneficiariesCount}</TableCell>
                    <TableCell className="text-right">{new Date(a.validUntil).toLocaleDateString("pt-BR")}</TableCell>
                    <TableCell className="text-right">
                      <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">VIGENTE</Badge>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
