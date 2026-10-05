# Plano de Testes de QA — Sprint 4.1A (Customer Experience - Tracking Público)

Este documento define o plano de testes automatizados e critérios de aceitação para validação da entrega de rastreamento público sem login.

---

## 1. Testes Automatizados (Suíte `Sprint41ATests`)

A classe `Sprint41ATests` conterá testes de isolamento de tenant, segurança, formatação de timeline e auditoria:

1. **`Tracking_RetrievesPublicWorkOrder_WithValidTrackingCode`**:
   * Valida que o endpoint público `/api/public/work-orders/{trackingCode}` retorna com sucesso os dados formatados do DTO público, incluindo o nome da filial de atendimento.
2. **`Tracking_FailsWith404Generic_WithInvalidTrackingCode`**:
   * Garante que buscar por código inexistente retorna `404 NotFound` genérico.
3. **`Tracking_TimelineIsTranslatedToFriendlyLanguage`**:
   * Verifica se a tradução de estados (ex: `quality_check` -> "Seu óculos foi montado e está em controle de qualidade") é realizada pelo `CustomerTimelineService` na Application.
4. **`Tracking_NeverExposesInternalSensitiveData`**:
   * Garante que propriedades como `TenantId`, `BranchId`, `CustomerId`, `SaleId`, chaves primárias numéricas/GUIDs e dados financeiros não constam na resposta JSON.
5. **`Tracking_RequiresNoAuthentication`**:
   * Certifica-se de que a rota pública de rastreamento possui o atributo `[AllowAnonymous]` e pode ser acessada sem token JWT.
6. **`Documents_AuditLogsDownloadedDocuments`**:
   * Garante que toda vez que um documento público (comprovante de entrega, garantia ou resumo da OS) é acessado/baixado publicamente, um log do tipo `document.downloaded` é gerado de forma imutável no AuditEvent.
7. **`Documents_BlocksPrivateDownloads_WithoutLogin`**:
   * Impede download de documentos sensíveis privados (ex: receitas detalhadas, CPFs) sem login, retornando erro adequado.
8. **`Tracking_AllowsMascaradCustomerName`**:
   * Garante que o nome do cliente no DTO público é mascarado (ex: "Henrique B." em vez de "Henrique Bastos").
9. **`Tracking_EnforcesRateLimitOnPublicEndpoint`**:
   * Valida a existência de controle de requisições anti-abuso sobre o endpoint público.
