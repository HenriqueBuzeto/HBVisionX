# Plano de Testes de QA — Sprint 4.1C (Comunicação Omnichannel)

Este documento define a cobertura e os cenários de testes automatizados obrigatórios da suíte `Sprint41CTests`.

---

## 1. Testes Automatizados (Suíte `Sprint41CTests`)

1. **`Message_IsNotSent_WithoutConsent`**:
   * Garante que mensagens transacionais ou de CRM não são enviadas caso o consentimento LGPD (`CustomerConsent`) esteja ausente ou revogado para o canal correspondente.
2. **`Message_RespectsQuietHours`**:
   * Verifica se mensagens disparadas durante a janela silenciosa (ex: 22:00) têm o status alterado para `scheduled` com envio projetado para o dia seguinte pós-08:00.
3. **`Message_IsQueued_WhenProviderUnavailable`**:
   * Valida o enfileiramento resiliente caso o provedor retorne falha de conexão/indisponibilidade.
4. **`Message_FallsBackToEmail_WhenWhatsappFails`**:
   * Testa o chaveamento automático de canal alternativo (SMTP) caso a entrega por WhatsApp retorne falha.
5. **`Template_RendersVariablesCorrectly`**:
   * Garante a interpolação perfeita de variáveis como `{{CustomerName}}`, `{{WorkOrderCode}}`, e `{{BranchName}}`.
6. **`Customer_CanOptOut`**:
   * Valida a interrupção imediata de envios após um evento de revogação de consentimento.
7. **`ReadyForDelivery_EventCreatesMessage`**:
   * Testa a cadeia fim-a-fim: a publicação do evento de OS Pronta gera uma `CommunicationMessage` correspondente na fila.
8. **`Communication_RequiresTenantIsolation`**:
   * Garante que templates e mensagens de um tenant nunca vazam ou são disparados com configurações de outro tenant.
9. **`FailedMessages_AreRetried`**:
   * Testa a lógica de reenvio/retries automáticos com limite de tentativas.
10. **`BirthdayMessage_IsGeneratedOnlyOncePerYear`**:
    * Garante a idempotência anual para avisos de aniversário.
11. **`WarrantyReminder_IsGeneratedThirtyDaysBeforeExpiration`**:
    * Valida que o lembrete de expiração de garantia é gerado com a antecedência parametrizada.
