"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsSalesPage() {
  return (
    <RouteGuard permission="sales.view">
      <SettingsSalesContent />
    </RouteGuard>
  );
}

function SettingsSalesContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Vendas</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Edição controlada será implementada na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Orçamentos</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Validade, conversão e regras por filial.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Descontos</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Limites, autorização e trilha de auditoria.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Comissões</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Regras por vendedor, filial e produto.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Metas</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Metas por equipe/filial e acompanhamento.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Pós-venda</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Regras de retorno, lembretes e CRM.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. A implementação vai respeitar escopos (tenant/filial/caixa) e auditoria.</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">As telas de edição entram depois, com validação e permissões.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
