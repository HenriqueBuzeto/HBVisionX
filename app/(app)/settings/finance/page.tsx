"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsFinancePage() {
  return (
    <RouteGuard permission="finance.dashboard.view">
      <SettingsFinanceContent />
    </RouteGuard>
  );
}

function SettingsFinanceContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Financeiro</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Edição controlada será implementada na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Plano de contas</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Estrutura contábil, centros e consistência.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Contas padrão</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Padrões por filial e integração com vendas.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Juros e multa</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Regras de atraso e parametrização por filial.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Recebimentos</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Meios de pagamento, taxas e conciliação.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Categorias financeiras</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Padronização de categorias e relatórios.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. Próxima fase inclui permissões, validação e auditoria.</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">Nada muda no financeiro atual; aqui é apenas o hub de configurações.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
