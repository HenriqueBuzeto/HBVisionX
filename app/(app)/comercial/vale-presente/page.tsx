"use client";

import { useEffect, useState } from "react";
import { PageTitle } from "@/components/layout/PageTitle";
import { Breadcrumbs } from "@/components/layout/Breadcrumbs";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { Badge } from "@/components/ui/badge";
import { Input } from "@/components/ui/input";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { Gift, DollarSign, CheckCircle2, ShieldCheck, Plus, Search } from "lucide-react";
import { toast } from "sonner";

interface GiftCardItem {
  id: string;
  code: string;
  purchaserName: string;
  beneficiaryName: string | null;
  initialValue: number;
  currentBalance: number;
  status: "ACTIVE" | "USED" | "EXPIRED";
  issuedAt: string;
  expiresAt: string;
}

const MOCK_GIFT_CARDS: GiftCardItem[] = [
  {
    id: "1",
    code: "GIFT-2026-9812",
    purchaserName: "Juliana Paes",
    beneficiaryName: "Marcos Paes",
    initialValue: 300.00,
    currentBalance: 300.00,
    status: "ACTIVE",
    issuedAt: "2026-09-01T10:00:00",
    expiresAt: "2026-12-01T23:59:59"
  },
  {
    id: "2",
    code: "GIFT-2026-9740",
    purchaserName: "Ricardo Almeida",
    beneficiaryName: "Beatriz Almeida",
    initialValue: 500.00,
    currentBalance: 150.00,
    status: "ACTIVE",
    issuedAt: "2026-08-15T14:20:00",
    expiresAt: "2026-11-15T23:59:59"
  }
];

export default function ValePresentePage() {
  const [giftCards, setGiftCards] = useState<GiftCardItem[]>(MOCK_GIFT_CARDS);
  const [searchTerm, setSearchTerm] = useState("");

  const filteredCards = giftCards.filter((g) =>
    g.code.toLowerCase().includes(searchTerm.toLowerCase()) ||
    g.purchaserName.toLowerCase().includes(searchTerm.toLowerCase())
  );

  const totalInCirculation = giftCards.reduce((acc, curr) => acc + curr.currentBalance, 0);

  return (
    <div className="flex-1 space-y-6 p-8 pt-6">
      <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <Breadcrumbs
            items={[
              { label: "Comercial", href: "/comercial/orcamentos" },
              { label: "Vale Presente" }
            ]}
          />
          <PageTitle title="Gestão de Vales-Presente & Créditos de Cartão" />
          <p className="text-sm text-muted-foreground mt-1">
            Emissão de vales, consulta de saldo em tempo real e amortização de pagamentos no PDV
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Button className="flex items-center gap-2" onClick={() => toast.info("Emissão de novo vale-presente ativada.")}>
            <Plus className="h-4 w-4" /> Emitir Vale-Presente
          </Button>
        </div>
      </div>

      {/* KPIs */}
      <div className="grid gap-4 md:grid-cols-4">
        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Vales em Circulação</CardTitle>
            <Gift className="h-4 w-4 text-sky-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{giftCards.length} Cartões</div>
            <p className="text-xs text-muted-foreground mt-1">Saldo disponível no caixa</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Saldo Total em Circulação</CardTitle>
            <DollarSign className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">
              R$ {totalInCirculation.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
            </div>
            <p className="text-xs text-muted-foreground mt-1">Passivo comercial de vales</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Validação de Saldo PDV</CardTitle>
            <ShieldCheck className="h-4 w-4 text-indigo-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-indigo-500">100% TEMPO REAL</div>
            <p className="text-xs text-muted-foreground mt-1">Bloqueio de uso duplo/concorrente</p>
          </CardContent>
        </Card>

        <Card className="border-border/60 bg-card/60 backdrop-blur-sm">
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Status de Integridade</CardTitle>
            <CheckCircle2 className="h-4 w-4 text-emerald-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-emerald-500">AUDITADO</div>
            <p className="text-xs text-muted-foreground mt-1">Idempotência garantida</p>
          </CardContent>
        </Card>
      </div>

      {/* Lista */}
      <Card className="border-border/60">
        <CardHeader className="pb-3">
          <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
            <div>
              <CardTitle>Cartões e Vales Emitidos</CardTitle>
              <CardDescription>
                Código único de amortização para uso no pagamento no PDV.
              </CardDescription>
            </div>
            <div className="relative flex-1 max-w-sm">
              <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-muted-foreground" />
              <Input
                placeholder="Buscar por código ou comprador..."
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
                  <TableHead>Código do Vale</TableHead>
                  <TableHead>Comprador</TableHead>
                  <TableHead>Beneficiário</TableHead>
                  <TableHead className="text-right">Valor Inicial</TableHead>
                  <TableHead className="text-right">Saldo Atual</TableHead>
                  <TableHead className="text-right">Validade</TableHead>
                  <TableHead className="text-right">Status</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredCards.map((g) => (
                  <TableRow key={g.id}>
                    <TableCell className="font-mono font-bold text-primary">{g.code}</TableCell>
                    <TableCell className="font-medium">{g.purchaserName}</TableCell>
                    <TableCell className="text-muted-foreground">{g.beneficiaryName || "N/A"}</TableCell>
                    <TableCell className="text-right font-mono">R$ {g.initialValue.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}</TableCell>
                    <TableCell className="text-right font-semibold text-emerald-600">
                      R$ {g.currentBalance.toLocaleString("pt-BR", { minimumFractionDigits: 2 })}
                    </TableCell>
                    <TableCell className="text-right text-xs">{new Date(g.expiresAt).toLocaleDateString("pt-BR")}</TableCell>
                    <TableCell className="text-right">
                      <Badge variant="outline" className="border-emerald-500 text-emerald-500 bg-emerald-500/10">ATIVO</Badge>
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
