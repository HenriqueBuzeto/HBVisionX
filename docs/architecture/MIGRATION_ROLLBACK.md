# Estratégia de Reversão e Rollback de Migrações

Este documento especifica a política de recuperação de desastres e estorno de carga de dados em lote no ecossistema Ótica SaaS.

---

## 🛑 1. O Princípio da Reversibilidade

Nenhuma migração em produção é executada sem a criação de um **Checkpoint de Rollback** prévio. Esse processo cria uma imagem consistente do estado das tabelas afetadas do Tenant antes que novos registros sejam inseridos.

---

## 🔄 2. Estratégia de Checkpoints e Compensação

O pipeline adota duas abordagens distintas de Rollback dependendo da volumetria e escopo:

```mermaid
graph TD
    A[Falha na Carga de Produção] --> B{Volumetria?}
    B -- "< 10.000 registros" --> C[Remoção Lógica / Delete por CorrelationId]
    B -- "> 10.000 registros" --> D[Restauração de Backup Isolada por Schema]
```

### Abordagem A: Exclusão Limpa (CorrelationId)
Ideal para cargas de pequeno/médio porte. Todos os inserts carregam um `correlation_id` único no metadado.
Se ocorrer falha referencial:
```sql
DELETE FROM customers WHERE tenant_id = :tenantId AND correlation_id = :correlationId;
```

### Abordagem B: Restauração por Schema / Backup Físico
Para migrações em massa (>1 milhão de registros) e migração global de banco:
1. O backend aciona o `BackupService` para gerar um dump criptografado (`pg_dump`) apenas do schema do Tenant alvo.
2. O dump é salvo temporariamente no Cloud Storage seguro.
3. Se houver falha, o `RestoreService` recria o schema a partir do snapshot pré-migração.

---

## ⚡ 3. Validação do Rollback Automático

O sistema dispara o Rollback imediato se:
* A taxa de erros refereniciais (ex: FK violadas, CPFs inválidos) na Sandbox ultrapassar **0%**.
* Ocorrer perda de conexão ou timeout de transação no banco principal durante o processo.
