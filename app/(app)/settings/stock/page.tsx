"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsStockPage() {
  return (
    <RouteGuard permission="stock.view">
      <SettingsStockContent />
    </RouteGuard>
  );
}

function SettingsStockContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Estoque</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Edição controlada será implementada na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Regras de estoque</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Políticas de movimentação, reservas e validações.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Estoque negativo</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Permissões, limites e trilha de auditoria.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Transferências</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Regras multi-filial, aprovação e rastreabilidade.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Condicional entre filiais</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Fluxos de custódia e integração com vendas.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Ajustes de estoque</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Motivos obrigatórios, aprovação e auditoria.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. As configurações serão tipadas e por escopo (tenant/filial/caixa).</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">Você já pode usar o menu para organizar o módulo. Quando liberarmos edição, entra validação e auditoria.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
