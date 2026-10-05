# Plano de Evolução — Sprint 4.1E (Communication Dashboard & DLQ)

Este documento define o escopo, objetivos e especificações para o painel de métricas de comunicação, fila de Dead Letters (DLQ) e auditorias de envio no OticaSaas.

---

## 1. Escopo e Objetivos (Sprint 4.1E)

* **Dashboard de Comunicações**:
  * Exposição de métricas gerais consolidando o total de mensagens por canal (`whatsapp`, `email`, `sms`), taxa de entrega, leitura e falhas.
* **Dead Letter Queue (DLQ)**:
  * Mensagens com falhas definitivas (excesso de retries e falha em fallback) são movidas para o status `dead_letter` na tabela de mensagens ou em tabela dedicada.
  * Funcionalidade de reprocessamento (replay) manual via console ou API administrativa.
* **Health Checks dos Provedores**:
  * Rastreabilidade e verificação do status dos serviços externos.
* **Auditoria de Downloads**:
  * Auditoria formal de qualquer download de documento gerado no sistema.
