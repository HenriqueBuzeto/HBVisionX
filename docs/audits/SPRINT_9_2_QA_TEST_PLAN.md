# Plano de Testes de QA — Sprint 9.2 (Security Hardening)

Este documento define os cenários de testes automatizados necessários para validar lockout de contas, anomalias de sessão e rate limiting na suíte `Sprint92Tests`.

---

## 1. Testes Automatizados (Suíte `Sprint92Tests`)

1. **`Account_LocksOut_AfterMaxFailedAttempts`**:
   * Garante que a conta do usuário ou cliente é bloqueada após 5 tentativas de login incorretas seguidas.
2. **`Lockout_ExpiresAfterTimeWindow`**:
   * Valida se a conta volta a aceitar autenticações após o fim da janela de bloqueio configurada (ex: 15 minutos).
3. **`Session_FlaggedAsAnomaly_WhenFingerprintChanges`**:
   * Dispara alertas e revoga refresh tokens se o device fingerprint mudar subitamente na mesma sessão.
4. **`RateLimiting_BlocksBursts_OnSensitiveEndpoints`**:
   * Testa o bloqueio de requisições excessivas (brute-force) em endpoints de login.
