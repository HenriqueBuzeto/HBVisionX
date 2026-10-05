# Plano de Testes de QA — Sprints 4.1F, 4.1G & 4.1H

Este documento define os cenários de testes automatizados necessários para validar alertas em tempo real, análises avançadas de campanhas e governança.

---

## 1. Testes Automatizados (Suíte `Sprint41FGHTests`)

1. **`RealtimeAlert_Triggered_WhenQueueExceedsThreshold`**:
   * Valida se alertas de SLA são disparados se a fila crescer além do limite.
2. **`LinkClicks_AreTrackedCorrectly_AndGenerateCTR`**:
   * Verifica se cliques em links encurtados redirecionam e somam no CTR do canal.
3. **`ABTesting_SplitsTraffic_FiftyFifty`**:
   * Confirma se o tráfego de template com teste A/B ativo é dividido de acordo com a razão cadastrada.
4. **`Campaign_Blocked_UntilApprovedByAdmin`**:
   * Garante que envios de campanhas exigindo aprovação ficam com status bloqueado até obter aprovação.
5. **`TemplateVersion_EnforcesUseOfLatestApproved`**:
   * Valida que o motor de envio utiliza a última versão aprovada do template.
