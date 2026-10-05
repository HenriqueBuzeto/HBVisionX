# Runbook de Recuperação de Desastres (Disaster Recovery Runbook)

Este documento estabelece as diretrizes de DR para o ecossistema ÓticaSaaS.

---

## 1. Métricas SLA de Recuperação

* **RPO (Recovery Point Objective)**: Máximo de **15 minutos**.
* **RTO (Recovery Time Objective)**: Máximo de **30 minutos**.

## 2. Procedimento de Restore do PostgreSQL

1. **Localizar o último backup válido**:
   * Verificar repositório AWS S3 ou storage redundante local.
2. **Restaurar base**:
   * Executar restore no container PostgreSQL:
     ```bash
     pg_restore -h localhost -U otica_user -d otica_db backup_file.dump
     ```
3. **Validar integridade**:
   * Rodar scripts de checagem de consistência de tabelas de Vendas e ordens de serviço (OS).
4. **Verificar rotas**:
   * Restabelecer conexões e reabilitar tráfego no Load Balancer.
