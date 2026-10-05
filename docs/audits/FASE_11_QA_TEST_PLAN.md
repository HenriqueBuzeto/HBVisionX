# Plano de Testes de QA — FASE 11 (Billing & Expansão Comercial)

Este documento define os cenários de testes automatizados obrigatórios da suíte `Fase11Tests`.

---

## 1. Testes Automatizados (Suíte `Fase11Tests`)

1. **`UpgradeSubscription_CalculatesProrationCorrectly`**:
   * Valida se a transição para plano superior calcula proporcionalmente o valor residual no meio do ciclo de faturamento.
2. **`TenantSuspended_WhenInvoiceIsPastDueAfterGracePeriod`**:
   * Confirma que o status do tenant é alterado para `suspended` caso faturas permaneçam abertas após a janela limite.
3. **`RepresentativeCommission_IsCalculatedAndRecorded_OnPaidInvoice`**:
   * Checa se o comissionamento de 10% é lançado na carteira do representante comercial ao liquidar faturas de planos.
4. **`Metrics_CalculateArrAndMrrCorrectly`**:
   * Valida o agregador analítico calculando MRR/ARR das faturas ativas no período.
