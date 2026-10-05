# Plano de Evolução — FASE 12 (Ecossistema, Marketplace & APIs Públicas Enterprise)

Este documento define o plano conceitual e arquitetural para expor APIs públicas seguras, gerenciar chaves de acesso (API Keys), despachar eventos via Webhooks e permitir a integração de aplicativos parceiros (Marketplace Apps).

---

## 1. Escopo de Entregas (FASE 12)

* **API Keys & Autenticação Externa**:
  * Geração e revogação de chaves de API com permissões granuladas por escopo (ex: `read:workorders`, `write:sales`).
  * Middleware de autenticação de chaves de API associado ao Tenant.
* **Webhook Engine**:
  * Assinatura de webhooks (`WebhookSubscription`) por Tenant com filtros de eventos (ex: `sale.created`, `workorder.ready`).
  * Processador e despachador assíncrono de payloads com controle de retentativas e logs de entrega.
* **Integração de Aplicativos de Marketplace**:
  * Modelagem de aplicativos instalados no ecossistema e escopos de permissões OAuth2 simulados para parceiros.
