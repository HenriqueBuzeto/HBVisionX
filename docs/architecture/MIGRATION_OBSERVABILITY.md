# Observabilidade e Monitoramento de Migrações

Este documento mapeia o tracing, logs estruturados e métricas de telemetria necessárias para monitorar a saúde do pipeline de transferência de dados em tempo real.

---

## 📈 1. Métricas Chave (Key Performance Indicators)

O pipeline expõe métricas nativas integradas ao Prometheus/OpenTelemetry:

| Métrica | Tipo | Descrição |
| :--- | :--- | :--- |
| `migration_jobs_total` | Contador | Quantidade acumulada de Jobs de migração iniciados. |
| `migration_records_processed_total` | Contador | Total de registros individuais processados pelo pipeline. |
| `migration_records_failed_total` | Contador | Total de registros direcionados para quarentena (erros). |
| `migration_execution_duration_seconds` | Histograma | Tempo de processamento por Job e por etapa (Sandbox/Produção). |

---

## 🏷️ 2. Logs Estruturados

Todos os eventos de migração são registrados em formato JSON contendo contexto operacional:

```json
{
  "timestamp": "2026-07-13T15:45:00Z",
  "level": "Information",
  "message": "Carga de Sandbox concluída com sucesso.",
  "context": {
    "jobId": "a0a0a0a0-b0b0-c0c0-d0d0-e0e0e0e0e0e0",
    "tenantId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "correlationId": "8f8f8f8f-9a9a-bcbc-dede-f0f0f0f0f0f0",
    "recordsRead": 1000,
    "quarantined": 20,
    "durationMs": 4250
  }
}
```

---

## 🔍 3. Rastreamento Distribuído (Distributed Tracing)

O pipeline de migração inicia um Span do OpenTelemetry com propagação de contexto do `CorrelationId`. Isso permite rastrear no console do Jaeger/Grafana Tempo:
1. O upload do arquivo iniciado no frontend.
2. A análise semântica pela API Gateway (Next.js).
3. O processamento assíncrono de persistência no worker backend (C#).
