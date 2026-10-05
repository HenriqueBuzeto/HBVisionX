# Plano de Evolução — Sprint 9.2 (Security Hardening)

Este documento define o plano operacional e arquitetural para fortificar a segurança do ÓticaSaaS antes da entrada em pilotos produtivos.

---

## 1. Escopo e Objetivos (Sprint 9.2)

* **Account Lockout & Brute Force Protection**:
  * Bloqueio temporário de contas após X tentativas falhas consecutivas de login.
  * Registro de tentativas de login inválidas.
* **Global Rate Limiting & IP Reputation**:
  * Proteção aprimorada em endpoints sensíveis (auth, password reset).
* **Device Fingerprinting & Session Anomaly Detection**:
  * Gravação do fingerprint do dispositivo associado ao Refresh Token.
  * Detecção de anomalias (ex: IPs em regiões distantes em curto período de tempo).
* **Secrets Rotation & PII Classification**:
  * Identificação de colunas PII para mascaramento e auditoria LGPD.
