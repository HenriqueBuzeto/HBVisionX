# Plano de Testes de QA — Sprint 4.1E (Communication Dashboard & DLQ)

Este documento define os cenários de testes automatizados necessários para validar a saúde dos provedores, o reprocessamento de DLQ e as métricas do dashboard na suíte `Sprint41ETests`.

---

## 1. Testes Automatizados (Suíte `Sprint41ETests`)

1. **`Message_MovedToDlq_WhenMaxRetriesExceededWithNoFallback`**:
   * Valida se uma mensagem que esgotou as tentativas de envio sem fallback habilitado é marcada como `dead_letter` e registra o timestamp e motivo.
2. **`DlqMessage_CanBeReprocessedManually`**:
   * Garante que uma mensagem em estado `dead_letter` pode ter seu status resetado para `pending` com contadores de retentativas zerados para reprocessamento.
3. **`Dashboard_CalculatesMetricsCorrectly`**:
   * Confirma se o endpoint de métricas retorna contagem exata de mensagens enviadas, entregues, agendadas, falhas temporárias e DLQ por canal.
4. **`ProviderHealthCheck_RecordsLatencyAndAvailability`**:
   * Verifica se o health check de provedores de WhatsApp, E-mail e SMS atualiza e persiste a latência e o status de disponibilidade.
5. **`Dlq_RequiresAdminAuthorization`**:
   * Garante que apenas usuários administradores ou de backoffice podem reprocessar ou consultar a DLQ.
6. **`DownloadAudit_LogsEveryDocumentAccess`**:
   * Certifica que o download de documentos públicos ou privados cria um log persistente de auditoria contendo metadados (IP, UserAgent, TenantId).
