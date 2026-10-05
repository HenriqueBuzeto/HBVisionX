# Playbook de Cobrança e Inadimplência (Delinquency Collection Playbook)

Este documento define os scripts e canais de cobrança automática por atrasos de pagamento.

---

## 1. Régua de Cobrança Automática

* **D+1 (Lembrete Amigável)**: Disparo automático de e-mail lembrando o vencimento da fatura.
* **D+3 (Aviso de Bloqueio Próximo)**: Disparo de notificação via WhatsApp contendo linha digitável e QR Code PIX.
* **D+7 (Bloqueio Parcial)**: Bloqueio do tenant no sistema (apenas leitura permitido).
* **D+10 (Suspensão)**: Bloqueio total das filiais.
* **D+30 (Cancelamento)**: Revogação de chaves e cancelamento.
