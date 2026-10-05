# Plano de Testes de QA — Sprint 4.1D (Customer Mobile Experience)

Este documento define a cobertura e os cenários de testes automatizados obrigatórios da suíte `Sprint41DTests`.

---

## 1. Testes Automatizados (Suíte `Sprint41DTests`)

1. **`Appointment_CanBeScheduled_WithValidData`**:
   * Garante a criação de um agendamento com data futura, tenant e filial válidos.
2. **`Appointment_CannotOverlap_WithExistingSlot`**:
   * Bloqueia agendamentos duplicados para a mesma filial e horário se houver limite de capacidade ou choque de agendas.
3. **`Customer_CanCancelOwnAppointment`**:
   * Valida a regra de que um cliente pode cancelar seus próprios agendamentos (ou de dependentes), mas não de terceiros.
4. **`PushSubscription_CanBeRegisteredAndRevoked`**:
   * Testa a gravação das credenciais VAPID/Push e sua posterior inativação.
5. **`Customer_CannotAccessOtherCustomerSupportChat`**:
   * Garante que mensagens do chat de suporte são isoladas e restritas aos envolvidos.
6. **`Customer_PersonalQrCode_ResolvesSuccessfully`**:
   * Verifica se o token/código gerado para o QR Code pessoal resolve com sucesso o cadastro do cliente pelo staff da loja administrativa.
