# Matriz de Degradação Suave (Graceful Degradation Matrix)

Este documento define os comportamentos do sistema sob falhas de dependências críticas ou sobrecarga de recursos.

---

## Matriz de Fallbacks

| Serviço Afetado | Causa da Falha | Comportamento do Sistema (Soft Degradation) |
| :--- | :--- | :--- |
| **PostgreSQL** | Indisponibilidade do banco | Acesso em modo ReadOnly (caso haja réplica) + exibição de erro amigável. |
| **Redis** | Indisponibilidade do cache | Fallback automático para `IMemoryCache` (in-memory local). |
| **Evolution/WhatsApp**| Provedor offline | Enfileiramento na outbox de comunicações para retentativas futuras. |
| **SMTP/Email** | Servidor de emails offline | Fallback automático para envio via WhatsApp ou SMS se habilitado. |
| **Outbox Worker** | Sobrecarga ou queda do worker| Acúmulo temporário e controlado do backlog na fila do banco de dados. |
