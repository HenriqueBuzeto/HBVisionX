# Matriz do Ciclo de Vida da Assinatura (Subscription Lifecycle Matrix)

Este documento descreve as transições de estados de planos e faturamentos sob regras do ÓticaSaaS.

---

## Matriz de Estados

| Estado Inicial | Ação / Evento | Estado Destino | Impacto no Sistema |
| :--- | :--- | :--- | :--- |
| **Active** | Inadimplência D+1 | **Past Due** | Notificação amigável de cobrança. |
| **Past Due** | Atraso D+7 | **Blocked** | Bloqueio parcial de acessos (apenas leitura). |
| **Blocked** | Atraso D+10 | **Suspended** | Suspensão completa da conta. |
| **Suspended** | Atraso D+30 | **Canceled** | Cancelamento definitivo e exclusão lógica. |
| **Past Due / Blocked**| Fatura paga | **Active** | Liberação e reativação imediata. |
