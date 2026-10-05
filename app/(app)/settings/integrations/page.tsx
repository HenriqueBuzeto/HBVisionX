"use client";

import Link from "next/link";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";

import { RouteGuard } from "@/components/security/RouteGuard";

export default function SettingsIntegrationsPage() {
  return (
    <RouteGuard permission="admin.integrations.manage">
      <SettingsIntegrationsContent />
    </RouteGuard>
  );
}

function SettingsIntegrationsContent() {
  return (
    <div className="space-y-4">
      <div>
        <h1 className="text-xl font-semibold">Configurações · Integrações</h1>
        <p className="text-sm text-muted-foreground">Estrutura pronta. Edição controlada será implementada na próxima fase.</p>
      </div>

      <section className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Focus NFe</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>API Key, ambiente e health check por filial.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>WhatsApp</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Conexão e templates de mensagens.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>E-mail</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>SMTP/Providers e remetentes.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>Webhooks</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Eventos, assinaturas e entrega.</CardDescription>
          </CardHeader>
        </Card>

        <Card className="transition-colors hover:bg-muted/20">
          <CardHeader>
            <CardTitle className="flex items-center justify-between gap-3">
              <span>API</span>
              <Badge variant="secondary">Em breve</Badge>
            </CardTitle>
            <CardDescription>Chaves, permissões e rate limits.</CardDescription>
          </CardHeader>
        </Card>
      </section>

      <Card>
        <CardHeader>
          <CardTitle>Nesta fase</CardTitle>
          <CardDescription>Somente navegação e leitura. Segredos (API keys) terão edição segregada e auditoria.</CardDescription>
        </CardHeader>
        <CardContent className="flex items-center justify-between gap-4">
          <p className="text-sm text-muted-foreground">Nenhuma integração é alterada aqui nesta fase. É apenas a estrutura do módulo.</p>
          <Link href="/settings">
            <Button variant="outline">Voltar</Button>
          </Link>
        </CardContent>
      </Card>
    </div>
  );
}
