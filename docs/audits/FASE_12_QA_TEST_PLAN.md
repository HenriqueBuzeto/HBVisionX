# Plano de Testes de QA — FASE 12 (Ecossistema & APIs)

Este documento define os cenários de testes automatizados obrigatórios da suíte `Fase12Tests`.

---

## 1. Testes Automatizados (Suíte `Fase12Tests`)

1. **`ApiKey_AuthenticatesSuccessfully_AndInjectsTenantId`**:
   * Garante que requisições externas com cabeçalho `X-API-Key` válido são autorizadas e associam corretamente o Tenant correspondente.
2. **`WebhookSubscription_DispatchesPayload_OnTriggeredEvent`**:
   * Valida se a criação de eventos qualificados envia o payload JSON para as URLs cadastradas.
3. **`WebhookDelivery_RetriesOnFailure_UpToMaxAttempts`**:
   * Checa se o processador de fila de webhooks tenta reenviar requisições malsucedidas respeitando limites e gravando logs.
4. **`ApiKey_RestrictsScopes_Correctly`**:
   * Valida que chaves sem permissão de escrita rejeitam requisições HTTP POST retornando 403 Forbidden.
