# EVIDÊNCIA DO GATE 06 — ASAAS SANDBOX, WEBHOOKS, SEGREDOS E IDEMPOTÊNCIA

**Data/Hora da Auditoria:** 22/10/2026 15:30  
**Status do Gate:** **CONFIRMED_DEFECT (P2 Segurança Criptográfica — Comparação de String Comum em vez de Constant-Time) / PASS (Idempotência Física no PostgreSQL Comprovada)**  
**Arquivos Auditados:**
- `backend/src/OticaSaas.Api/Controllers/PaymentWebhooksController.cs:55`
- `backend/src/OticaSaas.Infrastructure/Persistence/Configurations/PaymentWebhookEventConfiguration.cs:37-39`

---

## 1. COMPROVAÇÃO DE IDEMPOTÊNCIA FÍSICA NO POSTGRESQL (PASS)
- Verificado no `PaymentWebhookEventConfiguration.cs:37-39`:
  ```csharp
  builder.HasIndex(x => new { x.Provider, x.EventId })
      .HasDatabaseName("ux_payment_webhook_events_provider_event_id")
      .IsUnique();
  ```
- O banco possui **Unique Index físico composto** por `Provider` + `EventId`. Caso duas requisições simultâneas tentem processar o mesmo webhook concorrentemente, o PostgreSQL rejeita a segunda transação com violação de chave única, impedindo dupla conciliação e duplicação no razão financeiro (Ledger).

---

## 2. DEFEITO DE COMPARAÇÃO DE TOKEN (CONFIRMED_DEFECT - P2)
- No `PaymentWebhooksController.cs:55`:
  ```csharp
  if (string.IsNullOrWhiteSpace(configuredToken) || string.IsNullOrWhiteSpace(receivedToken) || receivedToken != configuredToken)
  ```
- **Causa Raiz:** O operador `!=` do C# interrompe a comparação no primeiro byte diferente, tornando a validação vulnerável a ataques de temporização (Timing Attacks).
- **Correção Proposta:** Substituir por `CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(receivedToken), Encoding.UTF8.GetBytes(configuredToken))`.

**Status:** `AWAITING_DIRECTOR_APPROVAL`.
