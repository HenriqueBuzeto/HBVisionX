# Runbook: Billing Incident

## 1. Identificação do Incidente
- **Alerta**: `Critical: Billing Failure`
- **Sintomas**: Erro na reconciliação de faturas ou processamento de assinaturas automáticas do Asaas.

## 2. Mitigação
- Verifique a conectividade de rede com a API do Asaas.
- Execute a conciliação manual administrativa das faturas pendentes.
- Acesse a fila de reprocessamento do Outbox e certifique-se de que o worker `BillingLifecycleWorker` está ativo.
