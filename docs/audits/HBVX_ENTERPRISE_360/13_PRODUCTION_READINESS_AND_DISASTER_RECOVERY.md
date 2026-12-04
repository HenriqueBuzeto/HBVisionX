# 13 — PRONTIDÃO OPERACIONAL, SRE E DISASTER RECOVERY

---

## 1. POLÍTICA DE BACKUP E RESTAURAÇÃO
- **RPO (Recovery Point Objective):** Almejado em 24 horas via backup diário automatizado do PostgreSQL.
- **RTO (Recovery Time Objective):** Estimado entre 15 e 20 minutos para restauração completa de base de dados em caso de sinistro.
- *Recomendação SRE:* Executar formalmente um simulado de restauração física com cronômetro antes do lançamento geral.

---

## 2. OBSERVABILIDADE E MONITORAMENTO
- **Logs:** Logs estruturados utilizando Serilog / ASP.NET Core Logging com correlação de `TraceId` e `TenantId`.
- **Rastreamento de Erros:** Sentry configurado para captura de exceções em tempo de execução no frontend e no backend.
- **Health Checks:** Endpoints `/health` respondem status do PostgreSQL e das filas de processamento assíncrono.
