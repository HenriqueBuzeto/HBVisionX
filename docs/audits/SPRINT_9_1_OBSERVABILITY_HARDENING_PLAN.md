# Plano de Evolução — Sprint 9.1 (Observability & Production Hardening)

Este documento define o plano operacional de diagnóstico, resiliência de fila, monitoramento de conexões de banco de dados e Distributed Tracing do ÓticaSaaS.

---

## 1. Escopo e Objetivos (Sprint 9.1)

* **CorrelationId Global**:
  * Passado via middleware HTTP em todos os cabeçalhos (`X-Correlation-ID`) e mantido no contexto de execução do thread (AsyncLocal) para vincular logs de requisição a logs de execução de banco e disparos de outbox.
* **Structured Logging & OpenTelemetry**:
  * Estruturação de logs em formato JSON e registro de métricas operacionais expostas para Prometheus/Grafana.
* **Dashboards de Monitoramento**:
  * Endpoints para monitorar:
    * Banco de dados (conexões ativas, pools).
    * Outbox Queue (tempo médio de processamento, tamanho da fila).
    * Provedores (taxa de erro, latências).
    * Tenants (consumo de CPU/recursos simulado).
