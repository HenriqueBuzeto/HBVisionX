"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsUsersPermissionsPage() {
  return (
    <RouteGuard permission="admin.users.view">
      <SettingsUsersPermissionsContent />
    </RouteGuard>
  );
}

function SettingsUsersPermissionsContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Usuários e permissões</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Edição controlada será implementada na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Perfis</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Grupos de usuários e papéis no sistema.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Permissões</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Permissões por módulo/ação (com auditoria).</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Acesso por filial</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Controle multi-filial e segregação operacional.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Sessões</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Histórico de login, dispositivos e encerramento.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. Integração com permissões reais entra na próxima fase.</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">Este painel não altera o módulo de Administração existente; é o novo hub estruturado de Configurações.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
