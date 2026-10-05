# Plano de Testes e Validação — FASE 9.5 (Pilot Launch Controlado)

Este documento define os cenários e scripts de testes necessários para homologar o lançamento controlado.

---

## 1. Testes de Fumaça (Smoke Tests) antes do Onboarding

1. **`OnboardPilotTenant_Succeeds_AndInitializesDefaultSettings`**:
   * Valida se a calibração do tenant do piloto insere corretamente as configurações de segurança e limites na base.
2. **`SensitiveEndpoints_RefuseExcessiveBursts_PerIp`**:
   * Confirma que o rate limiting está agindo para rejeitar brute force de login.
3. **`HealthChecks_AllServicesReportHealthy_BeforeGoLive`**:
   * Checa se os endpoints `/health/live` e `/health/ready` estão íntegros antes da ativação.
