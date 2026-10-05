"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsAuditPage() {
  return (
    <RouteGuard permission="admin.audit.view">
      <SettingsAuditContent />
    </RouteGuard>
  );
}

function SettingsAuditContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Auditoria</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Visões detalhadas e filtros serão implementados na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Histórico de alterações</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Trilha de alterações por entidade e usuário.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Alterações fiscais</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Eventos sensíveis com mascaramento e retenção.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Alterações de caixa</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Sangrias, suprimentos e ajustes críticos.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Segurança</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Logins, permissões e eventos de risco.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. Auditoria completa entra depois com permissões e filtros avançados.</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">Este painel vai consolidar auditoria do sistema, fiscal e caixa em um padrão único.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
