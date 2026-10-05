# Plano de Testes de QA — Sprint 9.1 (Observability & Hardening)

Este documento define a cobertura e os cenários de testes automatizados obrigatórios da suíte `Sprint91Tests`.

---

## 1. Testes Automatizados (Suíte `Sprint91Tests`)

1. **`CorrelationId_PropagatesToDbLogs_WhenRequestInitiated`**:
   * Garante que o CorrelationId do cabeçalho HTTP se propaga até os logs de banco de dados do EF Core.
2. **`MetricsEndpoint_ReturnsActiveDatabaseConnections`**:
   * Valida se o painel operacional reporta o número de conexões abertas no pool.
3. **`Alert_Fired_WhenQueueProcessingLatencyExceedsThreshold`**:
   * Confirma que alertas de fila são gerados quando a latência de processamento do outbox estoura os limites.
4. **`StructuredLogs_UseJsonFormat`**:
   * Certifica que o formatador de log estruturado exporta registros válidos em JSON contendo chaves como `Level`, `Timestamp`, e `Message`.
